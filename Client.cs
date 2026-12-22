using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Http;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using D=System.Collections.Generic.Dictionary<string,object>;
using Path=System.IO.Path;
[assembly:System.Reflection.AssemblyTitle("ShieldVPN")]
[assembly:System.Reflection.AssemblyProduct("ShieldVPN")]
[assembly:System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.2.0.0")]
public class State {
 public List<Profile> Servers=new List<Profile>();
 public string Instance=Guid.NewGuid().ToString("N"); public List<string> ServiceSources=new List<string>();
 public bool Motion=true,Lock,NoQuic,Dns,Auto,Tray,Boot;
 public string Domains="",Apps=""; public int Effect; public long Last;
 public int Selected,Color;
 public bool Compact,Light,Tun,Ru;
}
partial class Client:Window {
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string file=Path.Combine(File.Exists(Path.Combine(root,"portable.flag"))?root:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShieldVPN"),"profiles.dat");
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16000000};
 State s=new State();
 Process core;
 static string backup=file+".proxy";
 const string settings=@"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
 [System.Runtime.InteropServices.DllImport("wininet.dll")]
 static extern bool InternetSetOption(IntPtr h,int option,IntPtr buffer,int size);
 static void Snapshot(){
  using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(settings)){
   var values=new D();
   foreach(string key in new[]{"ProxyEnable","ProxyServer","ProxyOverride"})values[key]=k.GetValue(key);
   File.WriteAllText(backup,json.Serialize(values));
  }
 }
 static void RestoreProxy(){
  if(!File.Exists(backup))return;
  using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(settings,true)){
   if((string)k.GetValue("ProxyServer")=="127.0.0.1:17891"){
    foreach(var item in json.Deserialize<D>(File.ReadAllText(backup))){
     if(item.Value==null)k.DeleteValue(item.Key,false);else k.SetValue(item.Key,item.Value);
    }
    InternetSetOption(IntPtr.Zero,39,IntPtr.Zero,0);
    InternetSetOption(IntPtr.Zero,37,IntPtr.Zero,0);
   }
  }
  File.Delete(backup);
 }
 string page="Главная",message="";
 Brush ink,accent,glass,dim;
 StackPanel body;
 bool busy;
 const string site="https://shieldboost.kwizzd.ru/api/";
 static Brush B(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 void Save(){
  s.ServiceSources.RemoveAll(x=>!s.Servers.Any(p=>p.Source==x));
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  File.WriteAllBytes(file+".new",ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(s)),null,DataProtectionScope.CurrentUser));
  if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);
 }
 Client(bool test=false){
  preview=test;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName).Handle,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(48,48));
  Title="ShieldVPN";WindowStartupLocation=WindowStartupLocation.CenterScreen;Height=690;MinHeight=540;FontFamily=new FontFamily("Segoe UI");
  if(!test&&File.Exists(file))s=json.Deserialize<State>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser)));
  if(!test){RestoreProxy();Timers();}
  if(s.Servers.Count==0)page="Импорт";
  Closing+=(o,e)=>{closed=true;Stop();};
  Draw();
 }
 async void Run(Func<Task> work){
  if(busy)return;busy=true;
  try{var task=work();Draw();await task;Save();}
  catch(FormatException){message="Нет поддерживаемых ссылок. Проверьте формат подписки.";}
  catch(HttpRequestException){message="Ошибка сети или отказ сервиса. Проверьте адрес и данные входа.";}
  catch(Exception){message="Операция не завершена. Проверьте сеть, профиль и права запуска.";}
  finally{waitTg=false;busy=false;Draw();}
 }
 static HttpClient Http(){
  HttpMessageHandler handler=new HttpClientHandler{AllowAutoRedirect=false};
#if TEST
  handler=new MockService();
#endif
  var h=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(25),MaxResponseContentBufferSize=4194304};
  h.DefaultRequestHeaders.UserAgent.ParseAdd("ShieldVPN/0.2");return h;
 }
 HttpClient SubscriptionHttp(string source,bool service=false){
  var h=Http();
  if(service||s.ServiceSources.Contains(source)){
   h.DefaultRequestHeaders.Add("x-hwid",s.Instance);
   h.DefaultRequestHeaders.Add("x-device-os","Windows");
   h.DefaultRequestHeaders.Add("x-device-model","ShieldVPN Desktop");
  }
  return h;
 }
 async Task Import(string input,bool service=false){
  string source="";
  if(input.StartsWith("https://",StringComparison.OrdinalIgnoreCase)&&!input.Contains("\n")){
   source=input;using(var h=SubscriptionHttp(source,service))input=await h.GetStringAsync(source);
  }
  var list=await Task.Run(()=>Profile.Read(input,source));
  if(source!=""){
   s.Servers.RemoveAll(x=>x.Source==source);
   if(service&&!s.ServiceSources.Contains(source))s.ServiceSources.Add(source);
  }
  s.Last=DateTime.UtcNow.Ticks;filter=null;query="";favorites=false;s.Selected=s.Servers.Count;s.Servers.AddRange(list);message="Добавлено серверов: "+list.Count;page="Главная";
 }
 async Task Login(string email,string password){
  using(var h=Http()){
   D profile=null;
   if(email!=null){
    var r=await h.PostAsync(site+"web/login",new StringContent(json.Serialize(new {email,password}),Encoding.UTF8,"application/json"));
    profile=(D)json.Deserialize<D>(await r.EnsureSuccessStatusCode().Content.ReadAsStringAsync())["profile"];
   }else{
    var r=await h.PostAsync(site+"web-auth/start",new StringContent(""));
    var data=json.Deserialize<D>(await r.EnsureSuccessStatusCode().Content.ReadAsStringAsync());
    var url=new Uri((string)data["bot_url"]);if(url.Scheme!="https"||url.Host!="t.me")throw new Exception();
#if !TEST
    Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});
#endif
    waitTg=true;message="Подтвердите вход в Telegram";Draw();
    for(int i=0;i<120;i++){
#if !TEST
     await Task.Delay(2500);
#endif
     if(!waitTg||closed){message="Вход отменён";return;}
     var status=(string)json.Deserialize<D>(await h.GetStringAsync(site+"web-auth/poll?token="+Uri.EscapeDataString((string)data["token"])))["status"];
     if(status=="expired")break;
     if(status=="confirmed"){profile=json.Deserialize<D>(await h.GetStringAsync(site+"web/me"));break;}
    }
   }
   if(profile==null){message="Время входа истекло";return;}
   object sub,linkValue;
   var subscription=profile.TryGetValue("subscription",out sub)?sub as D:profile;
   var link=subscription!=null&&subscription.TryGetValue("subscription_url",out linkValue)?linkValue as string:null;
   if(String.IsNullOrEmpty(link)){message="В аккаунте нет подписки";return;}
   await Import(link,true);
  }
 }
 Process Launch(string verb,string cfg){
  var info=new ProcessStartInfo(Path.Combine(root,"sing-box.exe"),verb+" -c stdin"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
  var p=Process.Start(info);p.BeginErrorReadLine();
  var bytes=Encoding.UTF8.GetBytes(cfg);p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);p.StandardInput.Close();return p;
 }
 async Task Start(Profile profile){
  apiKey=Guid.NewGuid().ToString("N");since=DateTime.Now;previousTime=since;previousTotal=0;traffic="↓  0 Б      ↑  0 Б";
  string cfg=profile.Config(s.Tun,s.Ru,apiKey,s.NoQuic,s.Dns,s.Domains,s.Apps);
  using(var check=Launch("check",cfg)){
   await Task.Run(()=>check.WaitForExit());if(check.ExitCode!=0){message="Ядро отклонило конфигурацию";return;}
  }
  if(closed)return;
  if(!s.Tun)Snapshot();
  else if(!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator)){
   message="Для TUN запустите клиент от имени администратора.";return;
  }
  var proc=core=Launch("run",cfg);
  proc.Exited+=(o,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(core==proc){if(!s.Tun&&s.Lock){locked=true;core=null;proc.Dispose();page="Главная";}else Stop();message="Ядро остановлено. Проверьте права и порт 17891.";Draw();}}));proc.EnableRaisingEvents=true;
  await Task.Delay(750);
 }
 bool closed;
 void Stop(){
  if(locked){RestoreProxy();locked=false;}
  var p=core;core=null;if(p==null)return;
  try{if(!p.HasExited)p.Kill();p.WaitForExit();}finally{p.Dispose();RestoreProxy();}
 }
 [STAThread] static void Main(string[] args){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
#if TEST
  if(args.Length==1&&args[0]=="--smoke"){
   try{
    var app=new Application();var c=new Client(true);c.Render("welcome");
    foreach(var tab in new[]{"Аккаунт","Почта"}){c.page=tab;c.Render(tab);}
    c.s.Servers=Profile.Read("vless://11111111-2222-4333-8444-555555555555@example.org:443?security=tls#Amsterdam 01","https://example.org/demo");
    c.times[c.s.Servers[0]]=42;
    foreach(var tab in c.tabs){
     c.page=tab;
     foreach(bool small in new[]{false,true}){
      c.s.Compact=small;c.Render(tab+(small?"-mini":""));
     }
    }
    c.s.Light=true;c.s.Effect=1;c.s.Compact=false;c.page="Оформление";c.Render("dawn");
    c.Verify();
    c.Close();app.Shutdown();return;
   }catch(Exception ex){File.WriteAllText(Path.Combine(root,"..","smoke.log"),ex.ToString());Environment.Exit(1);}
  }
#endif
  bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\ShieldVpnDesktop",out first)){
   if(!first)return;
   try{new Application().Run(new Client());}catch(Exception){MessageBox.Show("Не удалось открыть ShieldVPN. Проверьте доступ к profiles.dat и учётную запись Windows.");}
  }
 }
}
