partial class Studio {
 static string settings74=>Path.Combine(local,"PulseStudio","updates.txt");
 volatile string lazer74=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"osu");
 static string Stable74(){
 var usual=Path.Combine(local,"osu!","Songs");
 if(Valid(usual))return usual;
 try{
 var cmd=Microsoft.Win32.Registry.GetValue(@"HKEY_CLASSES_ROOT\osu\shell\open\command","","") as string;
 if(cmd!=null){
 var exe=cmd.TrimStart().TrimStart('"').Split('"')[0];
 if(Path.IsPathFullyQualified(exe)&&!exe.StartsWith(@"\")&&Path.GetFileName(exe).Equals("osu!.exe",StringComparison.OrdinalIgnoreCase)){
 var dir=Path.Combine(Path.GetDirectoryName(exe)!,"Songs");
 if(Valid(dir))return dir;
 }}
 }catch{}
 return usual;
 }
 string lastFault74="—";
 object Check74(){
 using var self=System.Diagnostics.Process.GetCurrentProcess();
 return new {version="7.4 Beta",windows=Environment.OSVersion.Version.ToString(),webview=panel.CoreWebView2.Environment.BrowserVersionString,
 stable=Valid(songs),lazer=File.Exists(Path.Combine(lazer74,"client.realm")),updates=!test&&File.Exists(settings74),
 installed=File.Exists(Path.Combine(AppContext.BaseDirectory,"PulseStart.exe")),memoryMB=self.WorkingSet64/1048576,lastError=lastFault74,test};
 }
 object? Folder74(bool clear){
 if(test)return null;
 if(clear)File.Delete(settings74);
 else{
 using var dialog=new FolderBrowserDialog{Description="Pasta local para receber atualizações assinadas do Pulse"};
 if(dialog.ShowDialog(this)!=DialogResult.OK)return null;
 if(dialog.SelectedPath.StartsWith(@"\")||!Path.IsPathFullyQualified(dialog.SelectedPath))throw new Exception("Escolha uma pasta local.");
 Directory.CreateDirectory(Path.GetDirectoryName(settings74)!);
 File.WriteAllText(settings74,dialog.SelectedPath);
 }
 return Check74();
 }
 bool Diagnostic74(System.Text.Json.JsonElement info){
 using var dialog=new SaveFileDialog{Filter="Diagnóstico Pulse|*.json",FileName="Pulse-7.4-diagnostico.json",DefaultExt="json"};
 if(dialog.ShowDialog(this)!=DialogResult.OK)return false;
 bool Flag(string key)=>info.TryGetProperty(key,out var f)&&f.ValueKind==System.Text.Json.JsonValueKind.True;
 var report=new {system=Check74(),game=Flag("game"),replay=Flag("replay"),pp=Flag("pp"),obs=Flag("obs"),uiError=Flag("fault")};
 File.WriteAllText(dialog.FileName,System.Text.Json.JsonSerializer.Serialize(report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
 return true;
 }
}

