// Pretends to be the game's Electron main process: has an inspector, and an 'electron' module whose
// webContents.debugger talks to a real Chromium page running mock.html.
const Module=require('module'),path=require('path');
const {chromium}=require('playwright');
(async()=>{
  const b=await chromium.launch(),c=await b.newContext(),p=await c.newPage();
  await p.addInitScript(()=>{Object.defineProperty(window,'naRelease',{value:true})});
  await p.goto('file://'+path.join(__dirname,'mock.html'));
  const s=await c.newCDPSession(p);
  const dbg={a:false,isAttached(){return this.a},attach(){this.a=true},detach(){this.a=false},sendCommand:(m,pr)=>s.send(m,pr)};
  const win={isDestroyed:()=>false,webContents:{getURL:()=>'file:///mock.html',debugger:dbg,openDevTools(o){console.log('DEVTOOLS '+JSON.stringify(o))}}};
  const orig=Module._load;Module._load=function(r,...a){return r==='electron'?{BrowserWindow:{getAllWindows:()=>[win]}}:orig.call(this,r,...a)};
  process.stdin.on('data',async d=>{const t=String(d).trim();if(t==='peek')console.log('PEEK '+await p.evaluate(()=>window.__peek()));if(t==='reload'){await p.reload();console.log('RELOADED')}if(t==='quit'){await b.close();process.exit(0)}});
  setInterval(()=>{},1000);console.log('READY');
})();
