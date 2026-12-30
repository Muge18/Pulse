using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Cryptography;
using Microsoft.Win32;
using System.Reflection;
[assembly:AssemblyVersion("7.4.0.0")]
[assembly:AssemblyTitle("Pulse 7.4 Beta")]
class Package {
 static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string home=Path.Combine(local,"Programs","PulseBeta");
 const string key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PulseBeta";
 static string App {get{return Path.Combine(home,"Pulse.exe");}}
 static string Start {get{return Path.Combine(home,"PulseStart.exe");}}
 static string Link {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Pulse Beta.lnk");}}
 static string Config {get{return Path.Combine(local,"PulseStudio","updates.txt");}}
 static Version Ver(string f){var v=FileVersionInfo.GetVersionInfo(f);return new Version(v.FileMajorPart,v.FileMinorPart,v.FileBuildPart,v.FilePrivatePart);}
 static void Put(string dest,Stream s){
 string temp=dest+"."+Guid.NewGuid().ToString("N");
 try{
 using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))s.CopyTo(file);
 if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
 }finally{File.Delete(temp);}
 }
 static void Extract(string name){
 using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))Put(Path.Combine(home,name),s);
 }
 static void Update(string package){
 if(!File.Exists(package))return;
 string temp=Path.Combine(home,Guid.NewGuid().ToString("N")+".exe");
 try{
 byte[] sig=new byte[256];
 using(var data=File.OpenRead(package)){
 if(data.Length>200000000||data.Read(sig,0,256)!=256)throw new InvalidDataException();
 using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))data.CopyTo(output);
 }
 using(var rsa=new RSACryptoServiceProvider(new CspParameters(24)))
 using(var pub=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("public.xml")))
 using(var stream=File.OpenRead(temp)){
 rsa.PersistKeyInCsp=false;rsa.FromXmlString(pub.ReadToEnd());
 if(!rsa.VerifyHash(SHA256.Create().ComputeHash(stream),CryptoConfig.MapNameToOID("SHA256"),sig))throw new InvalidDataException();
 }
 if(Ver(temp)>Ver(App))File.Replace(temp,App,null);
 }finally{File.Delete(temp);}
 }
 static void Install(bool live){
 Directory.CreateDirectory(home);
 if(File.Exists(App)&&Ver(App)>new Version(7,4,0,0))throw new Exception("Já existe uma versão mais recente.");
 Extract("Pulse.exe");Extract("PulseStart.exe");Extract("Guia.txt");Extract("COPYING.txt");Extract("LICENSE-rosu.txt");
 if(!live)return;
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic l=shell.CreateShortcut(Link);
 l.TargetPath=Start;l.Arguments="";l.WorkingDirectory=home;l.IconLocation=Start+",0";l.Save();
 using(var k=Registry.CurrentUser.CreateSubKey(key)){
 k.SetValue("DisplayName","Pulse Beta");k.SetValue("DisplayVersion","7.4.0");k.SetValue("DisplayIcon",Start);
 k.SetValue("UninstallString","\""+Start+"\" /remove");
 }
 }
 static void Remove(){
 if(MessageBox.Show("Remover o Pulse Beta e o atalho? Seus presets serão mantidos.","Pulse",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 foreach(string f in new[]{"Pulse.exe","Guia.txt","COPYING.txt","LICENSE-rosu.txt","PulseStart.exe"})File.Delete(Path.Combine(home,f));
 File.Delete(Link);File.Delete(Config);Registry.CurrentUser.DeleteSubKeyTree(key,false);
 if(Directory.Exists(home)&&Directory.GetFileSystemEntries(home).Length==0)Directory.Delete(home);
 }
 [STAThread] static int Main(string[] args){
 Application.EnableVisualStyles();
 string arg=args.Length==0?"":args[0];
 try{
 if(arg=="/check"){
 home=Path.Combine(Path.GetTempPath(),"Pulse-Test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(home);
 try{
 Install(false);
 if(Ver(App).Major!=7||!File.Exists(Start))return 3;
 string pkg=Path.Combine(home,"test.pulse");File.Copy(args[1],pkg);File.Copy(typeof(string).Assembly.Location,App,true);Update(pkg);if(Ver(App).Major!=7)return 5;
 using(var s=File.OpenWrite(pkg)){s.Position=28;s.WriteByte(42);s.SetLength(s.Length-1);}
 try{Update(pkg);return 4;}catch(InvalidDataException){}
 return 0;
 }finally{foreach(var f in Directory.GetFiles(home))File.Delete(f);Directory.Delete(home);}
 }
 if(arg=="/remove"){
 string helper=Path.Combine(Path.GetTempPath(),"Pulse-"+Guid.NewGuid().ToString("N")+".exe");
 File.Copy(Start,helper);Process.Start(helper,"/finish");return 0;
 }
 if(arg=="/finish"){System.Threading.Thread.Sleep(800);Remove();return 0;}
#if SETUP
 using(var form=new Form()){
 form.Text="Pulse 7.4 Beta";form.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 form.StartPosition=FormStartPosition.CenterScreen;form.FormBorderStyle=FormBorderStyle.FixedDialog;
 form.MaximizeBox=false;form.Font=new Font("Segoe UI",10);form.ClientSize=new Size(488,276);
 form.BackColor=Color.FromArgb(19,21,33);form.ForeColor=Color.White;
 form.Controls.Add(new Label{Left=26,Top=22,Width=430,Height=53,Text="◉  Pulse   /   7.4 Beta",Font=new Font("Segoe UI",20,FontStyle.Bold),ForeColor=Color.FromArgb(255,130,178)});
 form.Controls.Add(new Label{Left=28,Top=86,Width=435,Height=108,Text="Estúdio de overlays para osu!stable e lazer\n\nInstalar para este usuário e criar um atalho na área de trabalho. Seus presets serão preservados."});
 var ok=new Button{Text="Instalar e abrir",Left=272,Top=204,Width=185,Height=45,BackColor=Color.FromArgb(255,130,178),ForeColor=Color.Black,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
 form.Controls.Add(ok);form.AcceptButton=ok;
 if(form.ShowDialog()!=DialogResult.OK)return 0;
 }
 Install(true);
#else
 if(File.Exists(Config)){
 try{string dir=File.ReadAllText(Config);if(Path.IsPathRooted(dir)&&!dir.StartsWith(@"\\"))Update(Path.Combine(dir,"Pulse.pulse"));}
 catch{MessageBox.Show("Não foi possível aplicar a atualização. A versão instalada será aberta.","Pulse");}
 }
#endif
 Process.Start(new ProcessStartInfo(App){WorkingDirectory=home});return 0;
 }catch(Exception e){if(arg=="/check")File.WriteAllText("check-error.log",e.ToString());else MessageBox.Show("Feche o Pulse e tente novamente.\n"+e.Message,"Pulse");return 1;}
 }
}



