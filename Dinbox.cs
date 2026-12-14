using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;

class Dinbox {
 const string Name="DinboxTV_261", Package="tv.dinboxtv.stb";
 static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string sdk=Path.Combine(local,@"Android\Sdk"), home=Path.Combine(local,"DinboxTV","avd");
 static string adb=Path.Combine(sdk,@"platform-tools\adb.exe"), emulator=Path.Combine(sdk,@"emulator\emulator.exe");
 static string log=Path.Combine(local,"DinboxTV","startup.log");
 static Label status;
 static bool test;
 [StructLayout(LayoutKind.Sequential)] struct Bounds {public int left,top,right,bottom;}
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int command);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Bounds b);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int d,uint flags);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr a,IntPtr b);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Bounds b);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 static bool Maximize(){
   for(int i=0;i<10;i++){
     foreach(var p in Process.GetProcessesByName("qemu-system-x86_64"))
     using(p){
       if(p.MainWindowTitle!="Android Emulator - "+Name+":5584")continue;
       var h=p.MainWindowHandle;
       if(h==IntPtr.Zero)continue;
       if(IsIconic(h)){ShowWindowAsync(h,9);Thread.Sleep(350);}
       Bounds b,c;
       if(!GetWindowRect(h,out b)||!GetClientRect(h,out c))continue;
       var work=Screen.FromHandle(h).WorkingArea;
       int dx=b.right-b.left-c.right,dy=b.bottom-b.top-c.bottom;
       int scale=Math.Min((work.Width-dx-60)/16,(work.Height-dy)/9);
       int w=scale*16+dx,d=scale*9+dy;
       PostMessage(h,0x231,IntPtr.Zero,IntPtr.Zero);
       SetWindowPos(h,IntPtr.Zero,work.X+(work.Width-w-50)/2,work.Y+(work.Height-d)/2,w,d,0x0004);
       PostMessage(h,0x232,IntPtr.Zero,IntPtr.Zero);
       Thread.Sleep(1200);
       if(!GetWindowRect(h,out b))continue;
       Report("Window "+(b.right-b.left)+" x "+(b.bottom-b.top)+" at "+b.left+","+b.top+" work area "+work+" maximised="+IsZoomed(h));
       return Math.Abs(b.bottom-b.top-d)<15;
     }
     Thread.Sleep(250);
   }
   return false;
 }
 static void Report(string message){
   File.AppendAllText(log,DateTime.Now.ToString("T")+" "+message+Environment.NewLine);
   if(status!=null) status.BeginInvoke(new Action(delegate{status.Text=message;}));
 }
 static string Run(string args,int seconds=10){
   var info=new ProcessStartInfo(adb,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
   using(var p=Process.Start(info)){
     var output=p.StandardOutput.ReadToEndAsync();
     var error=p.StandardError.ReadToEndAsync();
     if(!p.WaitForExit(seconds*1000)){p.Kill();throw new Exception("Android timed out during "+args.Split(' ').Last());}
     return (output.Result+" "+error.Result).Trim();
   }
 }
 static void Extract(string resource,string path){
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
   using(var f=File.Create(path)) s.CopyTo(f);
 }
 static void Launch(){
   Directory.CreateDirectory(home);
   File.WriteAllText(log,"");
   Report("Checking Android tools…");
   if(!File.Exists(adb)||!File.Exists(emulator)||!File.Exists(Path.Combine(sdk,@"system-images\android-37.0\google_apis_playstore\x86_64\system.img")))
     throw new Exception("Dinbox needs Android Studio’s emulator, platform tools and Android 37.0 Google Play x86_64 image in "+sdk);
   string dir=Path.Combine(home,Name+".avd");
   Directory.CreateDirectory(dir);
   File.WriteAllText(Path.Combine(home,Name+".ini"),"avd.ini.encoding=UTF-8\r\npath="+dir+"\r\ntarget=android-37.0\r\n");
   string config=Path.Combine(dir,"config.ini");
   if(!File.Exists(config)) Extract("config",config);
   string target="-s emulator-5584 ";
   Process child=null;
   if(!Run("devices",30).Contains("emulator-5584\t")){
     Report("Starting Android. First launch may take a few minutes.");
     var info=new ProcessStartInfo(emulator,"-avd "+Name+" -port 5584 -no-snapshot -no-boot-anim -no-metrics"+(test?" -no-window -no-audio":"")){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=sdk};
     info.EnvironmentVariables["ANDROID_AVD_HOME"]=home;
     info.EnvironmentVariables["ANDROID_HOME"]=sdk;
     info.EnvironmentVariables["ANDROID_SDK_ROOT"]=sdk;
     child=Process.Start(info);
   }
   var timer=Stopwatch.StartNew();
   while(Run(target+"shell getprop sys.boot_completed")!="1"){
     if(child!=null && child.HasExited && child.ExitCode!=0)throw new Exception("Emulator exited with code "+child.ExitCode+". Check hardware acceleration and port 5584.");
     if(timer.Elapsed.TotalMinutes>4) throw new Exception("Android did not finish starting. Close the Dinbox emulator and retry.");
     Thread.Sleep(1500);
   }
   if(Run(target+"emu avd name").Split('\r','\n')[0]!=Name) throw new Exception("Port 5584 is in use by another emulator. Dinbox left it unchanged.");
   Run(target+"shell wm dismiss-keyguard");
   if(!Run(target+"shell dumpsys package "+Package).Contains("versionCode=2060100 ")){
     Report("Installing Dinbox.TV 2.6.1…");
     string path=Path.Combine(home,"Dinbox.apk");
     try{
       Extract("app",path);
       using(var hash=SHA256.Create())
       using(var f=File.OpenRead(path))
         if(BitConverter.ToString(hash.ComputeHash(f)).Replace("-","")!="301F8F5A23287A5D40C51F3C3F774768B437CEB307913F0E8F4182A739FDB0B9") throw new Exception("APK checksum failed.");
       string result=Run(target+"install -r \""+path+"\"",120);
       if(!result.Contains("Success")) throw new Exception(result);
     } finally{File.Delete(path);}
   }
   Report("Opening Dinbox.TV…");
   string launch=Run(target+"shell am start -W -n "+Package+"/ru.dienet.wolfy.tv.androidstb.view.SplashActivity",45);
   if(!launch.Contains("Status: ok") && !launch.Contains("Activity not started, intent has been delivered"))throw new Exception(launch);
   Thread.Sleep(3500);
   if(!Run(target+"shell pidof "+Package).Any(char.IsDigit))throw new Exception("Dinbox closed during startup.");
   if(!test)try{Maximize();}catch(Exception ex){Report("Window sizing skipped. "+ex.Message);}
   Report("Dinbox started.");
 }
 [STAThread] static int Main(string[] args){
   SetProcessDPIAware();
   if(args.Contains("--maximize-only"))return Maximize()?0:1;
   test=args.Contains("--test");
   bool acquired;
   using(var mutex=new Mutex(true,@"Local\DinboxTVLauncher261",out acquired)){
     if(!acquired)return 2;
     if(test){try{Launch();return 0;}catch(Exception e){Report(e.ToString());return 1;}}
     Application.EnableVisualStyles();
     var form=new Form{Text="Dinbox.TV",Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),ClientSize=new Size(440,130),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,ControlBox=false,BackColor=Color.FromArgb(19,29,45),ForeColor=Color.White};
     status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",12),Padding=new Padding(15)};
     form.Controls.Add(status);
     form.Controls.Add(new ProgressBar{Dock=DockStyle.Bottom,Height=6,Style=ProgressBarStyle.Marquee});
     form.Shown+=async delegate{
       try{await System.Threading.Tasks.Task.Run((Action)Launch);}
       catch(Exception e){MessageBox.Show(form,e.Message,"Dinbox.TV",MessageBoxButtons.OK,MessageBoxIcon.Error);}
       form.Close();
     };
     Application.Run(form);
     return 0;
   }
 }
}
