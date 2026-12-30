using System.Net;
using System.Text;
using System.Reflection;
using System.Text.Json;
using SharpCompress.Compressors.LZMA;
sealed class Replay {
 public string Hash="",Player="";
 public int Mods;
 readonly List<(int ms,int mask,int[] counts)> frames=new();
 public static bool Matches(string path,string hash,string player,int? mods){
 using var f=File.OpenRead(path);if(f.Length>16000000)return false;
 using var b=new BinaryReader(f);string Text()=>b.ReadByte()==11?b.ReadString():"";
 if(b.ReadByte()!=0)return false;b.ReadInt32();
 if(Text()!=hash||Text()!=player)return false;Text();f.Position+=19;
 return b.ReadInt32()==mods;
 }
 public static Replay Open(string path){
 using var f=File.OpenRead(path);if(f.Length>16000000)throw new Exception("Replay muito grande.");
 using var b=new BinaryReader(f);
 string Text()=>b.ReadByte()==11?b.ReadString():"";
 if(b.ReadByte()!=0)throw new Exception("Use um replay de osu!standard.");
 b.ReadInt32();var r=new Replay{Hash=Text(),Player=Text()};Text();
 f.Position+=19;r.Mods=b.ReadInt32();Text();b.ReadInt64();
 int size=b.ReadInt32();var props=b.ReadBytes(5);long length=b.ReadInt64();
 if(size<13||size-13>f.Length-f.Position||length>32000000||BitConverter.ToUInt32(props,1)>67108864)throw new Exception("Replay inválido.");
 using var z=LzmaStream.Create(props,f,size-13,length,false);
 using var sr=new StreamReader(z);
 int ms=0,prev=0;int[] counts=new int[4];StringBuilder part=new();
 for(int n=0;n<32000000;n++){
 int c=sr.Read();if(c<0)break;
 if(c!=44){if(part.Length>256)throw new Exception("Quadro inválido.");part.Append((char)c);continue;}
 var v=part.ToString().Split('|');part.Clear();
 if(v.Length!=4||!int.TryParse(v[0],out var delta)||delta==-12345||!int.TryParse(v[3],out var raw))continue;
 ms+=delta;
 int mask=((raw&4)!=0?1:(raw&1)!=0?4:0)|((raw&8)!=0?2:(raw&2)!=0?8:0);
 if(mask==prev)continue;
 for(int i=0;i<4;i++)if(((mask&~prev)&(1<<i))!=0)counts[i]++;
 r.frames.Add((ms,mask,(int[])counts.Clone()));prev=mask;
 if(r.frames.Count>300000)throw new Exception("Replay muito longo.");
 }
 if(r.frames.Count==0)throw new Exception("Replay sem cliques.");
 return r;
 }
 public (bool[],int[]) At(int t){
 int a=0,b=frames.Count;
 while(a<b){int mid=(a+b)/2;if(frames[mid].ms<=t)a=mid+1;else b=mid;}
 if(a==0)return (new bool[4],new int[4]);
 var frame=frames[a-1];return (Enumerable.Range(0,4).Select(i=>(frame.mask&(1<<i))!=0).ToArray(),frame.counts);
 }
}
sealed class Feed:IDisposable {
 readonly HttpListener listener=new();
 readonly byte[] page,hud,js;
 readonly string host;
 public static bool IsPage(string name)=>name is "overlay" or "horizontal" or "pp" or "keys" or "song" or "progress" or "combo" or "accuracy" or "score" or "hits" or "mods" or "cover-art" or "background" or "maxcombo" or "player" or "beatmap" or "board" or "tempo" or "strain" or "duo" or "taps" or "forecast" or "full" or "timing" or "best" or "pace" or "sidecard" or "jukebox" or "splits" or "ladder" or "drums" or "duel" or "camframe" or "handframe" or "finishline" or "intro" or "broadcast";
 sealed class Snapshot(string json){
 public readonly string Text=json;
 public readonly Lazy<byte[]> Bytes=new(()=>Encoding.UTF8.GetBytes(json));
 }
 volatile Snapshot state=new("{}");
 sealed record Artwork(string Id,byte[] Bytes);
 volatile Artwork cover=new("",Array.Empty<byte>());
 public string Image(string data){
 var bytes=data.Contains(',')?Convert.FromBase64String(data.Split(',')[1]):Array.Empty<byte>();
 var next=new Artwork(bytes.Length==0?"":Guid.NewGuid().ToString("N"),bytes);
 cover=next;return next.Id;
 }
 public void Publish(string json){if(json.Length<64000&&state.Text!=json)state=new Snapshot(json);}
 public Feed(int port){
 host="127.0.0.1:"+port;
 byte[] Read(string path){using var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("Pulse."+path)!;return Encoding.UTF8.GetBytes(new StreamReader(src).ReadToEnd());}
 hud=Read("hud.html");js=Read("hud.js");
 using var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Pulse.overlay.html")!;
 page=Encoding.UTF8.GetBytes(new StreamReader(s).ReadToEnd());
 listener.Prefixes.Add("http://"+host+"/");listener.Start();
 _=Task.Run(async()=>{try{while(listener.IsListening){var c=await listener.GetContextAsync();_=Serve(c);}}catch{}});
 }
 async Task Serve(HttpListenerContext c){
 using var res=c.Response;
 try{
 var req=c.Request;
 if(req.HttpMethod!="GET"||req.Headers["Host"]!=host||req.Headers["Sec-Fetch-Site"]=="cross-site"){res.StatusCode=403;return;}
 res.Headers["Cache-Control"]="no-store";res.Headers["X-Frame-Options"]=req.Url!.AbsolutePath=="/horizontal"?"SAMEORIGIN":"DENY";
 res.Headers["Cross-Origin-Resource-Policy"]="same-origin";
 var path=req.Url!.AbsolutePath;
 if(path=="/live"&&req.IsWebSocketRequest&&req.Headers["Origin"]=="http://"+host){
 using var socket=(await c.AcceptWebSocketAsync(null)).WebSocket;
 var end=socket.ReceiveAsync(new ArraySegment<byte>(new byte[128]),CancellationToken.None);
 Snapshot? last=null;
 while(listener.IsListening&&!end.IsCompleted){
 var current=state;
 if(last!=current){
 last=current;await socket.SendAsync(new ArraySegment<byte>(current.Bytes.Value),System.Net.WebSockets.WebSocketMessageType.Text,true,CancellationToken.None);
 }
 await Task.Delay(25);
 }
 return;
 }
 if(path=="/events"){
 res.ContentType="text/event-stream";res.SendChunked=true;Snapshot? last=null;int idle=0;
 while(listener.IsListening){
 var current=state;
 if(last!=current||idle++>180){last=current;idle=0;await res.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("data: "+current.Text+"\n\n"));await res.OutputStream.FlushAsync();}
 await Task.Delay(24);
 }return;
 }
 if(path==null||(!IsPage(path[1..])&&path!="/cover"&&path!="/hud.js")){res.StatusCode=404;return;}
 var art=cover;
 if(path=="/cover"&&(art.Bytes.Length==0||req.QueryString["v"]!=art.Id)){res.StatusCode=404;return;}
 var data=path switch{"/overlay"=>page,"/cover"=>art.Bytes,"/hud.js"=>js,_=>hud};
 res.ContentType=path=="/hud.js"?"text/javascript; charset=utf-8":path!="/cover"?"text/html; charset=utf-8":data.Length>0&&data[0]==137?"image/png":"image/jpeg";
 res.ContentLength64=data.Length;await res.OutputStream.WriteAsync(data);
 }catch{}
 }
 public void Dispose()=>listener.Close();
}
