using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
class Setup{
 [STAThread] static void Main(){
  string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","ShieldVPN");
  if(MessageBox.Show("Установить ShieldVPN в "+dir+" и добавить в меню Пуск?","ShieldVPN",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
  try{
   Directory.CreateDirectory(dir);
   using(var zip=new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))){
    foreach(var entry in zip.Entries)if(entry.Name!="portable.flag")entry.ExtractToFile(Path.Combine(dir,entry.Name),true);
   }
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic link=shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"ShieldVPN.lnk"));
   link.TargetPath=Path.Combine(dir,"ShieldVPN.exe");link.WorkingDirectory=dir;link.Save();
   MessageBox.Show("ShieldVPN установлен. Запустите его через меню Пуск.");
  }catch(Exception e){MessageBox.Show(e.Message,"ShieldVPN");}
 }
}
