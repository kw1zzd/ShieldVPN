using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;
using Path=System.IO.Path;

partial class Client {
 bool waitTg,locked,polling;
 DateTime since,previousTime;
 long previousTotal;
 string traffic="↓  0 Б      ↑  0 Б",apiKey,filter,query="";
 int order;
 bool favorites;
 Dictionary<Profile,int> times=new Dictionary<Profile,int>();
 string PingLabel(Profile p){return !times.ContainsKey(p)?"Без замера":times[p]<0?"Нет ответа":times[p]+" мс";}
 async Task Ping(IEnumerable<Profile> nodes){
  var sem=new SemaphoreSlim(8);
  await Task.WhenAll(nodes.Select(async p=>{
   await sem.WaitAsync();
   try{
    using(var client=new TcpClient()){
     var sw=Stopwatch.StartNew();
     var t=client.ConnectAsync((string)p.Node["server"],Convert.ToInt32(p.Node["server_port"]));
     if(await Task.WhenAny(t,Task.Delay(3000))!=t){times[p]=-1;return;}
     await t;times[p]=(int)sw.ElapsedMilliseconds;
    }
   }catch{times[p]=-1;}finally{sem.Release();}
  }));
 }
 string SourceName(string src){
  if(String.IsNullOrEmpty(src))return "Ключи";
  return new Uri(src).Host+"  ·  "+(s.Servers.Select(x=>x.Source).Distinct().ToList().IndexOf(src)+1);
 }
 void Servers(){
  Label(body,page,26,ink);
  if(core!=null||locked){Label(body,"Отключитесь для смены сервера или подписки.",15,dim);Btn(body,"Вернуться",()=>page="Главная");return;}
  if(page=="Подписки"){
   Btn(body,"Добавить подписку",()=>page="Импорт",true,"\uE710");
   Toggle("Обновлять каждые 6 ч",s.Auto,()=>s.Auto=!s.Auto);
   foreach(var src in s.Servers.Select(p=>p.Source).Distinct()){
    var group=new StackPanel();PanelBox(body,group);
    Label(group,SourceName(src)+"   /   "+s.Servers.Count(p=>p.Source==src),16,ink);
    var actions=Row(group);
    Btn(actions,"Открыть",()=>{filter=src;page="Серверы";query="";favorites=false;});
    if(src!="")Mini(actions,"\uE72C","Обновить подписку",()=>Run(()=>Refresh(new[]{src})));
    Mini(actions,"\uE74D","Удалить группу",()=>{
     if(MessageBox.Show("Удалить все серверы этой группы?","ShieldVPN",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
      var prev=s.Servers.ElementAtOrDefault(s.Selected);s.Servers.RemoveAll(p=>p.Source==src);filter=null;
      s.Selected=Math.Max(0,s.Servers.IndexOf(prev));if(s.Servers.Count==0)page="Импорт";
     }
    });
   }
   return;
  }
  var row=Row(body);
  Btn(row,new[]{"По порядку","По имени","По пингу"}[order],()=>order=(order+1)%3);
  Mini(row,favorites?"\uE735":"\uE734","Избранные",()=>favorites=!favorites);
  Mini(row,"\uE968","Измерить TCP-пинг",()=>Run(()=>Ping(Visible().Where(Tcp).ToList())));
  Mini(row,"\uE72C","Обновить подписки",()=>Run(()=>Refresh(Sources())));
  Mini(row,"\uE710","Добавить",()=>page="Импорт");
  if(filter!=null)Btn(body,SourceName(filter)+"   ×",()=>filter=null);
  Label(body,"Поиск по названию или протоколу",13,dim);
  var search=Field(body,query);
  Btn(body,"Выбрать по TCP-пингу",()=>Run(async ()=>{
   var candidates=Visible().Where(Tcp).ToList();await Ping(candidates);
   var best=candidates.Where(x=>times[x]>=0).OrderBy(x=>times[x]).FirstOrDefault();
   if(best==null)message="Нет доступных TCP-серверов";
   else{s.Selected=s.Servers.IndexOf(best);page="Главная";}
  }),false,"\uE945");
  var list=new StackPanel();body.Children.Add(list);
  int limit=40;
  Action render=null;
  render=()=>{
   list.Children.Clear();var selected=s.Servers.ElementAtOrDefault(s.Selected);
   var all=Visible().ToList();
   if(all.Count==0)Label(list,"Серверы не найдены",15,dim);
   foreach(var p in all.Take(limit)){
    var line=new DockPanel();list.Children.Add(line);
    var ops=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    DockPanel.SetDock(ops,Dock.Right);line.Children.Add(ops);
    Mini(ops,p.Favorite?"\uE735":"\uE734","Избранное",()=>p.Favorite=!p.Favorite);
    if(Tcp(p))Mini(ops,"\uE968","Проверить TCP",()=>Run(()=>Ping(new[]{p})));
    Mini(ops,"\uE74D","Удалить",()=>{
     if(MessageBox.Show("Удалить сервер?","ShieldVPN",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
     s.Servers.Remove(p);s.Selected=Math.Max(0,s.Servers.IndexOf(selected));if(s.Servers.Count==0)page="Импорт";
    });
    var b=Btn(line,"",()=>{s.Selected=s.Servers.IndexOf(p);page="Главная";},p==selected);
    b.HorizontalContentAlignment=HorizontalAlignment.Left;
    var labels=new StackPanel{MaxWidth=small?171:370};b.Content=labels;
    labels.Children.Add(new TextBlock{Text=p.Name,TextTrimming=TextTrimming.CharacterEllipsis});
    labels.Children.Add(new TextBlock{Text=p.Node["type"]+"   ·   "+(Tcp(p)?PingLabel(p):"UDP"),FontSize=12,Opacity=.78});
   }
   if(all.Count>limit){var next=Btn(list,"Ещё 40",()=>{limit+=40;render();},false,null,false);}
  };
  search.TextChanged+=(o,e)=>{query=search.Text;limit=40;render();};render();
 }
 static bool Tcp(Profile p){return !new[]{"tuic","hysteria2"}.Contains((string)p.Node["type"]);}
 IEnumerable<Profile> Visible(){
  var nodes=s.Servers.Where(p=>(filter==null||p.Source==filter)&&(!favorites||p.Favorite)&&(p.Name+" "+p.Node["type"]).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0);
  if(order==1)return nodes.OrderBy(p=>p.Name);
  if(order==2)return nodes.OrderBy(p=>times.ContainsKey(p)&&times[p]>=0?times[p]:int.MaxValue);
  return nodes;
 }
 string[] Sources(){return s.Servers.Select(p=>p.Source).Where(x=>!String.IsNullOrEmpty(x)).Distinct().ToArray();}
 async Task Refresh(string[] sources){
  int count=0;
  foreach(string src in sources){
   try{
    using(var h=SubscriptionHttp(src)){
     var raw=await h.GetStringAsync(src);var fresh=await Task.Run(()=>Profile.Read(raw,src));
     var old=s.Servers.Where(x=>x.Source==src).ToList();var selected=s.Servers.ElementAtOrDefault(s.Selected);
     var stars=new HashSet<string>(old.Where(p=>p.Favorite).Select(p=>p.Name));
     foreach(var p in fresh)p.Favorite=stars.Contains(p.Name);
     int idx=s.Servers.FindIndex(x=>x.Source==src);if(idx<0)continue;
     s.Servers.RemoveAll(x=>x.Source==src);s.Servers.InsertRange(idx,fresh);
     if(selected!=null&&selected.Source==src)selected=fresh.FirstOrDefault(x=>x.Name==selected.Name)??fresh[0];
     s.Selected=Math.Max(0,s.Servers.IndexOf(selected));count++;
    }
   }catch(Exception){}
  }
  s.Last=DateTime.UtcNow.Ticks;times.Clear();
  message=sources.Length==0?"Нет подписок для обновления":"Обновлено подписок: "+count+" из "+sources.Length;
 }
 void Qr(){
  var picker=new Microsoft.Win32.OpenFileDialog{Filter="QR-код|*.png;*.jpg;*.jpeg;*.bmp"};
  if(picker.ShowDialog()!=true)return;
  Run(async ()=>{
   string text=await Task.Run(()=>{using(var bitmap=new System.Drawing.Bitmap(picker.FileName)){
    var result=new ZXing.BarcodeReader().Decode(bitmap);return result==null?null:result.Text;
   }});
   if(text==null){message="QR-код не распознан";return;}
   if(MessageBox.Show("Добавить данные из QR-кода? Используйте только доверенные источники.","ShieldVPN",MessageBoxButton.YesNo)==MessageBoxResult.Yes)await Import(text.Trim());
  });
 }
 void Settings(){
  Label(body,"Настройки",26,ink);
  if(core!=null||locked){Label(body,"Отключитесь для изменения настроек сети.",14,dim);return;}
  var row=Row(body);Btn(row,"Прокси",()=>s.Tun=false,!s.Tun);Btn(row,"TUN",()=>s.Tun=true,s.Tun);
  Label(body,s.Tun?"Нужны права администратора. Строгие маршруты IPv4 и IPv6.":"Только приложения с поддержкой прокси Windows.",13,dim);
  if(!s.Tun){
   Toggle("Блокировка при сбое",s.Lock,()=>s.Lock=!s.Lock);
   Label(body,"При сбое ядра оставляет системный прокси до ручного отключения. Не блокирует прямые соединения.",12,dim);
  }else Toggle("DNS через VPN · HTTPS",s.Dns,()=>s.Dns=!s.Dns);
  Toggle("Домены .ru, .su, .рф напрямую",s.Ru,()=>s.Ru=!s.Ru);
  Toggle("Отклонять QUIC · UDP 443",s.NoQuic,()=>s.NoQuic=!s.NoQuic);
  Label(body,"Напрямую по доменам, через запятую",13,dim);
  var domains=Field(body,s.Domains);
  Label(body,"Приложения напрямую, например game.exe",13,dim);
  var apps=Field(body,s.Apps);
  domains.TextChanged+=(o,e)=>s.Domains=domains.Text.Trim();apps.TextChanged+=(o,e)=>s.Apps=apps.Text.Trim();
  Btn(body,"Сохранить правила",()=>message="Правила сохранены",true);
  Label(body,"Правила по доменам работают, когда ядру известно имя сайта. Исключения обходят VPN.",13,dim);
  Toggle("Сворачивать в трей",s.Tray,()=>s.Tray=!s.Tray);
  Toggle("Запуск при входе в Windows",s.Boot,()=>{
   using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
    if(s.Boot)k.DeleteValue("ShieldVPN",false);else k.SetValue("ShieldVPN","\""+Process.GetCurrentProcess().MainModule.FileName+"\"");
    s.Boot=!s.Boot;
   }
  });
 }
 string TimeText(){return (DateTime.Now-since).ToString(@"hh\:mm\:ss");}
 static string SizeText(long v){
  double n=v;int i=0;while(n>=1024&&i<3){n/=1024;i++;}
  return n.ToString("0.#")+" "+new[]{"Б","КБ","МБ","ГБ"}[i];
 }
 async void Stats(){
  if(core==null||polling)return;polling=true;
  var active=core;
  try{
   if(clock!=null){clock.Text=TimeText();if((DateTime.Now-since).TotalSeconds<1.5)return;}
   using(var h=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(2)}){
    h.DefaultRequestHeaders.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",apiKey);
    var result=new JavaScriptSerializer().Deserialize<D>(await h.GetStringAsync("http://127.0.0.1:17892/connections"));
    if(active==core){
     long down=Convert.ToInt64(result["downloadTotal"]),up=Convert.ToInt64(result["uploadTotal"]);
     var now=DateTime.Now;double dt=Math.Max((now-previousTime).TotalSeconds,.01);
     long speed=(long)(Math.Max(0,down+up-previousTotal)/dt);
     previousTime=now;previousTotal=down+up;
     traffic="↓  "+SizeText(down)+"     ↑  "+SizeText(up)+"     ·     "+SizeText(speed)+"/с";
    }
   }
  }catch{traffic="Статистика недоступна";}finally{polling=false;if(rate!=null)rate.Text=traffic;}
 }
 System.Windows.Forms.NotifyIcon tray;
 void Connect(){
  var current=s.Servers.ElementAtOrDefault(s.Selected);
  if(core!=null||locked)Stop();else if(current==null)page="Импорт";else Run(()=>Start(current));
 }
 void Timers(){
  tray=new System.Windows.Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName),Text="ShieldVPN"};
  tray.Click+=(o,e)=>{Show();WindowState=WindowState.Normal;Activate();tray.Visible=false;};
  StateChanged+=(o,e)=>{if(s.Tray&&WindowState==WindowState.Minimized){tray.Visible=true;Hide();}};
  Closed+=(o,e)=>tray.Dispose();
  PreviewKeyDown+=(o,e)=>{
   if(busy||System.Windows.Input.Keyboard.Modifiers!=System.Windows.Input.ModifierKeys.Control)return;
   if(e.Key==System.Windows.Input.Key.Enter&&page=="Главная"){e.Handled=true;Connect();if(!busy){Save();Draw();}}
   if(e.Key==System.Windows.Input.Key.R&&!locked&&core==null&&(page=="Главная"||page=="Серверы"||page=="Подписки")){e.Handled=true;Run(()=>Refresh(Sources()));}
  };
  var ticker=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
  ticker.Tick+=(o,e)=>{
   if(core!=null){Stats();return;}
   if(!busy&&!locked&&s.Auto&&page=="Главная"&&Sources().Length>0&&DateTime.UtcNow.Ticks-s.Last>TimeSpan.FromHours(6).Ticks)Run(()=>Refresh(Sources()));
  };ticker.Start();
  var anim=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(33)};
  anim.Tick+=(o,e)=>{if(IsVisible&&WindowState!=WindowState.Minimized&&s.Motion&&s.Effect!=2&&SystemParameters.ClientAreaAnimation&&particles!=null){particles.Phase+=.033;particles.InvalidateVisual();}};anim.Start();
 }
 void Render(string name){
  Draw();var view=(Grid)Content;view.Measure(new Size(Width,Height));view.Arrange(new Rect(0,0,Width,Height));view.UpdateLayout();
  var image=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
  image.Render((Visual)Content);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
  using(var f=File.Create(Path.Combine(root,"..",name+".png")))enc.Save(f);
 }
}

