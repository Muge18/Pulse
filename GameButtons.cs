using System.Runtime.InteropServices;
sealed class GameButtons {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 int pid;
 int[] bindings=new int[4];
 public string[] Labels={"K1","K2","M1","M2"};
 public bool Ready=>bindings[0]!=0&&bindings[1]!=0;
 long next;
 string config="";
 DateTime stamp;
 long length=-1;
 int[] saved=new int[4];
 string[] names={"K1","K2","M1","M2"};
 public sealed record Pair(int Left,int Right);
 public static Pair Manual(int a,int b){
 if(a==b||a<8||b<8||a>254||b>254||!Enum.IsDefined((Keys)a)||!Enum.IsDefined((Keys)b))throw new Exception("Escolha duas teclas diferentes.");
 return new Pair(a,b);
 }
 public void Configure(int process,string home){
 pid=process;config=Path.Combine(home,"osu!."+Environment.UserName+".cfg");
 length=-1;next=0;saved=new int[4];names=new[]{"K1","K2","M1","M2"};
 }
 static string Label(int code,int index){
 string text=((Keys)code).ToString();
 if(code>=48&&code<=57)return ((char)code).ToString();
 return text switch{"Space"=>"Esp","Oemcomma"=>",","OemPeriod"=>".","OemQuestion"=>"/","OemSemicolon"=>";","OemMinus"=>"-","Oemplus"=>"=",_=>text.Length<=5?text:"K"+(index+1)};
 }
 public bool Refresh(Pair? manual,bool force=false){
 long now=Environment.TickCount64;
 if(force||now>=next){
 next=now+350;
 try{
 var file=new FileInfo(config);
 if(file.Exists&&(force||file.LastWriteTimeUtc!=stamp||file.Length!=length)){
 var candidate=new int[4];bool mouse=true;
 using var stream=new FileStream(config,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
 using var reader=new StreamReader(stream);
 while(reader.ReadLine() is string row){
 var pair=row.Split('=',2,StringSplitOptions.TrimEntries);
 if(pair.Length!=2)continue;
 if(pair[0]=="MouseDisableButtons")mouse=pair[1]!="1";
 int index=pair[0] switch{"keyOsuLeft"=>0,"keyOsuRight"=>1,_=>-1};
 if(index<0)continue;
 var name=pair[1];
 if(name.Length==1&&char.IsAsciiDigit(name[0]))name="D"+name;
 if(Enum.TryParse<Keys>(name,true,out var key)&&Enum.IsDefined(key)&&(int)key is >0 and <255)candidate[index]=(int)key;
 }
 if(mouse){candidate[2]=1;candidate[3]=2;}
 if(candidate[0]>0&&candidate[1]>0&&candidate[0]!=candidate[1]){
 saved=candidate;names=new[]{Label(saved[0],0),Label(saved[1],1),"M1","M2"};
 stamp=file.LastWriteTimeUtc;length=file.Length;
 }
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 var a=manual?.Left??saved[0];var b=manual?.Right??saved[1];
 if(bindings[0]==a&&bindings[1]==b&&bindings[2]==saved[2])return false;
 bindings=new[]{a,b,saved[2],saved[3]};
 Labels=manual==null?names:new[]{Label(a,0),Label(b,1),"M1","M2"};
 return true;
 }
 public bool[] Sample(){
 var result=new bool[4];
 GetWindowThreadProcessId(GetForegroundWindow(),out var active);
 if(active!=pid||pid==0)return result;
 for(int i=0;i<4;i++)result[i]=bindings[i]!=0&&GetAsyncKeyState(bindings[i])<0;
 return result;
 }
 public static void Count(bool[] keys,bool[] previous,int[] counts){
 for(int i=0;i<4;i++)if(keys[i]&&!previous[i])counts[i]++;
 }
}
