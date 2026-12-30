using System.Text.Json;
using System.Reflection;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using OsuMemoryDataProvider;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Net;
using System.Text;
static class Program {
 [STAThread] static void Main(string[] args){
 ApplicationConfiguration.Initialize();
 using var once=new Mutex(true,"Local\\PulseSceneV3"+(args.Contains("--test")?"Test":""),out bool first);
 if(!first)return;
 Application.Run(new Studio(args.Contains("--test")));
 }
}
partial class Studio:Form{
 readonly WebView2 panel=new(){Dock=DockStyle.Fill};
 volatile GameButtons.Pair? overrideKeys; readonly bool test; Feed? feed; volatile Replay? selected;
 const string origin="https://pulse.invalid/";
 static readonly string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 string songs=Stable74();
 readonly CancellationTokenSource stop=new();
 public Studio(bool testing){
 Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);test=testing;if(test&&Environment.GetEnvironmentVariable("PULSE_TEST_SONGS") is string temp)songs=temp;Text="Pulse 7.4 Beta • Estúdio de overlays";MinimumSize=new Size(550,450);var area=Screen.PrimaryScreen!.WorkingArea;Size=new Size(Math.Min(area.Width,Math.Clamp((int)(area.Width*.92),1200,2240)),Math.Min(area.Height,Math.Clamp((int)(area.Height*.96),890,1440)));StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(14,16,22);
 if(test){Opacity=0;ShowInTaskbar=false;}Controls.Add(panel);Shown+=Start;FormClosing+=(_,_)=>{stop.Cancel();feed?.Dispose();};
 }
 protected override bool ShowWithoutActivation=>test;
 void Log(string text){if(test)File.AppendAllText("pulse-test.log",text+Environment.NewLine);}
 async void Start(object? sender,EventArgs args){
 try{
 feed=new Feed(test?27429:27419);var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(local,"PulseStudio",test?"Test":"WebView"));
 await panel.EnsureCoreWebView2Async(env);
 var core=panel.CoreWebView2;
 core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;
 core.Settings.AreBrowserAcceleratorKeysEnabled=false;core.NavigationStarting+=(_,e)=>e.Cancel=e.Uri!=origin;
 core.AddWebResourceRequestedFilter(origin+"*",CoreWebView2WebResourceContext.All);
 core.WebResourceRequested+=(_,e)=>{
 var name=e.Request.Uri[origin.Length..];
 if(name=="")name="index.html";
 var stream=name is "index.html" or "overlay.html" or "hud.html" or "hud.js" or "pp.js" or "pp.wasm"?Assembly.GetExecutingAssembly().GetManifestResourceStream("Pulse."+name):null;
 var mime=name switch{"pp.wasm"=>"application/wasm","pp.js" or "hud.js"=>"text/javascript",_=>"text/html; charset=utf-8"};
 e.Response=env.CreateWebResourceResponse(stream,stream==null?404:200,"OK","Content-Type: "+mime);
 };
 core.NewWindowRequested+=(_,e)=>e.Handled=true;
 core.WebMessageReceived+=async(_,e)=>{
 if(e.Source!=origin)return;
 var d=JsonSerializer.Deserialize<JsonElement>(e.WebMessageAsJson);
 if(d.TryGetProperty("overlay",out var packet)){feed.Publish(packet.GetRawText());return;}
 int id=d.GetProperty("id").GetInt32();
 string Get(string k)=>d.GetProperty("data").GetProperty(k).GetString()??"";
 try{
 object? value=null;
 switch(d.GetProperty("route").GetString()){
 case "check74":value=Check74();break;
 case "diag74":value=Diagnostic74(d.GetProperty("data"));break;
 case "change74":case "clear74":value=Folder74(d.GetProperty("route").GetString()=="clear74");break;
 case "leaders":value=await Leaders(Get("beatmap"),Get("mode"),Get("kind")=="legacy");break;
 case "profile":value=await Profile(Get("user"),Get("mode"));break;
 case "keys":var data=d.GetProperty("data");overrideKeys=data.TryGetProperty("a",out var a)?GameButtons.Manual(a.GetInt32(),data.GetProperty("b").GetInt32()):null;break;
 case "savePreset":
 using(var save=new SaveFileDialog{Filter="Preset Pulse|*.json",FileName="Meu HUD.json",DefaultExt="json",OverwritePrompt=true}){
 if(save.ShowDialog(this)==DialogResult.OK){File.WriteAllText(save.FileName,Get("json"));value=true;}}
 break;
 case "loadPreset":
 using(var open=new OpenFileDialog{Filter="Preset Pulse|*.json"}){
 if(open.ShowDialog(this)==DialogResult.OK){
 if(new FileInfo(open.FileName).Length>64000)throw new Exception("Preset muito grande.");
 value=File.ReadAllText(open.FileName);}}
 break;
 case "copy":var target=Get("target");if(!Feed.IsPage(target))throw new Exception("URL inválida.");Clipboard.SetText("http://127.0.0.1:27419/"+target);break;
 case "replay":using(var file=new OpenFileDialog{Filter="Replay do osu!|*.osr",InitialDirectory=Path.Combine(Path.GetDirectoryName(songs)??local,"Replays")})if(file.ShowDialog(this)==DialogResult.OK){selected=await Task.Run(()=>Replay.Open(file.FileName));value=Path.GetFileName(file.FileName);}break;
 case "clear":selected=null;break;
 case "default":value=songs;break;
 case "folder":var dir=Get("folder");if(Valid(dir))songs=dir;break;
 case "choose":using(var pick=new FolderBrowserDialog{Description="Selecione Songs"})if(pick.ShowDialog(this)==DialogResult.OK)value=pick.SelectedPath;break;
 case "exit":Close();return;
 case "map":value=await Metadata(Get("link"));break;
 case "download":
 if(Get("target")=="lazer"){
 using var lazerGame=FindGame();
 if(lazerGame==null||!IsLazer(lazerGame))throw new Exception("Abra o osu!lazer para importar.");
 var staging=Path.Combine(local,"PulseStudio","Import","Songs");
 Directory.CreateDirectory(staging);
 string idMap=Get("id");
 await Download(idMap,staging);
 var osz=Path.Combine(staging,idMap+".osz");
 await Task.Run(()=>Validate(osz,idMap));
 if(lazerGame.HasExited)throw new Exception("Reabra o lazer e tente novamente.");
 var launch=new ProcessStartInfo(lazerGame.MainModule!.FileName!){UseShellExecute=false};
 launch.ArgumentList.Add(osz);Process.Start(launch)?.Dispose();value="Enviado ao lazer";
 }else value=await Download(Get("id"),Get("folder"));break;
 case "ready":Log("ready");if(test&&Environment.GetEnvironmentVariable("PULSE_CHECK_GAME")=="1"){
 _=Task.Run(Read);for(int i=0;i<7;i++){await Task.Delay(750);Log(await panel.ExecuteScriptAsync("[frameData?.source,frameData?.current,frameData?.pp,!!info.content,!!info.image,frameData?.channels,frameData?.counts,$('preview').contentDocument.getElementById('keys').innerText]"));}Close();return;
 }else if(test)await Check();else _=Task.Run(Read);break;
 }
 Send(new{id,value});
 }catch(Exception ex){lastFault74=ex.GetType().Name;Send(new{id,error=ex.Message});}
 };
 core.Navigate(origin);
 }catch(WebView2RuntimeNotFoundException){if(!test)MessageBox.Show("Instale o Microsoft Edge WebView2 Runtime e abra o Pulse novamente.","Pulse");Close();}catch(Exception ex){Log(ex.ToString());if(!test)MessageBox.Show(ex.Message,"Pulse");Close();}
 }
 async Task Check(){
 try{
 await Task.Delay(1200);
 if(Environment.GetEnvironmentVariable("PULSE_HUD_TEST") is string input){
 using var zip=ZipFile.OpenRead(input);
 using var text=new StreamReader(zip.Entries.First(e=>e.Name.EndsWith(".osu")).Open());
 var map=text.ReadToEnd();
 Log(await panel.ExecuteScriptAsync("$('wide').click();$('design').value='8';$('design').onchange({target:$('design')});$('onlineProfile').checked=true;true"));
 Send(new{kind="map",content=map,title="Test",artist="Pulse",image=""});
 Send(new{kind="frame",playerName="peppy",playerId=2,lazer=true,play=true,source="lazer-replay",current=25000,total=200000,mode=0,keys=new[]{true,false,false,false},counts=new[]{50,60,0,0},labels=new[]{"K1","K2","SM","—"},channels=3,score=new{n300=100,n100=1,n50=0,misses=0,maxCombo=101}});
 await Task.Delay(5200);
 Log(await panel.ExecuteScriptAsync("[mapData?.stars,mapData?.aim?.length,mapData?.bpm,frameData?.pp,profileCache.get('osu/2'),frame().document.getElementById('nick').textContent,Array.from(frame().document.images).map(x=>[x.naturalWidth,x.naturalHeight])]"));
 }
 await panel.ExecuteScriptAsync("$('edit').click()");
 var temp=Directory.CreateTempSubdirectory("PulseCheck");
 var buttons=new GameButtons();buttons.Configure(1,temp.FullName);
 var path=Path.Combine(temp.FullName,"osu!."+Environment.UserName+".cfg");
 foreach(var (left,right) in new[]{("W","E"),("Z",""),("Z","X")}){
 File.WriteAllText(path,"keyOsuLeft = "+left+"\nkeyOsuRight = "+right+"\nMouseDisableButtons = 1\n");
 await Task.Delay(390);buttons.Refresh(null);
 string names=JsonSerializer.Serialize(buttons.Labels);
 Log(await panel.ExecuteScriptAsync("live=true;frameData={play:true,labels:"+names+",keys:[true,false,false,false],counts:[25,17,0,0]};update();[$('leftName').textContent,$('rightName').textContent,$('preview').contentDocument.getElementById('keys').innerText]"));
 }
 buttons.Refresh(GameButtons.Manual(65,83));Log(string.Join(",",buttons.Labels));
 buttons.Refresh(null);Log(string.Join(",",buttons.Labels));
 File.Delete(path);temp.Delete();
 foreach(int step in new[]{10,16,3}){
 Send(new{kind="frame",lazer=true,play=true,source="lazer-replay",current=step*100,total=30000,mode=0,keys=new[]{true,false,false,false},counts=new[]{step,step+4,0,0},labels=new[]{"K1","K2","SM","—"},channels=3,score=new{n300=step,n100=0,n50=0,misses=0,maxCombo=step}});
 await Task.Delay(150);
 Log(await panel.ExecuteScriptAsync("[$('status').textContent,$('preview').contentDocument.getElementById('keys').innerText,$('preview').contentDocument.querySelector('.key').className]"));
 }

 Log((await client.GetStringAsync("http://127.0.0.1:27429/horizontal")).Contains("paintHUD").ToString());
 Log((await client.GetStringAsync("http://127.0.0.1:27429/overlay")).Length.ToString());
 using var timer=new CancellationTokenSource(2500);
 using var events=await client.GetStreamAsync("http://127.0.0.1:27429/events",timer.Token);
 using var lines=new StreamReader(events);
 var msg=await lines.ReadLineAsync(timer.Token);
 Log("overlay stream "+(msg?.Contains("boxes")==true));
 }catch(Exception ex){Log(ex.ToString());}
 finally{Close();}
 }
 void Send(object data){
 if(stop.IsCancellationRequested)return;
 panel.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(data));
 }
 void Post(object data){if(!stop.IsCancellationRequested)BeginInvoke(()=>Send(data));}
 static bool Valid(string dir)=>Path.IsPathFullyQualified(dir)&&Directory.Exists(dir)&&string.Equals(new DirectoryInfo(dir).Name,"Songs",StringComparison.OrdinalIgnoreCase);
 static string? Inside(string dir,string name){
 if(string.IsNullOrWhiteSpace(name)||Path.IsPathRooted(name)||name.Contains(':'))return null;
 var path=Path.GetFullPath(Path.Combine(dir,name));
 return path.StartsWith(Path.TrimEndingDirectorySeparator(dir)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)?path:null;
 }
 object Map(string? path,string fallback){
 string title=fallback,artist="",image="",content="";
 if(path!=null&&path.EndsWith(".osu",StringComparison.OrdinalIgnoreCase)&&File.Exists(path)&&new FileInfo(path).Length<8000000){
 content=File.ReadAllText(path);
 foreach(string line in content.Split('\n')){
 if(line.StartsWith("Title:"))title=line[6..].Trim();
 if(line.StartsWith("Artist:"))artist=line[7..].Trim();
 if(image==""&&Regex.IsMatch(line,@"^\s*(?:0|Background)\s*,\s*0\s*,",RegexOptions.IgnoreCase)){
 var parts=line.Split('"');if(parts.Length<3)continue;
 var bg=Inside(Path.GetDirectoryName(path)!,parts[1]);
 if(bg!=null&&Path.GetExtension(bg).ToLowerInvariant() is ".jpg" or ".png" or ".jpeg" && File.Exists(bg)&&new FileInfo(bg).Length<16000000)
 image="data:image/"+(bg.EndsWith(".png",StringComparison.OrdinalIgnoreCase)?"png":"jpeg")+";base64,"+Convert.ToBase64String(File.ReadAllBytes(bg));
 }
 }
 }
 return new{kind="map",title,artist,image,content,coverId=feed?.Image(image)};
 }
 static bool IsLazer(Process p)=>File.Exists(Path.Combine(Path.GetDirectoryName(p.MainModule!.FileName!)!,"osu.Game.dll"));
 static Process? FindGame(){
 Process? match=null;
 foreach(var p in Process.GetProcessesByName("osu!")){
 try{if(match==null||IsLazer(p)){match?.Dispose();match=p;}else p.Dispose();}catch{p.Dispose();}
 }
 return match;
 }
 static object? Timing(IEnumerable<int>? errors){
 if(errors==null)return null;
 var list=errors as IList<int>??errors.ToArray();
 int n=list.Count;if(n==0)return null;
 double sum=0,sq=0;int count=0;
 for(int i=0;i<n;i++){var x=list[i];if(Math.Abs((long)x)>500)continue;count++;sum+=x;sq+=x*x;}
 if(count==0)return null;
 return new{ur=Math.Round(10*Math.Sqrt(Math.Max(0,sq/count-Math.Pow(sum/count,2))),1),n=count,tail=list.TakeLast(18).Where(x=>Math.Abs((long)x)<=500).ToArray()};
 }
 async Task Read(){
 while(!stop.IsCancellationRequested){
 try{
 using var game=FindGame();
 if(game!=null){
 if(IsLazer(game))await ReadLazer(game);else await ReadStable(game);
 if(!stop.IsCancellationRequested){feed?.Image("");Post(new{kind="offline"});}
 }
 }catch(Exception ex){Log(ex.Message);}
 await Task.Delay(1000);
 }
 }
 async Task ReadLazer(Process game){
 using var l=new Lazer(game);try{var root=l.Storage;if(Path.IsPathFullyQualified(root)&&!root.StartsWith(@"\")&&File.Exists(Path.Combine(root,"client.realm")))lazer74=root;}catch{}string last="";long next=0;bool started=false;
 while(!stop.IsCancellationRequested&&!game.HasExited){
 try{
 if(!l.Connect(stop.Token)){
 last="";feed?.Image("");if(!stop.IsCancellationRequested)Post(new{kind="unsupported"});
 await Task.Delay(6000);continue;
 }
 bool inPlay=l.Player!=0;
 if(Environment.TickCount64>=next||inPlay!=started){
 bool entering=inPlay&&!started;started=inPlay;next=Environment.TickCount64+(inPlay?600:180);
 long working=l.MapId,set=l.Set;string hash=l.Hash;
 if(hash!=last||last==""||entering){
 var title=l.Title;var artist=l.Artist;
 var (content,image)=l.Assets(hash,set);
 if(working!=l.MapId||set!=l.Set||hash!=l.Hash){if(entering)started=false;next=0;await Task.Delay(25);continue;}
 if(!entering||last!=hash||image.Length>0){
 Post(new{kind="map",title,artist,image,content,coverId=feed?.Image(image)});
 last=content.Length==0?"":hash;
 }
 }
 }
 Post(l.Snapshot());
 await Task.Delay(inPlay?22:100);
 }catch(Exception ex){lastFault74=ex.GetType().Name;Log(ex.Message);await Task.Delay(500);}
 }
 }
 async Task ReadStable(Process stable){
 var r=StructuredOsuMemoryReader.Instance;r.AbortReadOnInvalidValue=false;
 double healthScale=1;var m=r.OsuMemoryAddresses;var g=m.GeneralData;var p=m.Player;var k=new StableKeys();var bindings=new LiveBindings();GameButtons.Pair? livePair=null;long checkAt=0;
 string? last=null;bool online=false;long next=0;int tick=0;
 int[] counts=new int[4];bool[] prev=new bool[4];int lastTime=-9999;bool playing=false;
 var buttons=new GameButtons();int gamePid=0;string homePath="";long nextFrame=0;Replay? auto=null;string search="";

 while(!stop.IsCancellationRequested&&!stable.HasExited){
 try{
 if(!r.CanRead){if(online){feed?.Image("");Post(new{kind="offline"});}online=false;last=null;await Task.Delay(1200);continue;}
 if(!online){livePair=null;checkAt=0;
 foreach(var process in Process.GetProcessesByName("osu!")){
 using(process){if(process.Id!=stable.Id)continue;gamePid=process.Id;homePath=Path.GetDirectoryName(process.MainModule!.FileName!)!;buttons.Configure(gamePid,homePath);var dir=Path.Combine(Path.GetDirectoryName(process.MainModule!.FileName!)!,"Songs");
 if(Valid(dir)&&!Valid(songs)){songs=dir;Post(new{kind="folder",dir});}}
 }
 online=true;
 }
 r.TryRead(g);bool play=g.OsuStatus==OsuMemoryStatus.Playing;
 if(Environment.TickCount64>=next||play!=playing){
 next=Environment.TickCount64+(play?850:300);
 var b=m.Beatmap;r.TryRead(b);
 var dir=Inside(songs,b.FolderName??"");
 var path=dir==null?null:Inside(dir,b.OsuFileName??"");
 var key=path+"|"+b.MapString+"|"+b.Md5;
 if(key!=last){Post(Map(path,b.MapString??""));last=key;}
 }
 if(Environment.TickCount64>=checkAt||play&&!playing){
 checkAt=Environment.TickCount64+200;
 try{
 livePair=r.TryRead(bindings)&&bindings.Size is >=2 and <=512&&bindings.A==2&&bindings.B==3
 ?GameButtons.Manual(bindings.Left,bindings.Right):null;
 }catch{livePair=null;}
 }
 var chosenKeys=overrideKeys;bool changed=buttons.Refresh(chosenKeys??livePair,play&&!playing);
 bool valid=false;
 if(play){
 if(tick++%3==0)r.TryRead(p);
 try{valid=r.TryRead(k)&&k.Size==4;}catch{}
 }else tick=0;
 var keys=new[]{k.K1Pressed,k.K2Pressed,k.M1Pressed,k.M2Pressed};
 var native=new[]{k.K1Count,k.K2Count,k.M1Count,k.M2Count};
 valid=valid&&native.All(x=>x>=0&&x<=1000000);if(!valid){Array.Clear(keys);Array.Clear(native);}if(!play||!playing||g.AudioTime<lastTime-350){counts=new int[4];prev=new bool[4];if(!play){auto=null;search="";}}
 playing=play;lastTime=g.AudioTime;
 bool replay=play&&p.IsReplay;string source="jogo";
 if(replay&&!valid&&selected==null&&g.GameMode==0&&!string.IsNullOrEmpty(m.Beatmap.Md5)&&!string.IsNullOrEmpty(p.Username)){
 string query=m.Beatmap.Md5+p.Username+p.Mods?.Value;
 if(query!=search){
 search=query;auto=null;
 try{
 var home=Path.GetDirectoryName(songs)!;
 var files=new[]{"Replays",Path.Combine("Data","r")}.Select(x=>Path.Combine(home,x)).Where(Directory.Exists).SelectMany(x=>Directory.EnumerateFiles(x,"*.osr")).Where(x=>Path.GetFileName(x).Contains(m.Beatmap.Md5,StringComparison.OrdinalIgnoreCase)||Path.GetFileName(Path.GetDirectoryName(x))=="Replays").Take(100);
 foreach(var file in files){
 try{if(!Replay.Matches(file,m.Beatmap.Md5,p.Username,p.Mods?.Value))continue;var rr=Replay.Open(file);if(rr.Hash==m.Beatmap.Md5&&rr.Player==p.Username&&rr.Mods==p.Mods?.Value){if(auto!=null){auto=null;break;}auto=rr;}}catch{}
 }
 }catch{}
 }
 }
 var use=selected??(valid?null:auto);
 if(replay&&use!=null&&use.Hash==m.Beatmap.Md5&&use.Mods==p.Mods?.Value&&use.Player==p.Username){
 (keys,counts)=use.At(g.AudioTime);counts=counts.ToArray();source="arquivo";
 }else if(play&&valid&&(replay||chosenKeys==null)){
 counts=native;prev=keys;source=replay?"replay":"nativo";
 }else if(play&&!replay&&g.GameMode==0&&buttons.Ready){
 source="local";
 keys=g.ChatIsExpanded?new bool[4]:buttons.Sample();
 if(!changed||tick==1)GameButtons.Count(keys,prev,counts);prev=keys;
 }else if(play){
 for(int i=0;i<4;i++){
 if(native[i]>0)counts[i]=native[i];else if(keys[i]&&!prev[i])counts[i]++;
 }
 prev=keys;
 if(replay)source=selected!=null?"incompatível":"ausente";
 }
 var labels=!replay&&buttons.Ready&&(!play||g.GameMode==0)?buttons.Labels:null;
 if(!play)healthScale=1;
 if(play&&p.HPSmooth>1.1&&p.HPSmooth<=200)healthScale=p.HPSmooth>100?200:100;
 double? health=play&&double.IsFinite(p.HPSmooth)&&p.HPSmooth>=0&&p.HPSmooth<=healthScale*1.1?Math.Clamp(p.HPSmooth/healthScale,0,1):null;
 Post(new{kind="frame",health,errors=play?Timing(p.HitErrors):null,isReplay=replay,playerName=play?p.Username:"",play,source,labels,configured=buttons.Ready?buttons.Labels:null,binding=livePair!=null?"live":"cfg",manual=chosenKeys!=null,combo=p.Combo,points=p.Score,current=g.AudioTime,total=double.IsFinite(g.TotalAudioTime)?g.TotalAudioTime:0,mode=g.GameMode,
 mods=play?(p.Mods?.Value??g.Mods):g.Mods,score=new{n300=p.Hit300,n100=p.Hit100,n50=p.Hit50,misses=p.HitMiss,nGeki=p.HitGeki,nKatu=p.HitKatu,maxCombo=p.MaxCombo},
 keys,counts=counts.ToArray()});
 if(source=="local"&&!g.ChatIsExpanded){
 nextFrame=Environment.TickCount64+22;
 do{Thread.Sleep(4);var now=buttons.Sample();GameButtons.Count(now,prev,counts);prev=now;}while(Environment.TickCount64<nextFrame);
 }else await Task.Delay(play?23:450);
 }catch(Exception){if(online&&!stop.IsCancellationRequested)Post(new{kind="offline"});online=false;last=null;await Task.Delay(1600);}
 }
 }
 static readonly HttpClient client=new(){Timeout=TimeSpan.FromSeconds(45),MaxResponseContentBufferSize=6000000};
 static async Task<object?> Profile(string user,string mode){
 if(!Regex.IsMatch(user,@"^[a-zA-Z0-9_\[\] -]{1,32}$")||mode is not ("osu" or "taiko" or "fruits" or "mania"))return null;
 using var timer=new CancellationTokenSource(8500);
 var html=await client.GetStringAsync("https://osu.ppy.sh/users/"+Uri.EscapeDataString(user)+"/"+mode,timer.Token);
 var raw=Regex.Match(html,"data-initial-data=\"([^\"]+)\"");
 if(!raw.Success)return null;
 using var doc=JsonDocument.Parse(WebUtility.HtmlDecode(raw.Groups[1].Value));
 var u=doc.RootElement.GetProperty("user");
 var id=u.GetProperty("id").GetInt32();
 var name=u.GetProperty("username").GetString()??"";
 if(user!=id.ToString()&&!name.Replace(' ','_').Equals(user.Replace(' ','_'),StringComparison.OrdinalIgnoreCase))return null;
 var country=u.GetProperty("country_code").GetString();
 u.TryGetProperty("statistics",out var stats);
 int Rank(string field)=>stats.ValueKind==JsonValueKind.Object&&stats.TryGetProperty(field,out var r)&&r.ValueKind==JsonValueKind.Number?r.GetInt32():0;
 return new{id,name,country,world=Rank("global_rank"),national=Rank("country_rank")};
 }
 static async Task<object> Leaders(string beatmap,string mode,bool legacy){
 if(!Regex.IsMatch(beatmap,@"^[1-9][0-9]{0,8}$")||mode is not ("osu" or "taiko" or "fruits" or "mania"))throw new Exception("Dificuldade inválida.");
 using var timer=new CancellationTokenSource(8500);
 using var request=new HttpRequestMessage(HttpMethod.Get,"https://osu.ppy.sh/beatmaps/"+beatmap+"/scores?mode="+mode+"&type=global"+(legacy?"&legacy_only=1":""));
 request.Headers.Accept.ParseAdd("application/json");
 using var response=await client.SendAsync(request,timer.Token);
 response.EnsureSuccessStatusCode();
 using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync(timer.Token));
 var rows=new List<object>();
 foreach(var row in doc.RootElement.GetProperty("scores").EnumerateArray().Take(50)){
 if(row.GetProperty("beatmap_id").ToString()!=beatmap)continue;
 var user=row.GetProperty("user");
 string name=user.GetProperty("username").GetString()??"";
 var uid=row.GetProperty("user_id").GetInt64();
 if(name.Length>40||uid<=0)continue;
 double? pp=row.TryGetProperty("pp",out var perf)&&perf.ValueKind==JsonValueKind.Number?Math.Round(perf.GetDouble()):null;
 var country=user.TryGetProperty("country_code",out var cc)?cc.GetString():"";
 var grade=row.TryGetProperty("rank",out var gradeToken)?gradeToken.GetString():"";
 var miss=row.TryGetProperty("statistics",out var stat)&&stat.TryGetProperty("miss",out var missed)&&missed.TryGetInt32(out int count)?count:0;
 rows.Add(new{name,uid,pp,country,grade,miss,acc=Math.Round(100*row.GetProperty("accuracy").GetDouble(),2),points=row.GetProperty(legacy?"legacy_total_score":"total_score").GetInt64(),combo=row.GetProperty("max_combo").GetInt32()});
 }
 return rows;
 }
 static async Task<object> Metadata(string link){
 var match=Regex.Match(link.Trim(),@"^https://osu\.ppy\.sh/(?:beatmapsets|s)/([1-9]\d{0,8})/?(?:#(?:osu|fruits|mania|taiko)/(\d+))?$");
 if(!match.Success)throw new Exception("Use o link de um conjunto de beatmaps.");
 string id=match.Groups[1].Value,bid=match.Groups[2].Value;
 var html=await client.GetStringAsync("https://osu.ppy.sh/beatmapsets/"+id);
 var raw=Regex.Match(html,"id=\"json-beatmapset\"[^>]*>(.*?)</script>",RegexOptions.Singleline);
 if(!raw.Success)throw new Exception("Mapa indisponível.");
 var s=JsonSerializer.Deserialize<JsonElement>(raw.Groups[1].Value);
 var modes=s.GetProperty("beatmaps").EnumerateArray().Where(b=>bid==""||b.GetProperty("id").ToString()==bid).Select(b=>b.GetProperty("mode").GetString()).Distinct().ToArray();
 if(modes.Length==0||s.GetProperty("id").ToString()!=id)throw new Exception("Dificuldade inválida.");
 return new{id,title=s.GetProperty("artist")+" — "+s.GetProperty("title"),status=s.GetProperty("status").GetString(),modes};
 }
 static async Task<string> Download(string id,string folder){
 if(!Valid(folder)||!Regex.IsMatch(id,@"\A[1-9][0-9]{0,8}\z"))throw new Exception("Selecione a pasta Songs do osu!stable.");
 var dest=Path.Combine(folder,id+".osz");
 if(File.Exists(dest)||Directory.EnumerateFileSystemEntries(folder,id+" *").Any())return "Já existe";
 var tmp=Path.Combine(folder,Guid.NewGuid()+".part");
 try{
 using var timeout=new CancellationTokenSource(90000);
 using var input=await client.GetStreamAsync("https://beatconnect.io/b/"+id+"/",timeout.Token);
 using(var output=File.Create(tmp)){
 byte[] buf=new byte[65536];int n;
 while((n=await input.ReadAsync(buf,timeout.Token))>0){
 if(output.Length+n>150*1024*1024)throw new Exception("Limite de 150 MB.");
 await output.WriteAsync(buf.AsMemory(0,n));
 }}
 await Task.Run(()=>Validate(tmp,id));
 File.Move(tmp,dest);return "Baixado";
 }finally{File.Delete(tmp);}
 }
 static void Validate(string tmp,string id){
 using var zip=ZipFile.OpenRead(tmp);
 if(zip.Entries.Count>5000||zip.Entries.Sum(x=>x.Length)>600L*1024*1024)throw new Exception("Pacote muito grande.");
 bool ok=false;
 foreach(var x in zip.Entries){
 string path=x.FullName.Replace('\\','/');
 if(path.StartsWith('/')||path.Contains(':')||path.Split('/').Any(v=>v.Trim()=="..")||((x.ExternalAttributes>>16)&0xf000)==0xa000)throw new Exception("Caminho inválido.");
 if(path.EndsWith('/'))continue;
 if(!Regex.IsMatch(path,@"\.(osu|osb|wav|mp3|ogg|jpg|jpeg|png|gif|bmp|avi|mp4|flv|webm|m4v|mov|wmv|mpg|mpeg|txt|ini)\z",RegexOptions.IgnoreCase))throw new Exception("Arquivo inesperado.");
 using var src=x.Open();
 if(path.EndsWith(".osu",StringComparison.OrdinalIgnoreCase)&&x.Length<8000000){
 using var text=new StreamReader(src);
 var body=text.ReadToEnd();var set=Regex.Match(body,@"(?m)^BeatmapSetID:\s*(\d+)");if(set.Success&&set.Groups[1].Value!=id)throw new Exception("ID divergente.");ok|=body.Contains("osu file format v")&&body.Contains("[HitObjects]");
 }else src.CopyTo(Stream.Null);
 }
 if(!ok)throw new Exception("Conjunto inválido.");
 }
}



