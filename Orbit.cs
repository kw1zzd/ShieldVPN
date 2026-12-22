using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

public sealed class Orbit:FrameworkElement {
 public int Mode;
 public bool Gate,Small,Light,ParticlesOnly;
 public Color Hue;
 public double Phase;
 static Color Alpha(Color c,byte a){c.A=a;return c;}
 static Brush Tint(Color c,byte a){return new SolidColorBrush(Alpha(c,a));}
 static Brush Halo(Color c,byte a){return new RadialGradientBrush(Alpha(c,a),Alpha(c,0));}
 public static void Shield(DrawingContext d,Color c){
  var outer=Geometry.Parse("M50,4 L89,18 89,47 C89,69 74,85 50,96 C26,85 11,69 11,47 L11,18 Z");
  var inner=Geometry.Parse("M50,14 L80,25 80,47 C80,65 66,78 50,86 C34,78 20,65 20,47 L20,25 Z");
  var shape=new CombinedGeometry(GeometryCombineMode.Exclude,outer,inner);
  d.DrawGeometry(new LinearGradientBrush(Colors.White,c,67),null,shape);
  d.DrawGeometry(new LinearGradientBrush(c,Colors.White,40),null,Geometry.Parse("M50 24 Q52 46 71 48 Q52 50 50 73 Q48 50 29 48 Q48 46 50 24Z"));
 }
 protected override void OnRender(DrawingContext d){
  double w=ActualWidth,h=ActualHeight;
  if(w<1||h<1)return;
  var c=Light?Color.FromRgb(91,101,156):Hue;
  double x=Gate?w*.258:Small?w*.50:w*.619,y=Gate?h*.419:h*.414;
  var center=new Point(x,y);
  if(!ParticlesOnly){
  d.DrawEllipse(Halo(c,Light?(byte)65:(byte)48),null,center,420,360);
  d.DrawEllipse(Halo(c,25),null,new Point(w,0),410,385);
  }else{
  var random=new Random(31);
  if(Mode!=2)for(int i=0;i<(Small?126:290);i++){
   double a=random.NextDouble(),b=random.NextDouble(),f=random.NextDouble();
   double radius=.27+f*f*(Mode==1?1.8:.86);
   var p=new Point(a*w+(Mode==1?8*Math.Sin(Phase+i):0),Mode==1?((b+Phase*(.022+.05*f))%1)*h:b*h);
   if(p.Y>h*(Gate?.8:.7)&&Mode!=1)continue;
   var brush=Tint(c,(byte)((70+140*f)*(.75+.25*Math.Sin(Phase*1.7+i))));
   d.DrawEllipse(brush,null,p,radius,radius);
   if(i%27==1&&Mode==0){
    d.DrawEllipse(Halo(c,68),null,p,9,9);
    d.DrawEllipse(brush,null,p,.55,4);d.DrawEllipse(brush,null,p,3,.5);
   }
  }
  return;
  }
  if(Gate){
   for(int i=0;i<3;i++){
    double r=120+47*i;
    d.DrawEllipse(null,new Pen(Tint(c,(byte)(57-11*i)),1),center,r,r);
    double t=i*2.7+.3+Phase*.09*(i==1?-1:1);
    var p=new Point(x+Math.Cos(t)*r,y+Math.Sin(t)*r);
    d.DrawEllipse(Halo(c,120),null,p,13,13);d.DrawEllipse(Tint(c,240),null,p,3,3);
   }
   d.DrawEllipse(Halo(c,75),null,center,147,147);
   d.PushTransform(new TranslateTransform(x-70,y-70));d.PushTransform(new ScaleTransform(1.4,1.4));
   Shield(d,Hue);d.Pop();d.Pop();
  }
  double baseY=h*(Gate?.79:.69),rx=w*1.13,ry=h*.51;
  var planet=new Point(x,baseY+ry);
  for(int i=0;i<24;i++){
   double k=i/24.0;
   d.DrawEllipse(null,new Pen(Tint(c,(byte)(3+4*k)),3+155*Math.Pow(1-k,3)),planet,rx,ry);
  }
  var surface=new LinearGradientBrush();
  surface.StartPoint=new Point(.5,0);surface.EndPoint=new Point(.5,1);
  Color night=Light?Color.FromRgb(225,229,242):Color.FromRgb(7,8,12);
  surface.GradientStops.Add(new GradientStop(Alpha(c,212),0));
  surface.GradientStops.Add(new GradientStop(Alpha(night,220),.012));
  surface.GradientStops.Add(new GradientStop(night,.18));
  d.DrawEllipse(surface,new Pen(Tint(c,178),1.2),planet,rx,ry);
  d.DrawEllipse(Halo(c,126),null,new Point(x,baseY),w*.26,17);
 }
}
#if ICON
class MakeIcon {
 [STAThread] static void Main(){
  using(var f=new BinaryWriter(File.Create("ShieldVPN.ico"))){
   int[] sizes={16,24,32,48,64,128,256};
   f.Write((short)0);f.Write((short)1);f.Write((short)sizes.Length);
   int pos=6+16*sizes.Length;
   using(var data=new MemoryStream()){
    foreach(int n in sizes){
     var v=new DrawingVisual();
     using(var d=v.RenderOpen()){
      d.PushTransform(new ScaleTransform(n/120.0,n/120.0));
      d.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(60,64,85),Color.FromRgb(6,7,10),65),null,new Rect(0,0,120,120),29,29);
      d.PushTransform(new TranslateTransform(10,10));Orbit.Shield(d,Color.FromRgb(178,203,255));d.Pop();d.Pop();
     }
     var bmp=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);bmp.Render(v);
     var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
     var stream=new MemoryStream();enc.Save(stream);var bytes=stream.ToArray();
     f.Write((byte)n);f.Write((byte)n);f.Write((short)0);f.Write((short)1);f.Write((short)32);f.Write(bytes.Length);f.Write(pos);
     pos+=bytes.Length;data.Write(bytes,0,bytes.Length);
    }
    f.Write(data.ToArray());
   }
  }
 }
}
#endif
