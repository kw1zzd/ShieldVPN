#if TEST
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Web.Script.Serialization;
class MockService:HttpMessageHandler {
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel){
  var profile=new {subscription=new {subscription_url="https://example.org/test"}};
  object result;
  switch(req.Method+" "+req.RequestUri.AbsolutePath){
   case "POST /api/web/login":
    string body=req.Content.ReadAsStringAsync().Result;
    if(!body.Contains("demo@example.org")||!body.Contains("test-password"))throw new Exception("Invalid login payload");
    result=new {profile=profile};break;
   case "POST /api/web-auth/start":result=new {bot_url="https://t.me/demo",token="demo"};break;
   case "GET /api/web-auth/poll":result=new {status="confirmed"};break;
   case "GET /api/web/me":result=profile;break;
   case "GET /test":if(!req.Headers.Contains("x-hwid"))throw new Exception("Missing installation ID");return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("trojan://demo@example.org:443#Sample")});
   default:throw new Exception("Invalid endpoint");
  }
  return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(new JavaScriptSerializer().Serialize(result))});
 }
}
partial class Client {
 void Verify(){
  var writer=new ZXing.BarcodeWriter{Format=ZXing.BarcodeFormat.QR_CODE};
  using(var image=writer.Write("https://example.org/test")){
   if(new ZXing.BarcodeReader().Decode(image).Text!="https://example.org/test")throw new Exception("QR");
  }
  var frame=new DispatcherFrame();Exception error=null;
  Dispatcher.BeginInvoke(new Action(async ()=>{
   try{
    s=new State();
    await Login("demo@example.org","test-password");
    if(s.Servers.Count!=1||s.Servers[0].Name!="Sample")throw new Exception("Email");
    s.Servers.Clear();await Login(null,null);
    if(s.Servers.Count!=1||s.Servers[0].Name!="Sample")throw new Exception("Telegram");
    s.Servers[0].Favorite=true;await Refresh(Sources());
    var restored=json.Deserialize<State>(json.Serialize(s));
    if(restored.Servers.Count!=1||!restored.Servers[0].Favorite)throw new Exception("Refresh");
   }catch(Exception e){error=e;}finally{frame.Continue=false;}
  }));
  Dispatcher.PushFrame(frame);if(error!=null)throw error;
 }
}
#endif
