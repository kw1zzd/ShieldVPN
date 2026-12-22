// Isolated QA entry point only, never included in the application package.
const {app}=require('electron');
const fs=require('node:fs'),path=require('node:path');
const out=path.resolve(__dirname,'../../../../');
const data=path.join(out,'preview-'+Date.now());
fs.mkdirSync(data,{recursive:true});
app.setPath('userData',data);
const wait=ms=>new Promise(r=>setTimeout(r,ms));
setTimeout(()=>app.exit(2),26000);
app.once('browser-window-created',(_,win)=>{
 win.show=()=>{};
 win.setSize(1110,760);
 win.webContents.setBackgroundThrottling(false);
 win.webContents.once('did-finish-load',async()=>{
  try{
   const wc=win.webContents;
   async function shot(name){
    await wait(1900);
    const image=await wc.capturePage(undefined,{stayHidden:true});
    fs.writeFileSync(path.join(out,name+'.png'),image.toPNG());
   }
   await wait(900);
   await shot('first-run');
   await wc.executeJavaScript("document.querySelectorAll('nav button')[1].click()");
   await shot('routing');
   await wc.executeJavaScript("document.querySelectorAll('nav button')[0].click()");
   await wait(850);
   const demo = ['Amsterdam 01','Helsinki 02','Stockholm 03','Paris 04'].map((name,i)=>'vless://'+(i+1)+'1111111-2222-4333-8444-555555555555@127.0.0.1:'+(28491+i)+'?security=none#'+encodeURIComponent(name)).join('\n');
   const result=await wc.executeJavaScript('window.electronAPI.saveManualLinks('+JSON.stringify(demo)+')');
   fs.writeFileSync(path.join(out,'preview-result.txt'),JSON.stringify(result));
   if(!result.ok || result.configCount!==4)throw new Error('Unexpected import count');
   await wc.executeJavaScript("window.electronAPI.getAppSnapshot().then(s=>window.electronAPI.setSelectedServerId(s.servers[0].uuid))");
   for(let i=0;i<20;i++){
    if(await wc.executeJavaScript("!!document.querySelector('.shield-dial')")) break;
    await wait(350);
   }
   await wait(800);
   await shot('home');
   if(!await wc.executeJavaScript("!!document.querySelector('.shield-dial')"))throw new Error('No dial after import');

   app.exit(0);
  }catch(e){fs.writeFileSync(path.join(out,'preview-error.txt'),String(e));app.exit(1)}
 });
});
require('../test.asar/dist-electron/main.js');

