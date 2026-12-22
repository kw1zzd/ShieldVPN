using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using Path=System.IO.Path;

partial class Client {
 Orbit sky,particles;
 static ControlTemplate buttonTemplate;
 bool small,gate,preview;
 Color hue;
 string[] tabs={"Главная","Серверы","Подписки","Оформление","Настройки"};
 string[] icons={"\uE80F","\uE774","\uE8C8","\uE790","\uE713"};
 TextBlock rate,clock;
 static Color C(string value){return (Color)ColorConverter.ConvertFromString(value);}
 Brush Frost(bool bold=false){
  return new LinearGradientBrush(C(s.Light?"#DBFFFFFF":bold?"#FFFEFEFF":"#21FFFFFF"),C(s.Light?"#A9F6F7FF":bold?"#FFCED0D6":"#09FFFFFF"),68);
 }
 Border PanelBox(Panel parent,UIElement child,double radius=20,double padding=12){
  var frame=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding),Background=Frost(),BorderBrush=new LinearGradientBrush(C("#60FFFFFF"),C("#15FFFFFF"),60),Child=child,Margin=new Thickness(4,5,4,5)};
  parent.Children.Add(frame);return frame;
 }
 TextBlock Label(Panel p,string text,double size,Brush color,bool center=false){
  var l=new TextBlock{Text=text,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(5,4,5,5),FontWeight=size>=19?FontWeights.SemiBold:FontWeights.Normal,TextAlignment=center?TextAlignment.Center:TextAlignment.Left};
  p.Children.Add(l);return l;
 }
 void Space(Panel p,int h){p.Children.Add(new Border{Height=h});}
 void Fade(UIElement e,double a,double b,int ms){
  if(preview||!s.Motion||!SystemParameters.ClientAreaAnimation)return;
  e.BeginAnimation(OpacityProperty,new DoubleAnimation(a,b,TimeSpan.FromMilliseconds(ms)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
 }
 Button Btn(Panel p,string text,Action act,bool hot=false,string glyph=null,bool redraw=true){
  var content=new StackPanel{Orientation=Orientation.Horizontal};
  if(glyph!=null)content.Children.Add(new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=16,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,text==""?0:10,0)});
  if(text!="")content.Children.Add(new TextBlock{Text=text,MaxWidth=small?266:390,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});
  var b=new Button{Content=content,Background=hot?new LinearGradientBrush(Colors.White,hue,42):glass,Foreground=hot?B("#101119"):ink,FontSize=14,FontWeight=FontWeights.SemiBold,Margin=new Thickness(4),Padding=new Thickness(13,12,13,12),Cursor=System.Windows.Input.Cursors.Hand,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform()};
  b.Template=buttonTemplate??(buttonTemplate=(ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='14' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='#99FFFFFF'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Opacity' Value='.67'/></Trigger></ControlTemplate.Triggers></ControlTemplate>"));
  b.BorderBrush=B(s.Light?"#25000000":"#20FFFFFF");
  Action<double> scale=z=>{if(!s.Motion||!SystemParameters.ClientAreaAnimation)return;var tr=(ScaleTransform)b.RenderTransform;
   foreach(var dep in new[]{ScaleTransform.ScaleXProperty,ScaleTransform.ScaleYProperty})tr.BeginAnimation(dep,new DoubleAnimation(z,TimeSpan.FromMilliseconds(165)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  };
  b.MouseEnter+=(o,e)=>scale(1.025);b.MouseLeave+=(o,e)=>scale(1);
  b.Click+=(o,e)=>{try{message="";act();if(!redraw||closed||busy||WindowState==WindowState.Minimized)return;Save();Draw();}catch(Exception){message="Не удалось выполнить действие. Проверьте доступ к файлам.";Draw();}};
  p.Children.Add(b);return b;
 }
 Button Mini(Panel p,string glyph,string hint,Action act){
  var b=Btn(p,"",act,false,glyph);b.Padding=new Thickness(8);b.ToolTip=hint;b.Width=b.Height=34;b.Margin=new Thickness(2);return b;
 }
 StackPanel Row(Panel p,bool center=false){
  var r=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=center?HorizontalAlignment.Center:HorizontalAlignment.Left};p.Children.Add(r);return r;
 }
 void InputStyle(Panel p,Control field){
  field.Background=Brushes.Transparent;field.BorderThickness=new Thickness(0);field.Foreground=ink;field.FontSize=15;field.Padding=new Thickness(6,5,6,5);
  var frame=PanelBox(p,field,14,7);frame.Background=B(s.Light?"#81FFFFFF":"#7006070B");
  field.GotKeyboardFocus+=(o,e)=>frame.BorderBrush=accent;
  field.LostKeyboardFocus+=(o,e)=>frame.BorderBrush=B("#35FFFFFF");
 }
 TextBox Field(Panel p,string value=""){
  var f=new TextBox{Text=value,CaretBrush=ink};InputStyle(p,f);return f;
 }
 void Draw(){
  if(closed)return;
  gate=s.Servers.Count==0&&(page=="Импорт"||page=="Аккаунт"||page=="Почта");
  small=s.Compact||SystemParameters.WorkArea.Width<880;
  Width=small?408:906;Height=Math.Min(704,SystemParameters.WorkArea.Height-8);
  if(IsLoaded){Left=Math.Max(SystemParameters.WorkArea.Left,Math.Min(Left,SystemParameters.WorkArea.Right-Width));Top=Math.Max(SystemParameters.WorkArea.Top,Math.Min(Top,SystemParameters.WorkArea.Bottom-Height));}
  ink=B(s.Light?"#12131C":"#F5F5F7");dim=B(s.Light?"#4E5262":"#B4B5BF");
  hue=C(new[]{"#BFC0FF","#A6F3E2","#FFD1B7","#AFD7FF","#E4E4E6"}[s.Color]);
  accent=s.Light?B("#475798"):new SolidColorBrush(hue);glass=B(s.Light?"#80FFFFFF":"#10FFFFFF");
  var stage=new Grid{Background=B(s.Light?"#E8EAF6":"#060607")};
  stage.Clip=new RectangleGeometry(new Rect(0,0,Width,Height),22,22);
  Content=stage;sky=new Orbit{Mode=s.Effect,Hue=hue,Gate=gate&&!small,Small=small,Light=s.Light,IsHitTestVisible=false};
  stage.Children.Add(sky);
  particles=new Orbit{Mode=s.Effect,Hue=hue,Gate=gate&&!small,Small=small,Light=s.Light,IsHitTestVisible=false,ParticlesOnly=true};
  stage.Children.Add(particles);
  var dock=new DockPanel{Margin=new Thickness(16,12,16,16)};stage.Children.Add(dock);
  var header=new DockPanel{Height=44,Margin=new Thickness(3,0,0,12),Background=Brushes.Transparent};
  header.MouseLeftButtonDown+=(o,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)DragMove();};
  DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
  var actions=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(actions,Dock.Right);header.Children.Add(actions);
  if(!busy){
   Mini(actions,s.Compact?"\uE740":"\uE73F","Размер окна",()=>s.Compact=!s.Compact);
   Mini(actions,"\uE790","Оформление",()=>page="Оформление");
  }
  Mini(actions,"\uE921","Свернуть",()=>WindowState=WindowState.Minimized);
  Mini(actions,"\uE8BB","Закрыть",Close);
  var brand=Row(header);brand.VerticalAlignment=VerticalAlignment.Center;
  brand.Children.Add(new Image{Source=Icon,Width=32,Height=32,Margin=new Thickness(0,0,5,0)});
  Label(brand,"ShieldVPN",19,ink);
  if(!gate){
   var nav=new StackPanel{Orientation=small?Orientation.Horizontal:Orientation.Vertical,HorizontalAlignment=HorizontalAlignment.Center};
   var rail=PanelBox(dock,nav,23,small?5:12);
   DockPanel.SetDock(rail,small?Dock.Bottom:Dock.Left);if(!small)rail.Width=198;
   nav.IsEnabled=!busy;
   if(!small){Label(nav,"МЕНЮ",11,dim);Space(nav,9);}
   for(int i=0;i<tabs.Length;i++){
    var title=tabs[i];
    var b=Btn(nav,small?"":title,()=>{page=title=="Главная"&&s.Servers.Count==0?"Импорт":title;},page==title,icons[i]);
    if(small)b.Width=55;else b.HorizontalContentAlignment=HorizontalAlignment.Left;
    b.ToolTip=title;
   }
   if(!small){Space(nav,36);Btn(nav,"Добавить",()=>page=core!=null||locked?"Главная":"Импорт",false,"\uE710");Space(nav,20);Label(nav,"ShieldVPN   /   0.2.0",12,dim);}
  }
  body=new StackPanel{MaxWidth=gate?412:small?370:570,VerticalAlignment=VerticalAlignment.Center};
  var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center};
  var barStyle=(Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'><Setter Property='Width' Value='7'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#888F91A0' Margin='6,0' CornerRadius='3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>");
  scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=barStyle;
  if(gate){
   var frame=PanelBox(dock,scroll,27,small?15:28);frame.HorizontalAlignment=HorizontalAlignment.Right;frame.Width=small?366:419;
   frame.VerticalAlignment=VerticalAlignment.Center;frame.MaxHeight=Height-114;frame.Margin=new Thickness(0,0,small?5:30,12);
   frame.Background=new LinearGradientBrush(C(s.Light?"#E5FFFFFF":"#E51F1F26"),C(s.Light?"#C9EEF1FF":"#E70D0D12"),60);
  }else if(page=="Главная")dock.Children.Add(scroll);
  else{
   var card=PanelBox(dock,scroll,23,small?8:21);
   card.Background=new LinearGradientBrush(C(s.Light?"#E2FFFFFF":"#DF1C1D25"),C(s.Light?"#D3F2F4FF":"#DF0B0B11"),68);
  }
  stage.Children.Add(new Border{CornerRadius=new CornerRadius(22),BorderBrush=B("#42FFFFFF"),BorderThickness=new Thickness(1),IsHitTestVisible=false});
  rate=clock=null;
  if(message!="")Label(body,message,14,ink,true);
  if(busy){Label(body,"Подождите…",18,dim,true);if(waitTg)Btn(body,"Отменить вход",()=>waitTg=false);return;}
  if(page=="Главная")Home();
  else if(page=="Оформление")Themes();
  else if(page=="Серверы"||page=="Подписки")Servers();
  else if(page=="Настройки")Settings();
  else Access();
  Fade(body,0,1,240);
  if(s.Motion&&!preview&&SystemParameters.ClientAreaAnimation){
   var offset=new TranslateTransform();body.RenderTransform=offset;
   offset.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(9,0,TimeSpan.FromMilliseconds(270)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  }
 }
 void Access(){
  if(page=="Импорт"){
   Label(body,"Начало работы",28,ink);
   Label(body,"Введите ссылку на подписку или ключ",15,dim);
   Space(body,8);var input=Field(body);input.MaxLength=200000;
   Action submit=()=>Run(()=>Import(input.Text.Trim()));
   input.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter)submit();};
   Btn(body,"Продолжить",submit,true,"\uE72A");
   var line=Row(body,true);
   Btn(line,"QR-код",Qr,false,"\uE8A7");
   Btn(line,"Файл",()=>{var d=new Microsoft.Win32.OpenFileDialog();if(d.ShowDialog()==true)Run(()=>Import(File.ReadAllText(d.FileName).Trim()));},false,"\uE8E5");
   Mini(line,"\uE77F","Из буфера обмена",()=>Run(()=>Import(Clipboard.GetText().Trim())));
   Space(body,9);Label(body,"или",13,dim,true);
   Btn(body,"Авторизоваться",()=>page="Аккаунт",false,"\uE77B");
   Label(body,"Автоматический импорт из ShieldBoost",12,dim,true);
  }else{
   Label(body,page=="Почта"?"Вход по почте":"Аккаунт ShieldBoost",24,ink);
   Label(body,"shieldboost.kwizzd.ru",14,dim);Space(body,18);
   if(page=="Почта"){
    Label(body,"Электронная почта",13,dim);var email=Field(body);
    Label(body,"Пароль",13,dim);var pass=new PasswordBox{CaretBrush=ink};InputStyle(body,pass);
    Btn(body,"Войти",()=>Run(()=>Login(email.Text.Trim(),pass.Password)),true);
   }else{
    Btn(body,"Через Telegram",()=>Run(()=>Login(null,null)),true,"\uE724");
    Btn(body,"Почта и пароль",()=>page="Почта",false,"\uE715");
   }
   Btn(body,"Назад",()=>page=page=="Почта"?"Аккаунт":"Импорт",false,"\uE72B");
  }
 }
 void Home(){
  var current=s.Servers.ElementAtOrDefault(s.Selected);bool on=core!=null;
  Label(body,s.Tun?"TUN   /   ВЕСЬ ПК":"СИСТЕМНЫЙ ПРОКСИ",12,dim,true);
  Label(body,on?"Ядро запущено":locked?"Прокси заблокирован":"Отключено",small?26:32,ink,true);
  clock=Label(body,on?TimeText():locked?"Нажмите для восстановления":"Нажмите для подключения",14,dim,true);
  var zone=new Grid{Height=small?186:240};body.Children.Add(zone);
  double n=small?118:146;
  for(int i=1;i<=3;i++){
   double size=n+i*21;
   var ring=new System.Windows.Shapes.Ellipse{Width=size,Height=size,Stroke=accent,StrokeThickness=1,Opacity=.38/i};
   zone.Children.Add(ring);
   if(s.Motion&&!preview&&SystemParameters.ClientAreaAnimation){
    ring.BeginAnimation(OpacityProperty,new DoubleAnimation(.12/i,.58/i,TimeSpan.FromSeconds(on?1.1:2.4)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,BeginTime=TimeSpan.FromMilliseconds(i*180)});
   }
  }
  var power=Btn(zone,"",Connect);
  power.Width=power.Height=n;power.Background=Brushes.Transparent;power.BorderThickness=new Thickness(0);
  power.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><ContentPresenter/></ControlTemplate>");
  var orb=new Grid();power.Content=orb;
  var tone=on?C("#7AFFDA"):hue;
  var lens=new RadialGradientBrush{Center=new Point(.49,.42),GradientOrigin=new Point(.32,.08),RadiusX=.65,RadiusY=.68};
  lens.GradientStops.Add(new GradientStop(C("#99FFFFFF"),0));
  lens.GradientStops.Add(new GradientStop(C("#CB262735"),.32));
  lens.GradientStops.Add(new GradientStop(C("#F811121B"),.62));
  lens.GradientStops.Add(new GradientStop(Color.FromArgb(188,tone.R,tone.G,tone.B),.91));
  lens.GradientStops.Add(new GradientStop(Colors.White,1));
  var ball=new System.Windows.Shapes.Ellipse{Fill=lens,Stroke=new LinearGradientBrush(Colors.White,tone,68),StrokeThickness=1.6};
  ball.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=tone,ShadowDepth=0,BlurRadius=44,Opacity=.46};
  orb.Children.Add(ball);
  orb.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=new LinearGradientBrush(C("#CCFFFFFF"),C("#16FFFFFF"),70),Margin=new Thickness(5),StrokeThickness=1});
  var symbol=new TextBlock{Text="\uE7E8",Foreground=on?new SolidColorBrush(tone):Brushes.White,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=50,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  symbol.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=tone,ShadowDepth=0,BlurRadius=20,Opacity=.9};
  orb.Children.Add(symbol);
  power.ToolTip=on?"Отключить":locked?"Восстановить настройки":"Подключить";
  var panel=new StackPanel();var box=PanelBox(body,panel,22,12);box.MaxWidth=430;
  box.Background=B(s.Light?"#DBFFFFFF":"#C114151B");
  if(current!=null){
   Btn(panel,current.Name,()=>page="Серверы",false,"\uE774");
   Label(panel,current.Node["type"].ToString().ToUpperInvariant()+"    ·    "+PingLabel(current),13,dim,true);
  }
  rate=Label(panel,traffic,14,ink,true);
  if(locked)Btn(panel,"Восстановить прокси",Stop,true);
 }
 void Themes(){
  Label(body,"Оформление",26,ink);Space(body,12);
  Label(body,"Тема",14,dim);
  var row=Row(body);
  Btn(row,"Космос",()=>s.Light=false,!s.Light);Btn(row,"Рассвет",()=>s.Light=true,s.Light);
  Label(body,"Акцент",14,dim);row=Row(body);
  foreach(int i in Enumerable.Range(0,5)){
   var b=Btn(row,i==s.Color?"✓":" ",()=>s.Color=i);b.Width=50;
   b.Background=new LinearGradientBrush(Colors.White,C(new[]{"#BFC0FF","#A6F3E2","#FFD1B7","#AFD7FF","#BBBBBB"}[i]),55);b.Foreground=Brushes.Black;
   b.ToolTip=new[]{"Лаванда","Мята","Персик","Лёд","Монохром"}[i];
  }
  Label(body,"Эффекты",14,dim);row=Row(body);
  foreach(int i in Enumerable.Range(0,3))Btn(row,new[]{"Звёзды","Снег","Выкл."}[i],()=>s.Effect=i,s.Effect==i);
  Toggle("Анимации",s.Motion,()=>s.Motion=!s.Motion);
  Btn(body,s.Compact?"Полный интерфейс":"Компактный интерфейс",()=>s.Compact=!s.Compact);
  if(s.Servers.Count==0)Btn(body,"К началу",()=>page="Импорт",true);
 }
 void Toggle(string name,bool value,Action f){
  var b=Btn(body,name,f,false,value?"\uE73E":"\uE739");
  b.HorizontalContentAlignment=HorizontalAlignment.Left;
  b.ToolTip=value?"Включено":"Выключено";
  if(value)b.BorderBrush=accent;
 }
}

