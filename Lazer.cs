using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
// Read-only osu!lazer telemetry for Windows x64. Layout reference: tosuapp/tosu, 2026.1223.1.
sealed class Lazer:IDisposable{
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint flags,bool inherit,int id);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll")]static extern bool ReadProcessMemory(IntPtr h,long at,byte[] bytes,int size,out long read);
 [DllImport("kernel32.dll")]static extern long VirtualQueryEx(IntPtr h,long at,out Region info,int size);
 [StructLayout(LayoutKind.Sequential)]struct Region{public long Base,Allocation;public uint Access,Partition;public long Size;public uint State,Protection,Type;}
 readonly IntPtr handle;
 readonly byte[] data=new byte[8];
 long root;
 public Lazer(Process game){
 if(game.ProcessName!="osu!"||!File.Exists(Path.Combine(Path.GetDirectoryName(game.MainModule!.FileName!)!,"osu.Game.dll")))throw new InvalidOperationException();
 handle=OpenProcess(0x410,false,game.Id);if(handle==0)throw new IOException();
 }
 public void Dispose()=>CloseHandle(handle);
 bool Read(long p,byte[] b,int size)=>p>65535&&p<0x7fffffffffff&&ReadProcessMemory(handle,p,b,size,out var n)&&n==size;
 long Ptr(long p)=>Read(p,data,8)?BitConverter.ToInt64(data):0;
 int I(long p)=>Read(p,data,4)?BitConverter.ToInt32(data):0;
 double D(long p){double n=BitConverter.Int64BitsToDouble(Ptr(p));return double.IsFinite(n)&&Math.Abs(n)<86400000?n:0;}
 long PathTo(long p,params int[] offsets){foreach(int off in offsets){if(p==0)break;p=Ptr(p+off);}return p;}
 string Str(long field){var p=Ptr(field);var n=I(p+8);if(n<1||n>4096)return "";var bytes=new byte[n*2];return Read(p+12,bytes,bytes.Length)?Encoding.Unicode.GetString(bytes):"";}
 bool IsGame(long p)=>p>65535&&Ptr(Ptr(p))==8074555293696&&Ptr(p+1080)!=0&&PathTo(p,1080,784)==p;
 public bool Connect(CancellationToken stop){
 if(IsGame(root))return true;
 byte[] marker={1,1,0,0,0,0,128,68,0,0,64,68};
 const int block=512*1024;byte[] chunk=new byte[block+12];
 for(long cur=0;VirtualQueryEx(handle,cur,out var region,48)>0&&!stop.IsCancellationRequested;){
 if(region.Base+region.Size<=cur)break;cur=region.Base+region.Size;
 if(region.State!=4096||region.Type!=131072||region.Protection!=4)continue;
 for(long p=region.Base;p<cur&&!stop.IsCancellationRequested;p+=block){
 int len=(int)Math.Min(chunk.Length,cur-p);
 if(!Read(p,chunk,len))continue;
 int pos=0;while(pos<len){
 int hit=chunk.AsSpan(pos,len-pos).IndexOf(marker);if(hit<0)break;
 long anchor=p+pos+hit;pos+=hit+1;
 foreach(int delta in new[]{36,40,44,32,48,28,52}){
 long game=PathTo(anchor-delta,0,536,784);
 if(IsGame(game)){root=game;return true;}
 }
 }
 }
 }
 return false;
 }
 public long MapId=>PathTo(root,1104,32,8);
 public long Set=>PathTo(root,1104,32,16);
 public string Title=>Str(Ptr(MapId+48)+24);
 public string Artist=>Str(Ptr(MapId+48)+40);
 public string Hash=>Str(MapId+80);
 public string Storage=>Str(PathTo(root,1088,16)+8);
 public string Background=>Str(Ptr(MapId+48)+96);
 public long Player{get{
 long stack=PathTo(root,1592,800);int n=I(stack+16);
 if(n<=0||n>100)return 0;
 long screen=Ptr(Ptr(stack+8)+16+8*(n-1));
 return Ptr(screen+1016)==Ptr(root+1080)&&Ptr(screen+1008)==Ptr(root+1024)?screen:0;
 }}
 public bool Replay=>Player!=0&&PathTo(Player,1120,808)!=0&&Ptr(Player+1272)!=Ptr(root+1216);
 public double Time=>D(PathTo(root,1256,536)+48);
 public double Total=>D(PathTo(root,1256,560,24)+72);
 public long Score=>PathTo(Player,1160,8);
 public int Combo=>I(Score+220);
 public long Points=>Ptr(Score+168);
 public int Mode=>I(Ptr(Score+48)+48);
 public string Mods=>Str(Score+80);
 public int MaxCombo=>I(Score+212);
 public int[] Stats(int field=136){
 long dict=Ptr(Score+field),entries=Ptr(dict+16);int n=I(dict+56);var hits=new int[64];
 if(n>0&&n<=64)for(int i=0;i<n;i++){var at=entries+16+i*16;var id=I(at+8);int val=I(at+12);if(id is >0 and <64&&val is >=0 and <1000000)hits[id]=val;}
 return hits;
 }
 public (int[],bool[],int) Keys(){
 long list=PathTo(Player,1128,832,512,24);int n=I(list+16);long items=Ptr(list+8);
 int[] counts=new int[4];bool[] down=new bool[4];
 if(n>0&&n<32)for(int i=0;i<Math.Min(4,n);i++){
 long trigger=Ptr(items+16+8*i);
 var val=I(Ptr(trigger+520)+64);
 counts[i]=val is >=0 and <1000000?val:0;down[i]=(I(trigger+500)&255)==1;
 }
 return(counts,down,n);
 }

 public double Accuracy=>D(Score+184);
 public string FileNameFor(string hash){
 if(!Regex.IsMatch(hash,"^[a-fA-F0-9]{64}$"))return "";
 var home=Storage;
 if(!Path.IsPathFullyQualified(home)||home.StartsWith(@"\")||!File.Exists(Path.Combine(home,"client.realm")))return "";
 return Path.Combine(home,"files",hash[..1],hash[..2],hash);
 }
 long nextConfig,scoreRef;
 int objectCount;
 bool classic;
 void RefreshScore(int mode,bool playing){
 if(Environment.TickCount64>=nextConfig){
 nextConfig=Environment.TickCount64+450;
 try{
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"osu","game.ini");
 using var input=new StreamReader(new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete));
 while(input.ReadLine() is string line){
 var pair=line.Split('=',2);
 if(pair.Length==2&&pair[0].Trim()=="ScoreDisplayMode"){classic=pair[1].Trim().Equals("Classic",StringComparison.OrdinalIgnoreCase);break;}
 }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 var current=playing?Score:0;
 if(current!=scoreRef){objectCount=0;scoreRef=current;}
 if(current!=0&&mode!=3&&objectCount==0){
 var max=Stats(144);objectCount=max.Skip(1).Take(6).Sum();
 }
 }
 internal static long Display(long raw,int mode,int n,bool classic){
 if(!classic||n<=0||raw<=0)return raw;
 double f=raw/1000000d;
 double value=mode switch{
 0=>(100000+32.57*((double)n*n))*raw/1000000d,
 1=>(100000+1109d*n)*raw/1000000d,
 2=>21.62*(f*n)*(f*n)+raw/10d,
 _=>raw};
 return (long)Math.Round(value);
 }
 internal static string BackgroundName(string text,string fallback){
 bool events=false;
 using var reader=new StringReader(text);
 while(reader.ReadLine() is string line){
 line=line.Trim();
 if(line.StartsWith("[")){if(events)break;events=line=="[Events]";continue;}
 if(!events||!Regex.IsMatch(line,@"^(?:0|Background)\s*,\s*0\s*,",RegexOptions.IgnoreCase))continue;
 string name=line.Split(',',3)[2].Trim();
 if(name.StartsWith('"'))name=name.Split('"')[1];else name=name.Split(',')[0].Trim();
 if(name.Length>0)return name.Replace('\\','/');
 }
 return fallback.Replace('\\','/');
 }
 public (string,string) Assets(string selected,long set){
 string content="",image="";
 string map=FileNameFor(selected);
 if(File.Exists(map)&&new FileInfo(map).Length<8000000)content=File.ReadAllText(map);
 long files=Ptr(set+32),items=Ptr(files+8);int count=I(files+16);string bg=BackgroundName(content,Background);
 if(!string.IsNullOrEmpty(bg)&&count<=8000)for(int i=0;i<count;i++){
 var entry=Ptr(items+16+i*8);
 if(!string.Equals(Str(entry+32).Replace('\\','/'),bg,StringComparison.OrdinalIgnoreCase))continue;
 var path=FileNameFor(Str(Ptr(entry+24)+24));
 if(File.Exists(path)&&new FileInfo(path).Length<16000000){
 var bytes=File.ReadAllBytes(path);
 if(bytes.Length>4&&(bytes[0]==137||bytes[0]==255))image="data:image/"+(bytes[0]==137?"png":"jpeg")+";base64,"+Convert.ToBase64String(bytes);
 }
 break;
 }
 return(content,image);
 }
 long lastList;int readEvents,count;double sum,squares;
 readonly Queue<double> recent=new();
 object? Timing(int mode){
 long list=PathTo(Player,1104,656),items=Ptr(list+8);int n=I(list+16);
 if(mode==2||items==0||n<0||n>500000||n>I(items+8))return null;
 if(lastList!=list||n<readEvents){lastList=list;count=readEvents=0;sum=squares=0;recent.Clear();}
 for(int stop=Math.Min(n,readEvents+256);readEvents<stop;readEvents++){
 long at=items+16+readEvents*64L;
 int result=I(at+24);
 if(result<2||result>5&&!(mode==3&&result==6||mode==0&&result==10))continue;
 int size=I(PathTo(at,0,0)+4);
 if(!(mode switch{0=>size is 224 or 232,1=>size is 104 or 80,3=>size is 88 or 136,_=>false}))continue;
 double x=BitConverter.Int64BitsToDouble(Ptr(at+16));if(!double.IsFinite(x)||Math.Abs(x)>500)continue;
 count++;sum+=x;squares+=x*x;recent.Enqueue(Math.Round(x,1));if(recent.Count>18)recent.Dequeue();
 }
 if(count==0)return null;
 return new{ur=Math.Round(10*Math.Sqrt(Math.Max(0,squares/count-Math.Pow(sum/count,2))),1),n=count,tail=recent.ToArray()};
 }
 double? Health(){
 long bind=PathTo(Player,1112,560);
 if(bind==0||!Read(bind+64,data,8))return null;
 double value=BitConverter.ToDouble(data);
 return value is >=0 and <=1.001?Math.Min(1,value):null;
 }
 public object Snapshot(){
 bool play=Player!=0;
 var (counts,keys,n)=Keys();
 int mode=Mode is >=0 and <=3?Mode:0;
 RefreshScore(mode,play);var h=Stats();
 var user=play?Ptr(Score+72):0;var rawPoints=Points;
 return new{kind="frame",health=play?Health():null,errors=play?Timing(mode):null,isReplay=Replay,playerName=Str(user+24),playerId=I(user+40),lazer=true,play,source=play?(Replay?"lazer-replay":"lazer-play"):"lazer-menu",
 current=Time,total=Total,mode,combo=Combo,basicCount=objectCount,standardPoints=rawPoints,points=Display(rawPoints,mode,objectCount,classic),classicScore=classic&&mode!=3,accuracy=Accuracy,mods=0,modJson=Mods,
 score=new{n300=h[5],n100=h[3],n50=h[2],misses=h[1],nGeki=h[6],nKatu=h[4],maxCombo=MaxCombo,osuLargeTickHits=h[10],osuSmallTickHits=h[8],sliderEndHits=h[16]},
 counts,keys,channels=n,labels=mode==0?n<=3?new[]{"K1","K2","SM","—"}:new[]{"K1","K2","M1","M2"}:new[]{"B1","B2","B3","B4"}};
 }
}
