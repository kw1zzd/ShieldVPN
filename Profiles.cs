using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;

public class Profile {
 public string Name,Source; public bool Favorite;
 public D Node;
 public static string Decode(string s){
  s=s.Trim().Replace('-','+').Replace('_','/');
  return Encoding.UTF8.GetString(Convert.FromBase64String(s.PadRight((s.Length+3)/4*4,'=')));
 }
 static D NodeFrom(string line,out string name){
  if(line.StartsWith("vmess://")){
   var v=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(Decode(line.Substring(8)));
   name=v.ContainsKey("ps")?v["ps"]:v["add"];
   var node=new D{{"type","vmess"},{"server",v["add"]},{"server_port",int.Parse(v["port"])},{"uuid",v["id"]},{"security","auto"}};
   if(v.ContainsKey("tls")&&v["tls"]=="tls")node["tls"]=new {enabled=true,server_name=v.ContainsKey("sni")?v["sni"]:v["add"]};
   if(v["net"]=="ws")node["transport"]=new {type="ws",path=v["path"],headers=new {Host=v["host"]}};
   else if(v["net"]!="tcp")throw new FormatException();
   return node;
  }
  if(line.StartsWith("ss://")&&!line.Contains("@")){
   var parts=line.Substring(5).Split('#');
   line="ss://"+Decode(parts[0])+(parts.Length>1?"#"+parts[1]:"");
  }
  var u=new Uri(line);
  name=u.Fragment.Length>1?Uri.UnescapeDataString(u.Fragment.Substring(1)):u.Host;
  var q=HttpUtility.ParseQueryString(u.Query);
  var type=u.Scheme=="hy2"?"hysteria2":u.Scheme=="ss"?"shadowsocks":u.Scheme;
  string id=Uri.UnescapeDataString(u.UserInfo);
  if(id==""||u.Port<1||u.Host=="")throw new FormatException();
  var n=new D{{"type",type},{"server",u.DnsSafeHost},{"server_port",u.Port}};
  switch(type){
   case "vless":n["uuid"]=id;if(!String.IsNullOrEmpty(q["flow"]))n["flow"]=q["flow"];break;
   case "trojan":case "hysteria2":n["password"]=id;break;
   case "tuic":case "shadowsocks":
    if(q["plugin"]!=null)throw new FormatException();
    var a=(id.Contains(":")?id:Decode(id)).Split(new[]{':'},2);
    n[type=="tuic"?"uuid":"method"]=a[0]; n["password"]=a[1];break;
   default:throw new FormatException();
  }
  if(q["security"]=="tls"||q["security"]=="reality"||type=="trojan"||type=="tuic"||type=="hysteria2"){
   var tls=new D{{"enabled",true},{"server_name",q["sni"]??u.DnsSafeHost}};
   if(q["alpn"]!=null)tls["alpn"]=q["alpn"].Split(',');
   if(q["fp"]!=null||q["security"]=="reality")tls["utls"]=new {enabled=true,fingerprint=q["fp"]??"chrome"};
   if(q["security"]=="reality")tls["reality"]=new {enabled=true,public_key=q["pbk"],short_id=q["sid"]??""};
   n["tls"]=tls;
  }
  switch(q["type"]??"tcp"){
   case "tcp":case "raw":break;
   case "ws":n["transport"]=new {type="ws",path=q["path"]??"/",headers=new {Host=q["host"]??u.Host}};break;
   case "grpc":n["transport"]=new {type="grpc",service_name=q["serviceName"]??""};break;
   default:throw new FormatException();
  }
  return n;
 }
 public static List<Profile> Read(string data,string source){
  if(!data.Contains("://"))data=Decode(string.Concat(data.Where(c=>!Char.IsWhiteSpace(c))));
  var result=new List<Profile>();
  foreach(string line in data.Split('\n').Take(2000)){
   try{string name;var node=NodeFrom(line.Trim(),out name);node["tag"]="vpn";
    result.Add(new Profile{Name=name,Node=node,Source=source});}catch(Exception){}
  }
  if(result.Count==0)throw new FormatException();
  return result;
 }
 public string Config(bool tun,bool ru,string key="",bool noQuic=false,bool dns=false,string domains="",string apps="",bool system=true){
  var rules=new List<object>();
  if(tun){
   rules.Add(new {action="sniff"});
   if(dns)rules.Add(new {protocol="dns",action="hijack-dns"});
  }
  if(noQuic)rules.Add(new {network="udp",port=443,action="reject"});
  if(!String.IsNullOrWhiteSpace(domains))rules.Add(new {domain_suffix=domains.Split(',').Select(x=>x.Trim()).Where(x=>x!="").ToArray(),outbound="direct"});
  if(!String.IsNullOrWhiteSpace(apps))rules.Add(new {process_name=apps.Split(',').Select(x=>x.Trim()).Where(x=>x!="").ToArray(),outbound="direct"});
  rules.Add(new {ip_is_private=true,outbound="direct"});
  if(ru)rules.Add(new {domain_suffix=new[]{".ru",".su",".xn--p1ai"},outbound="direct"});
  object input=new {type="mixed",listen="127.0.0.1",listen_port=17891,set_system_proxy=system};
  if(tun)input=new {type="tun",address=new[]{"172.19.0.1/30","fd8a:77:19::1/126"},auto_route=true,strict_route=true};
  var route=new D{{"auto_detect_interface",true},{"rules",rules},{"final","vpn"}};
  var cfg=new D{{"log",new {level="warn"}},{"inbounds",new[]{input}},{"outbounds",new object[]{Node,new {type="direct",tag="direct"}}},{"route",route}};
  if(key!="")cfg["experimental"]=new {clash_api=new {external_controller="127.0.0.1:17892",secret=key}};
  if(tun&&dns){
   cfg["dns"]=new {servers=new object[]{new {type="local",tag="local"},new {type="https",tag="secure",server="1.1.1.1",detour="vpn"}},final="secure"};
   route["default_domain_resolver"]="local";
  }
  return new JavaScriptSerializer().Serialize(cfg);
 }
}
