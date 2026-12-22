// Optional smoke test. Never changes the system proxy or routes.
const {spawn}=require('node:child_process');
const http=require('node:http');
const {randomUUID}=require('node:crypto');
const {once}=require('node:events');
const {setTimeout: delay}=require('node:timers/promises');
const binary=process.argv[2]||'resources/bin/xray.exe';
const local='127.0.0.1';
const children=[];
const origin=http.createServer((req,res)=>res.end('shield-ok'));
function start(inbound,outbound) {
 const p=spawn(binary,['run','-c','stdin:'],{windowsHide:true,stdio:['pipe','inherit','inherit']});
 children.push(p);
 p.stdin.end(JSON.stringify({log:{loglevel:'warning'},inbounds:[{listen:local,...inbound}],outbounds:[outbound]}));
}
async function run(){
 const id=randomUUID();
 origin.listen(0,local);
 await once(origin,'listening');
 // The test server is sing-box. The application only ships the Xray client.
 const server=spawn(process.argv[3]||'sing-box',['run','-c','stdin'],{windowsHide:true,stdio:['pipe','ignore','inherit']});
 children.push(server);
 server.stdin.end(JSON.stringify({log:{level:'warn'},inbounds:[{type:'vless',listen:local,listen_port:27893,users:[{uuid:id}]}],outbounds:[{type:'direct'}]}));
 start({port:27891,protocol:'http',settings:{}},{protocol:'vless',settings:{vnext:[{address:local,port:27893,users:[{id,encryption:'none'}]}]}});
 await delay(1600);
 if(children.some(p=>p.exitCode!==null))throw Error('Local Xray startup failed');
 const target=local+':'+origin.address().port;
 const request=http.get({host:local,port:27891,path:'http://'+target+'/demo',headers:{host:target},agent:false,timeout:6000});
 request.on('timeout',()=>request.destroy(Error('timeout')));
 const [response]=await once(request,'response');
 let text='';
 for await(const part of response)text+=part;
 if(text!=='shield-ok')throw Error('Wrong response');
 console.log('OK: HTTP proxy -> VLESS -> local HTTP origin');
}
run().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>{
 for(const p of children)if(p.exitCode===null)p.kill();
 origin.close();
});

