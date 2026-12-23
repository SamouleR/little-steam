// Joue la version navigateur dans un Edge sans fenêtre : node essai-web.js <adresse> [préfixe des photos] [recettes, ex. 4]
const {spawn}=require("child_process"),fs=require("fs"),os=require("os"),path=require("path");
const url=process.argv[2],pre=process.argv[3]||"web",dir="B:/PetiteVapeur/Travail/tmp/edge-"+Date.now(),cap="B:/PetiteVapeur/Logs/captures/";
const edge=["C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe","C:/Program Files/Google/Chrome/Application/chrome.exe"].find(fs.existsSync);
const port=9300+Math.floor(Math.random()*400),p=spawn(edge,["--headless=new","--use-angle=d3d11","--enable-gpu","--mute-audio","--no-first-run","--autoplay-policy=no-user-gesture-required","--window-size=1280,720","--user-data-dir="+dir,"--remote-debugging-port="+port,"about:blank"],{stdio:"ignore"});
const wait=ms=>new Promise(r=>setTimeout(r,ms));let ws,id=0;const todo={},logs=[];
const send=(method,params={})=>new Promise((r,j)=>{const i=++id;todo[i]=[r,j];ws.send(JSON.stringify({id:i,method,params}))});
const js=async e=>(await send("Runtime.evaluate",{expression:e,awaitPromise:true,returnByValue:true})).result.value;
const K={Enter:13,Escape:27,ArrowDown:40,ArrowUp:38,ArrowLeft:37,ArrowRight:39,KeyV:86,KeyD:68,KeyA:65,Space:32};
const key=async(c,ms=120)=>{const b={code:c,key:c.startsWith("Key")?c[3].toLowerCase():c=="Space"?" ":c,windowsVirtualKeyCode:K[c]};await send("Input.dispatchKeyEvent",{type:"keyDown",...b});await wait(ms);await send("Input.dispatchKeyEvent",{type:"keyUp",...b})};
const click=async(x,y)=>{await send("Input.dispatchMouseEvent",{type:"mouseMoved",x,y});await wait(150);await send("Input.dispatchMouseEvent",{type:"mousePressed",x,y,button:"left",buttons:1,clickCount:1});await wait(90);await send("Input.dispatchMouseEvent",{type:"mouseReleased",x,y,button:"left",clickCount:1})};
const shot=async n=>fs.writeFileSync(cap+pre+"_"+n+".png",Buffer.from((await send("Page.captureScreenshot",{format:"png"})).data,"base64"));
const fps=()=>js("new Promise(r=>{let n=0,t=performance.now(),p=t,m=0;const f=()=>{const a=performance.now();m=Math.max(m,a-p);p=a;n++;a-t>2000?r(Math.round(n/2)+' images/s, pire '+Math.round(m)+' ms'):requestAnimationFrame(f)};requestAnimationFrame(f)})");
(async()=>{let t;for(let i=0;i<50&&!t;i++){await wait(200);try{t=(await(await fetch(`http://127.0.0.1:${port}/json`)).json()).find(x=>x.type=="page")}catch{}}
ws=new WebSocket(t.webSocketDebuggerUrl);await new Promise(r=>ws.onopen=r);ws.onmessage=m=>{const d=JSON.parse(m.data);if(d.id){const[r,j]=todo[d.id];d.error?j(Error(d.error.message)):r(d.result)}else if(d.method=="Runtime.consoleAPICalled")logs.push(d.params.type+" "+d.params.args.map(a=>a.value??a.description).join(" ").trim());else if(d.method=="Runtime.exceptionThrown")logs.push("EXCEPTION "+(d.params.exceptionDetails.exception?.description||d.params.exceptionDetails.text));else if(d.method=="Network.responseReceived"&&d.params.response.status>=400)logs.push("HTTP "+d.params.response.status+" "+d.params.response.url)};
await send("Runtime.enable");await send("Page.enable");await send("Network.enable");await send("Emulation.setDeviceMetricsOverride",{width:1280,height:720,deviceScaleFactor:1,mobile:false});
const t0=Date.now();await send("Page.navigate",{url});for(let i=0;i<300&&!logs.some(l=>/Chargement : [\d.,]+ s/.test(l));i++)await wait(200);console.log("prêt en",((Date.now()-t0)/1000).toFixed(1),"s ;",logs.find(l=>/Chargement : [\d.,]+ s/.test(l)));
await wait(2500);await shot("menu");console.log("menu :",await fps());
await click(162,618);await wait(1200);await shot("options");await key("Escape");await wait(800);
const wanted=process.argv[4]||"1234";for(let n=0;n<4;n++){if(!wanted.includes(n+1))continue;await click(240,[208,310,412,515][n]);await wait(2200);await shot("carnet"+(n+1));await key("Enter");await wait(3500);await key("Enter");await wait(3000);console.log("recette",n+1,":",await fps());await shot("niveau"+(n+1));
if(n==0){await key("KeyD",900);const v=key("KeyV",1500);await wait(900);await shot("bouffee");await v;await wait(400)}
await key("Escape");await wait(900);await shot("pause"+(n+1));for(let k=0;k<3;k++){await key("ArrowDown");await wait(200)}await key("Enter");await wait(2200);await key("Escape");await wait(2200)}
await shot("fin");
// une option changée doit être retrouvée après avoir rechargé la page
await click(162,618);await wait(1200);await key("ArrowLeft");await wait(300);await key("ArrowLeft");await wait(300);await shot("reglage");await key("Escape");await wait(1500);logs.push("--");const from=logs.length;await send("Page.navigate",{url});for(let i=0;i<200&&!logs.slice(from).some(l=>/Chargement : [\d.,]+ s/.test(l));i++)await wait(200);console.log("deuxième visite :",logs.slice(from).find(l=>/Chargement : [\d.,]+ s/.test(l)));await wait(2500);await click(162,618);await wait(1200);await shot("reglage2");
const bad=logs.filter(l=>/^(EXCEPTION|HTTP|error)|Exception/.test(l));console.log("erreurs :",bad.length,bad.slice(0,8).join("\n"));console.log("mémoire :",await js("performance.memory?Math.round(performance.memory.usedJSHeapSize/1e6)+' Mo js':'?'"));
})().catch(e=>console.log("ECHEC",e)).finally(async()=>{await wait(800);p.kill();await wait(500);try{fs.rmSync(dir,{recursive:true,force:true})}catch{}process.exit()});
