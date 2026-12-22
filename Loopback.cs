using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;
class Loopback {
 const string id="11111111-2222-4333-8444-555555555555";
 static Process Start(string cfg){
  var p=Process.Start(new ProcessStartInfo(@"out\ShieldVPN\sing-box.exe","run -c stdin"){UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true});
  p.StandardInput.Write(cfg);p.StandardInput.Close();
  return p;
 }
 static void End(Process p){if(p!=null){if(!p.HasExited)p.Kill();p.WaitForExit();p.Dispose();}}
 static int Main(){
  var json=new JavaScriptSerializer();
  var listener=new TcpListener(IPAddress.Loopback,0);
  Process server=null,client=null;
  try{
   listener.Start();
   int port=((IPEndPoint)listener.LocalEndpoint).Port;
   var recv=Task.Run(()=>{
    using(var socket=listener.AcceptTcpClient()){
     var stream=socket.GetStream();
     var reader=new StreamReader(stream);string line=reader.ReadLine();
     if(!line.StartsWith("GET /demo "))throw new Exception("HTTP path");
     while(!String.IsNullOrEmpty(reader.ReadLine())){}
     var bytes=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 8\r\nConnection: close\r\n\r\nshieldOK");
     stream.Write(bytes,0,bytes.Length);
    }
   });
   server=Start(json.Serialize(new {inbounds=new[]{new {type="vless",listen="127.0.0.1",listen_port=27893,users=new[]{new {uuid=id}}}},outbounds=new[]{new {type="direct"}}}));
   var profile=Profile.Read("vless://"+id+"@127.0.0.1:27893","")[0];
   var cfg=json.Deserialize<D>(profile.Config(false,false,"loopback-test",false,false,"","",false));
   ((D)cfg["route"])["rules"]=new object[0];
   ((D)((System.Collections.IList)cfg["inbounds"])[0])["listen_port"]=27891;
   ((D)((D)cfg["experimental"])["clash_api"])["external_controller"]="127.0.0.1:27892";
   client=Start(json.Serialize(cfg));Thread.Sleep(1200);
   if(server.HasExited||client.HasExited)throw new Exception("Test core startup");
   using(var socket=new TcpClient("127.0.0.1",27891)){
    socket.ReceiveTimeout=6000;var stream=socket.GetStream();
    var bytes=Encoding.ASCII.GetBytes("GET http://127.0.0.1:"+port+"/demo HTTP/1.1\r\nHost: 127.0.0.1:"+port+"\r\nConnection: close\r\n\r\n");
    stream.Write(bytes,0,bytes.Length);
    string result=new StreamReader(stream).ReadToEnd();if(!result.Contains("shieldOK"))throw new Exception("Relay response");
   }
   if(!recv.Wait(5000))throw new Exception("Missing HTTP request");
   using(var web=new WebClient()){
    web.Proxy=null;web.Headers["Authorization"]="Bearer loopback-test";
    var stats=json.Deserialize<D>(web.DownloadString("http://127.0.0.1:27892/connections"));
    if(Convert.ToInt64(stats["downloadTotal"])<8)throw new Exception("Counters");
   }
   Console.WriteLine("Local HTTP -> mixed proxy -> VLESS -> origin and API counters OK");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{End(client);End(server);listener.Stop();}
 }
}

