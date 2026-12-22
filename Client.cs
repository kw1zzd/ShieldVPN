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
using System.Windows.Markup;
using System.Windows.Threading;
using D=System.Collections.Generic.Dictionary<string,object>;
using Path=System.IO.Path;
public class State {
 public List<Profile> Servers=new List<Profile>();
 public int Selected,Color;
 public bool Compact,Light,Tun,Ru;
}
class Client:Window {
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
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  File.WriteAllBytes(file+".new",ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(s)),null,DataProtectionScope.CurrentUser));
  if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);
 }
 Client(){
  Title="ShieldVPN";WindowStartupLocation=WindowStartupLocation.CenterScreen;Height=690;MinHeight=540;FontFamily=new FontFamily("Segoe UI");
  if(File.Exists(file))s=json.Deserialize<State>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser)));
  RestoreProxy();
  Closing+=(o,e)=>{closed=true;Stop();};
  Draw();
 }
 TextBlock Label(Panel p,string t,double size,Brush color,bool center=false){
  var l=new TextBlock{Text=t,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6,5,6,6),FontWeight=size>=19?FontWeights.SemiBold:FontWeights.Normal,TextAlignment=center?TextAlignment.Center:TextAlignment.Left};p.Children.Add(l);return l;
 }
 Button Btn(Panel p,string t,Action act,bool hot=false,int circle=0){
  var b=new Button{Content=t,Background=hot?accent:glass,Foreground=hot?B("#10162A"):ink,FontSize=circle>0?56:14,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4),Padding=new Thickness(14,12,14,12),Cursor=System.Windows.Input.Cursors.Hand,IsEnabled=!busy};
  b.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' BorderBrush='#35FFFFFF' BorderThickness='1' CornerRadius='"+(circle>0?90:15)+"' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate>");
  if(circle>0){b.Width=b.Height=circle;b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=48,ShadowDepth=0,Opacity=.38,Color=((SolidColorBrush)accent).Color};}
  b.MouseEnter+=(o,e)=>b.Opacity=.79;b.MouseLeave+=(o,e)=>b.Opacity=1;
  b.Click+=(o,e)=>{try{message="";act();Save();Draw();}catch(Exception){message="Не удалось выполнить действие. Проверьте доступ к файлам.";Draw();}};
  p.Children.Add(b);return b;
 }
 void Draw(){
  MinWidth=s.Compact?350:740;Width=s.Compact?402:860;
  ink=B(s.Light?"#132039":"#F3F6FF");dim=B(s.Light?"#475473":"#B4BED9");glass=B(s.Light?"#88FFFFFF":"#16FFFFFF");
  accent=B(new[]{"#80E7DB","#AEACFF","#FFAB99","#86C7FF"}[s.Color]);
  Background=new RadialGradientBrush{GradientOrigin=new Point(.8,.05),Center=new Point(.8,.05),RadiusX=.9,RadiusY=1,GradientStops=new GradientStopCollection{new GradientStop(((SolidColorBrush)accent).Color,0),new GradientStop(s.Light?Colors.AliceBlue:Color.FromRgb(36,46,74),.38),new GradientStop(s.Light?Colors.Lavender:Color.FromRgb(12,16,30),1)}}; 
  var dock=new DockPanel{Margin=new Thickness(s.Compact?12:22)};Content=dock;
  var nav=new StackPanel{Width=s.Compact?double.NaN:202,Margin=new Thickness(0,0,s.Compact?0:20,8)};
  DockPanel.SetDock(nav,s.Compact?Dock.Top:Dock.Left);dock.Children.Add(nav);
  Label(nav,"◈  ShieldVPN",23,ink);
  Panel links=s.Compact?(Panel)new WrapPanel():nav;if(s.Compact)nav.Children.Add(links);
  foreach(var item in new[]{"Главная","Серверы","Импорт","Аккаунт","Настройки"}){
   Btn(links,s.Compact?item.Substring(0,3):item,()=>page=item,page==item).ToolTip=item;
  }
  if(!s.Compact){Label(nav,"",22,dim);Btn(nav,"▣   Свернуть панель",()=>s.Compact=true);Label(nav,"Windows   /   0.1 alpha",12,dim);}
  body=new StackPanel();
  dock.Children.Add(new Border{Background=glass,CornerRadius=new CornerRadius(26),BorderThickness=new Thickness(1),BorderBrush=B("#35FFFFFF"),Padding=new Thickness(s.Compact?12:26),Child=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  if(message!="")Label(body,message,14,ink,true);
  if(busy){Label(body,"Подождите…",17,ink,true);return;}
  bool on=core!=null;
  var current=s.Servers.ElementAtOrDefault(s.Selected);
  if(page=="Главная"){
   Label(body,s.Tun?"TUN   /   WINDOWS":"СИСТЕМНЫЙ ПРОКСИ",12,ink,true);
   Label(body,on?"Ядро запущено":"Отключено",29,ink,true);
   var power=Btn(body,"\uE7E8",()=>{if(on)Stop();else if(current==null)page="Импорт";else Run(()=>Start(current));},true,144);
   power.Margin=new Thickness(4,s.Compact?14:44,4,s.Compact?14:44);power.ToolTip=on?"Отключить":"Подключить";
   Label(body,current==null?"Добавьте первый сервер":current.Name,21,ink,true);
   Label(body,current==null?"Ссылка, файл или аккаунт ShieldBoost":current.Node["type"]+"   ·   "+current.Node["server"],14,dim,true);
   Btn(body,current==null?"+   Импортировать":"Выбрать сервер",()=>page=current==null?"Импорт":"Серверы");
   if(s.Compact)Btn(body,"Развернуть",()=>s.Compact=false);
   return;
  }
  Label(body,page,26,ink);
  if(on){Label(body,"Для изменения конфигурации отключитесь.",15,ink);Btn(body,"Отключить",Stop);return;}
  if(page=="Серверы"){
   Btn(body,"+   Добавить",()=>page="Импорт");
   foreach(var server in s.Servers){
    Btn(body,server.Name+"   ·   "+server.Node["type"],()=>{s.Selected=s.Servers.IndexOf(server);page="Главная";},current==server);
   }
   if(current!=null){
    if(current.Source!="")Btn(body,"Обновить подписку",()=>Run(()=>Import(current.Source)));
    Btn(body,"Удалить выбранный сервер",()=>{s.Servers.Remove(current);s.Selected=0;});
   }
  }else if(page=="Настройки"){
   Btn(body,s.Compact?"Полный интерфейс":"Компактный интерфейс",()=>s.Compact=!s.Compact);
   Btn(body,s.Light?"Тёмная тема":"Светлая тема",()=>s.Light=!s.Light);
   var row=new WrapPanel();body.Children.Add(row);
   foreach(var i in Enumerable.Range(0,4))Btn(row,new[]{"Мята","Ирис","Коралл","Небо"}[i],()=>s.Color=i,s.Color==i);
   Btn(body,s.Tun?"Режим    /    TUN":"Режим    /    Системный прокси",()=>s.Tun=!s.Tun);
   Label(body,s.Tun?"Запустите клиент от администратора.":"Только приложения, использующие прокси Windows.",14,dim);
   Btn(body,".ru, .su, .рф напрямую    "+(s.Ru?"Вкл":"Выкл"),()=>s.Ru=!s.Ru);
   Label(body,"Правило действует, когда ядру известно имя домена.",13,dim);
  }else if(page=="Импорт"){
   Label(body,"HTTPS-подписка или ссылки серверов по одной на строку",15,ink);
   var box=new TextBox{Height=132,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(10),Margin=new Thickness(5),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};body.Children.Add(box);
   Btn(body,"Добавить",()=>Run(()=>Import(box.Text.Trim())),true);
   Btn(body,"Вставить из буфера и добавить",()=>Run(()=>Import(Clipboard.GetText().Trim())));
   Btn(body,"Открыть файл",()=>{var d=new Microsoft.Win32.OpenFileDialog();if(d.ShowDialog()==true)Run(()=>Import(File.ReadAllText(d.FileName).Trim()));});
   Btn(body,"Войти в ShieldBoost",()=>page="Аккаунт");
  }else{
   Label(body,"ShieldBoost   ·   shieldboost.kwizzd.ru",15,ink);
   Label(body,"После входа клиент загрузит подписку. Пароль не сохраняется.",14,dim);
   Label(body,"Почта",14,ink);var email=new TextBox{Padding=new Thickness(9)};body.Children.Add(email);
   Label(body,"Пароль",14,ink);var pass=new PasswordBox{Padding=new Thickness(9)};body.Children.Add(pass);
   Btn(body,"Войти по почте",()=>Run(()=>Login(email.Text.Trim(),pass.Password)),true);
   Btn(body,"Войти через Telegram",()=>Run(()=>Login(null,null)));
  }
 }
 async void Run(Func<Task> work){
  busy=true;
  try{var task=work();Draw();await task;Save();}
  catch(FormatException){message="Нет поддерживаемых ссылок. Проверьте формат подписки.";}
  catch(HttpRequestException){message="Ошибка сети или отказ сервиса. Проверьте адрес и данные входа.";}
  catch(Exception){message="Операция не завершена. Проверьте сеть, профиль и права запуска.";}
  finally{busy=false;Draw();}
 }
 static HttpClient Http(){
  var h=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(25),MaxResponseContentBufferSize=4194304};
  h.DefaultRequestHeaders.UserAgent.ParseAdd("ShieldVPN/0.1 sing-box/1.14.10");return h;
 }
 async Task Import(string input){
  string source="";
  if(input.StartsWith("https://",StringComparison.OrdinalIgnoreCase)&&!input.Contains("\n")){
   source=input;using(var h=Http())input=await h.GetStringAsync(source);
  }
  var list=await Task.Run(()=>Profile.Read(input,source));
  if(source!="")s.Servers.RemoveAll(x=>x.Source==source);
  s.Selected=s.Servers.Count;s.Servers.AddRange(list);message="Добавлено серверов: "+list.Count;page="Главная";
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
    Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});
    message="Подтвердите вход в Telegram";Draw();
    for(int i=0;i<120;i++){
     await Task.Delay(2500);
     var status=(string)json.Deserialize<D>(await h.GetStringAsync(site+"web-auth/poll?token="+Uri.EscapeDataString((string)data["token"])))["status"];
     if(status=="expired")break;
     if(status=="confirmed"){profile=json.Deserialize<D>(await h.GetStringAsync(site+"web/me"));break;}
    }
   }
   if(profile==null){message="Время входа истекло";return;}
   var link=(string)profile["subscription_url"];
   if(String.IsNullOrEmpty(link)){message="В аккаунте нет подписки";return;}
   await Import(link);
  }
 }
 Process Launch(string verb,string cfg){
  var info=new ProcessStartInfo(Path.Combine(root,"sing-box.exe"),verb+" -c stdin"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
  var p=Process.Start(info);p.BeginErrorReadLine();
  var bytes=Encoding.UTF8.GetBytes(cfg);p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);p.StandardInput.Close();return p;
 }
 async Task Start(Profile profile){
  string cfg=profile.Config(s.Tun,s.Ru);
  using(var check=Launch("check",cfg)){
   await Task.Run(()=>check.WaitForExit());if(check.ExitCode!=0){message="Ядро отклонило конфигурацию";return;}
  }
  if(closed)return;
  if(!s.Tun)Snapshot();
  var proc=core=Launch("run",cfg);
  proc.Exited+=(o,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(core==proc){Stop();message="Ядро остановлено. Проверьте права и порт 17891.";Draw();}}));proc.EnableRaisingEvents=true;
  await Task.Delay(750);
 }
 bool closed;
 void Stop(){
  var p=core;core=null;if(p==null)return;
  try{if(!p.HasExited)p.Kill();p.WaitForExit();}finally{p.Dispose();RestoreProxy();}
 }
 [STAThread] static void Main(string[] args){
  if(args.Length==1&&args[0]=="--smoke"){
   var app=new Application();var c=new Client();
   foreach(string tab in new[]{"Главная","Серверы","Импорт","Аккаунт","Настройки"}){
    c.page=tab;
    foreach(bool small in new[]{true,false}){
     c.s.Compact=small;c.Draw();c.Measure(new Size(c.Width,c.Height));c.Arrange(new Rect(0,0,c.Width,c.Height));
    }
   }
   c.Close();app.Shutdown();return;
  }
  bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\ShieldVpnDesktop",out first)){
   if(!first)return;
   try{new Application().Run(new Client());}catch(Exception){MessageBox.Show("Не удалось открыть ShieldVPN. Проверьте доступ к profiles.dat и учётную запись Windows.");}
  }
 }
}
