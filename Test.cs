using System;
using System.Diagnostics;
using System.Text;
class Test {
 static int Main(){
  var id="11111111-2222-4333-8444-555555555555";
  var links=new[]{"vless://"+id+"@example.org:443?security=tls&type=ws#Test","trojan://abc@example.org:443","ss://YWVzLTI1Ni1nY206dGVzdA@example.org:3333","tuic://"+id+":test@example.org:443","hy2://abc@example.org:443","vmess://"+Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"add\":\"example.org\",\"port\":\"443\",\"id\":\""+id+"\",\"net\":\"tcp\"}"))};
  var list=Profile.Read(Convert.ToBase64String(Encoding.UTF8.GetBytes(String.Join("\n",links))),"");
  if(list.Count!=links.Length)return 1;
  foreach(var p in list)foreach(bool tun in new[]{true,false}){
   var proc=Process.Start(new ProcessStartInfo(@"out\ShieldVPN\sing-box.exe","check -c stdin"){UseShellExecute=false,RedirectStandardInput=true});
   proc.StandardInput.Write(p.Config(tun,true,"testing",true,true,"example.com","game.exe"));proc.StandardInput.Close();proc.WaitForExit();if(proc.ExitCode!=0)return 2;
  }
  Console.WriteLine("12 configuration checks passed");return 0;
 }
}
