// Compose et joue la musique du jeu : cinq morceaux originaux, écrits ici note par note. node musique.js → Resources/Musique/*.wav
const fs=require("fs"),R=44100,OUT="B:/PetiteVapeur/Assets/PetiteVapeur/Resources/Musique/";
const S={C:0,D:2,E:4,F:5,G:7,A:9,B:11};const midi=n=>{const m=/^([A-G])([#b]?)(\d)$/.exec(n);if(!m)throw"note "+n;return 12*(+m[3]+1)+S[m[1]]+(m[2]=="#"?1:m[2]=="b"?-1:0)};const hz=m=>440*2**((m-69)/12);
let seed=7;const rnd=()=>(seed=(seed*16807)%2147483647)/2147483647;
const Q={"":[0,4,7],m:[0,3,7],"7":[0,4,7,10],m7:[0,3,7,10],maj7:[0,4,7,11],m6:[0,3,7,9],m7b5:[0,3,6,10],"6":[0,4,7,9]};
function chord(s){const m=/^([A-G][#b]?)(.*)$/.exec(s);if(!Q[m[2]])throw"accord "+s;const r=midi(m[1]+"3")%12;return{r,q:Q[m[2]]}}
// accord serré autour d'une hauteur, pour que les voix bougent peu
const voice=(c,low)=>c.q.map(i=>{let n=(c.r+i)%12;while(n<low)n+=12;return n}).sort((a,b)=>a-b);
function piece(name,bpm,beats,chords,parts,room){
 const B=60/bpm*R,bars=chords.length,N=Math.round(bars*beats*B),L=new Float32Array(N),Rr=new Float32Array(N),W=new Float32Array(N);
 const put=(buf,at,pan,wet)=>{const a=Math.cos((pan+1)*Math.PI/4),b=Math.sin((pan+1)*Math.PI/4),o=Math.round(at);for(let i=0;i<buf.length;i++){const k=((o+i)%N+N)%N,v=buf[i];L[k]+=v*a;Rr[k]+=v*b;W[k]+=v*wet}};
 const I={
  pluck(f,d,v,t=.5,dec=.9965){const n=Math.floor(R*Math.min(3,d+1.2)),P=R/f,p=Math.floor(P-.5),fr=P-.5-p,l=new Float32Array(p+2),o=new Float32Array(n);let y=0;for(let i=0;i<l.length;i++){y+=t*((rnd()*2-1)-y);l[i]=y}let a=0,m=0;for(let i=0;i<l.length;i++)m+=l[i]/l.length;for(let i=0;i<l.length;i++)l[i]-=m;let w=0,last=0;const len=p+1;for(let i=0;i<n;i++){const x=l[w],x2=l[(w+1)%len],z=x*fr+x2*(1-fr);o[i]=z*v*1.6;l[w]=(z+last)*.5*dec;last=z;w=(w+1)%len}const rel=Math.floor(d*R);for(let i=rel;i<n;i++)o[i]*=Math.exp(-(i-rel)/(R*.12));for(let i=0;i<40;i++)o[i]*=i/40;return o},
  bass(f,d,v){const n=Math.floor(R*(d+.15)),o=new Float32Array(n);for(let i=0;i<n;i++){const t=i/R,e=Math.min(1,t/.006)*Math.exp(-t*2.1)*Math.min(1,(d+.15-t)/.12);o[i]=v*e*(Math.sin(2*Math.PI*f*t)+.42*Math.sin(4*Math.PI*f*t)*Math.exp(-t*4)+.16*Math.sin(6*Math.PI*f*t)*Math.exp(-t*8))}return o},
  piano(f,d,v){const n=Math.floor(R*(d+.5)),o=new Float32Array(n);for(let k=1;k<9&&f*k<9000;k++){const g=v*Math.pow(.56,k-1)*(k==2?1.25:1),w=2*Math.PI*f*k*Math.sqrt(1+.0004*k*k)/R,ph=rnd()*6,q=(1.1+k*.55+f/900)/R;for(let i=0;i<n;i++)o[i]+=g*Math.sin(w*i+ph)*Math.exp(-q*i)}for(let i=0;i<n;i++)o[i]*=Math.min(1,i/90)*(i>d*R?Math.exp(-(i-d*R)/(R*.1)):1);return o},
  vibe(f,d,v){const n=Math.floor(R*(d+1.4)),o=new Float32Array(n);for(let i=0;i<n;i++){const t=i/R;o[i]=v*Math.min(1,t/.004)*(Math.sin(2*Math.PI*f*t)*Math.exp(-t*1.3)*(1+.22*Math.sin(2*Math.PI*4.6*t))+.28*Math.sin(8*Math.PI*f*t)*Math.exp(-t*7))*Math.min(1,(d+1.4-t)*2)}return o},
  bell(f,d,v){const n=Math.floor(R*1.8),o=new Float32Array(n);for(let i=0;i<n;i++){const t=i/R;o[i]=v*Math.min(1,t/.002)*(Math.sin(2*Math.PI*f*t)*Math.exp(-t*3)+.35*Math.sin(2*Math.PI*f*2.76*t)*Math.exp(-t*9)+.12*Math.sin(2*Math.PI*f*5.4*t)*Math.exp(-t*18))*Math.min(1,(1.8-t)*5)}return o},
  flute(f,d,v){const n=Math.floor(R*(d+.08)),o=new Float32Array(n);let ph=0,br=0;for(let i=0;i<n;i++){const t=i/R,vb=1+.0045*Math.sin(2*Math.PI*5.1*t)*Math.min(1,Math.max(0,t-.18)*4);ph+=2*Math.PI*f*vb/R;br+=.18*((rnd()*2-1)-br);const e=Math.min(1,t/.055)*Math.min(1,Math.max(0,d+.08-t)/.09);o[i]=v*e*(Math.sin(ph)+.2*Math.sin(2*ph)+.07*Math.sin(3*ph)+br*.12)}return o},
  accordion(f,d,v){const n=Math.floor(R*(d+.06)),o=new Float32Array(n);for(const de of[-.0028,0,.0031])for(let k=1;k<11&&f*k<6500;k++){const g=v*.33/Math.pow(k,1.15)*(k%2?1:.7),w=2*Math.PI*f*(1+de)*k/R,ph=rnd()*6;for(let i=0;i<n;i++)o[i]+=g*Math.sin(w*i+ph)}for(let i=0;i<n;i++){const t=i/R;o[i]*=Math.min(1,t/.045)*Math.min(1,Math.max(0,d+.06-t)/.07)*(1+.07*Math.sin(2*Math.PI*4.8*t))}return o},
  brush(d,v,hi=.5){const n=Math.floor(R*d),o=new Float32Array(n);let a=0,b=0;for(let i=0;i<n;i++){const x=rnd()*2-1;a+=hi*(x-a);b+=.12*(a-b);o[i]=v*(a-b)*Math.min(1,i/(R*.006))*Math.exp(-i/(R*d*.24))}return o},
  shaker(v){return I.brush(.07,v,.9)},wood(v){const n=Math.floor(R*.09),o=new Float32Array(n);for(let i=0;i<n;i++)o[i]=v*Math.sin(2*Math.PI*820*i/R)*Math.exp(-i/(R*.014));return o}};
 const at=(bar,b)=>(bar*beats+b)*B,hum=()=>(rnd()-.5)*.012*R,vel=v=>v*(.88+rnd()*.24);
 const ctx={I,bars,beats,B,chords:chords.map(chord),sec:b=>b*60/bpm,
  play(inst,bar,b,note,len,v,pan=0,wet=.3){put(I[inst](hz(note),len*60/bpm,vel(v)),at(bar,b)+hum(),pan,wet)},hit(inst,bar,b,args,pan=0,wet=.15){put(I[inst](...args),at(bar,b)+hum(),pan,wet)},
  tune(inst,from,text,v,o={}){text.split("|").forEach((m,k)=>{let b=0;for(const w of m.trim().split(/\s+/)){const[n,l]=w.split(":");if(n!="-")ctx.play(inst,from+k,b+(o.swing&&b%1==.5?.13:0),midi(n)+(o.up||0),l*(o.leg||.95),v,o.pan||0,o.wet??.45);b+=+l}if(Math.abs(b-beats)>1e-6)throw name+" mesure "+(from+k+1)+" : "+b+" temps"})}};
 parts(ctx);
 // salle : peignes et passe-tout, deux tours pour que la fin se fonde dans le début
 const rev=(ds,out)=>{const c=ds.map(d=>({b:new Float32Array(d),i:0,l:0})),ap=[225,556].map(d=>({b:new Float32Array(d),i:0}));for(let k=0;k<2*N;k++){const x=W[k%N];let y=0;for(const q of c){const z=q.b[q.i];q.l=z*.72+q.l*.28;q.b[q.i]=x+q.l*room.fb;q.i=(q.i+1)%q.b.length;y+=z}y*=.16;for(const q of ap){const z=q.b[q.i],u=y+z*.5;q.b[q.i]=u;q.i=(q.i+1)%q.b.length;y=z-u*.5}if(k>=N)out[k-N]+=y*room.mix}};rev([1557,1617,1491,1422],L);rev([1580,1640,1514,1445],Rr);
 let sum=0,pk=0;for(let i=0;i<N;i++)sum+=L[i]*L[i]+Rr[i]*Rr[i];const g=.1/Math.sqrt(sum/N/2),lim=x=>{x*=g;const a=Math.abs(x);return a<.6?x:Math.sign(x)*(.6+.35*Math.tanh((a-.6)/.35))};const b=Buffer.alloc(44+N*4);b.write("RIFF");b.writeUInt32LE(36+N*4,4);b.write("WAVEfmt ",8);b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(2,22);b.writeUInt32LE(R,24);b.writeUInt32LE(R*4,28);b.writeUInt16LE(4,32);b.writeUInt16LE(16,34);b.write("data",36);b.writeUInt32LE(N*4,40);let nan=0,jump=0,prev=lim(L[N-1]),step=0;for(let i=0;i<N;i++){const l=lim(L[i]),r=lim(Rr[i]);if(!(Math.abs(l)<=1))nan++;pk=Math.max(pk,Math.abs(l),Math.abs(r));if(i==0)jump=Math.abs(l-prev);else step=Math.max(step,Math.abs(l-prev));prev=l;b.writeInt16LE(Math.round(l*32767),44+i*4);b.writeInt16LE(Math.round(r*32767),46+i*4)}
 fs.writeFileSync(OUT+name+".wav",b);console.log(name,(N/R).toFixed(1)+" s","crête",pk.toFixed(2),"raccord",jump.toFixed(4),"(plus grand pas",step.toFixed(3)+")","défauts",nan);
}
const bassNote=c=>{let n=c.r;while(n<33)n+=12;return n>=45?n-12:n};
// 1. Menu : valse de bistrot, accordéon et guitare
{const A="C Am Dm G7 C A7 Dm G7",A2="C Am Dm G7 C F G7 C",Bb="F Em Dm C F Em D7 G7";
piece("menu",126,3,[A,A2,Bb,A2].join(" ").split(" "),x=>{
 const a="E5:1 G5:1 E5:1|C5:2 E5:1|F5:1 E5:1 D5:1|B4:3|E5:1 G5:1 C6:1|A5:2 G5:1|F5:1 A5:1 F5:1|D5:3",a2="E5:1 G5:1 E5:1|C5:2 E5:1|F5:1 E5:1 D5:1|B4:3|G5:1 E5:1 C5:1|A5:2 F5:1|E5:1 D5:1 B4:1|C5:3",b="A5:1.5 G5:.5 F5:1|G5:2 E5:1|F5:1.5 E5:.5 D5:1|E5:3|A5:1 C6:1 A5:1|B5:2 G5:1|F#5:1 A5:1 F#5:1|G5:3";
 x.tune("accordion",0,a,.2,{pan:-.15});x.tune("accordion",8,a2,.2,{pan:-.15});x.tune("piano",16,b,.3,{pan:.2});x.tune("accordion",24,a2,.19,{pan:-.15});x.tune("bell",24,a2,.07,{pan:.4,up:12});
 x.chords.forEach((c,k)=>{x.play("bass",k,0,bassNote(c),1.3,.42);const v=voice(c,52);for(const b of[1,2])v.forEach((n,i)=>x.play("pluck",k,b+i*.018,n,.7,.2,.35));x.hit("brush",k,1,[.16,.09]);x.hit("brush",k,2,[.16,.07])});},{fb:.8,mix:.5})}
// 2. Petit-déjeuner : ukulélé léger, flûte et carillon
{const A="G Em C D7 G Em Am D7",B="C G Am D7 C G D7 G";
piece("matin",108,4,[A,B,A,B].join(" ").split(" "),x=>{
 const a="B4:1 D5:1 G5:1.5 D5:.5|E5:2 B4:2|C5:1 E5:1 G5:1 E5:1|D5:3 -:1|B4:1 D5:1 G5:1 B5:1|B5:1.5 A5:.5 G5:2|E5:1 G5:1 E5:1 C5:1|D5:4",b="E5:1 E5:.5 G5:.5 E5:2|D5:1 D5:.5 G5:.5 D5:2|C5:1 E5:1 A5:1 G5:1|F#5:3 -:1|E5:1 G5:1 C6:1 B5:1|B5:1 G5:1 D5:2|A5:1 F#5:1 E5:1 D5:1|G5:3 -:1";
 x.tune("flute",0,a,.2,{pan:-.2});x.tune("flute",8,b,.2,{pan:-.2});x.tune("bell",16,a,.16,{pan:.25,up:12});x.tune("flute",24,b,.19,{pan:-.2});x.tune("bell",24,b,.06,{pan:.3,up:12});
 x.chords.forEach((c,k)=>{const v=voice(c,60);for(const[b,s]of[[0,1],[1,.8],[1.5,.55],[2.5,.7],[3,.85],[3.5,.5]])v.forEach((n,i)=>x.play("pluck",k,b+(b%1?v.length-1-i:i)*.02,n,.45,.17*s,.3,.2));x.play("bass",k,0,bassNote(c),1.6,.34);x.play("bass",k,2,bassNote(c)+7,1.4,.26);for(let b=.5;b<4;b++)x.hit("shaker",k,b,[.08],-.4)});},{fb:.74,mix:.4})}
// 3. Déjeuner : bossa ensoleillée, guitare et flûte
{const A="Fmaj7 Dm7 Gm7 C7 Am7 D7 Gm7 C7",B="Bbmaj7 Bbm6 Am7 D7 Gm7 C7 Fmaj7 F6";
piece("midi",116,4,[A,B,A,B].join(" ").split(" "),x=>{
 const a="A5:1.5 G5:.5 E5:2|F5:1 A5:1 C5:2|D5:1.5 F5:.5 A5:2|G5:3 -:1|E5:1.5 G5:.5 C5:2|D5:1 F#5:1 A5:2|Bb5:1.5 A5:.5 F5:1 D5:1|E5:3 -:1",b="D5:1 F5:1 A5:2|G5:1.5 F5:.5 Db5:2|E5:1 G5:1 C6:2|A5:1.5 F#5:.5 D5:2|F5:1 D5:1 Bb4:1 D5:1|E5:1.5 G5:.5 Bb5:2|A5:3 -:1|C5:1 D5:1 A4:2";
 x.tune("flute",0,a,.18,{pan:-.2,leg:.98});x.tune("flute",8,b,.18,{pan:-.2,leg:.98});x.tune("vibe",16,a,.17,{pan:.2});x.tune("vibe",24,b,.16,{pan:.2});
 x.chords.forEach((c,k)=>{const v=voice(c,53),n=bassNote(c),hits=k%2?[.5,1.5,3]:[0,1,2.5,3.5];for(const b of hits)v.forEach((m,i)=>x.play("pluck",k,b+i*.008,m,.5,.19,.3,.25));x.play("bass",k,0,n,1.3,.36);x.play("bass",k,1.5,n+7,.5,.24);x.play("bass",k,2,n+7,1.3,.32);x.play("bass",k,3.5,n,.4,.22);for(let b=0;b<4;b+=.5)x.hit("shaker",k,b,[b%1?.09:.05],-.45);for(const b of k%2?[1,2]:[0,1.5,3])x.hit("wood",k,b,[.05],.5)});},{fb:.76,mix:.42})}
// 4. Goûter : boîte à musique espiègle, cordes pincées
{const A="D A7 D G D Bm Em A7",B="G D A7 D G F#m Em A7",E="D A7 D G D Bm A7 D";
piece("gouter",120,4,[A,E,B,E].join(" ").split(" "),x=>{
 const a="F#5:.5 A5:.5 D6:1 A5:1 F#5:1|E5:.5 G5:.5 C#6:1 A5:2|D6:.5 C#6:.5 A5:1 F#5:1 A5:1|B5:2 G5:2|F#5:.5 A5:.5 D6:1 A5:1 F#5:1|D5:.5 F#5:.5 B5:1 F#5:2|G5:.5 F#5:.5 E5:1 G5:1 B5:1|A5:3 -:1",e="F#5:.5 A5:.5 D6:1 A5:1 F#5:1|E5:.5 G5:.5 C#6:1 A5:2|D6:.5 C#6:.5 A5:1 F#5:1 A5:1|B5:2 G5:2|F#5:1 A5:1 D6:1 F#5:1|D5:.5 F#5:.5 B5:1 F#5:2|G5:.5 E5:.5 C#5:1 E5:1 A5:1|D5:3 -:1",b="B5:1 D6:1 B5:1 G5:1|A5:1 F#5:1 D5:2|E5:.5 G5:.5 C#6:1 E5:2|F#5:3 -:1|B5:1 D6:1 G5:1 B5:1|A5:1 C#6:1 F#5:2|G5:.5 B5:.5 E5:1 G5:2|A5:1 G5:1 E5:1 C#5:1";
 x.tune("bell",0,a,.2,{pan:-.15,up:12});x.tune("bell",8,e,.2,{pan:-.15,up:12});x.tune("piano",16,b,.27,{pan:.15});x.tune("bell",24,e,.19,{pan:-.15,up:12});x.tune("pluck",24,e,.24,{pan:.3,leg:.5});
 x.chords.forEach((c,k)=>{const n=bassNote(c),v=voice(c,57);x.play("pluck",k,0,n+12,.35,.4,0,.2);x.play("pluck",k,2,n+7+(n+7>47?0:12),.35,.34,0,.2);x.play("bass",k,0,n,.5,.3);x.play("bass",k,2,n+7,.5,.24);for(const b of[1,3])v.forEach(m=>x.play("pluck",k,b,m,.25,.17,.35,.25));x.hit("wood",k,1,[.045],.5);x.hit("wood",k,3,[.055],.5);if(k%4==3)x.hit("wood",k,3.5,[.04],.5)});},{fb:.78,mix:.45})}
// 5. Dîner : ballade jazz aux chandelles, vibraphone, piano et balais
{const A="Dm7 Bbmaj7 Gm7 A7 Dm7 Fmaj7 Em7b5 A7",B="Gm7 C7 Fmaj7 Bbmaj7 Gm7 A7 Dm7 Dm6";
piece("soir",80,4,[A,B,A,B].join(" ").split(" "),x=>{
 const a="A4:1 D5:1 F5:1.5 E5:.5|D5:3 F5:1|G5:1 F5:.5 D5:.5 Bb4:2|C#5:3 -:1|A4:1 D5:1 A5:1.5 G5:.5|E5:3 C5:1|D5:1 E5:.5 G5:.5 Bb5:2|A5:3 -:1",b="Bb5:1.5 A5:.5 G5:1 F5:1|E5:3 G5:1|A5:1.5 G5:.5 E5:1 C5:1|D5:3 -:1|G5:1 F5:.5 D5:.5 Bb4:1 D5:1|E5:1 C#5:1 A4:2|D5:1 F5:1 A5:2|B4:1 D5:3";
 x.tune("vibe",0,a,.24,{pan:-.15,swing:1});x.tune("vibe",8,b,.24,{pan:-.15,swing:1});x.tune("piano",16,a,.27,{pan:.1,swing:1});x.tune("vibe",24,b,.23,{pan:-.15,swing:1});
 x.chords.forEach((c,k)=>{const n=bassNote(c),nx=bassNote(x.chords[(k+1)%x.bars]),w=[n,n+c.q[1],n+c.q[2],nx+(nx>n?-1:1)];w.forEach((m,b)=>x.play("bass",k,b,m,.92,.36));const v=voice(c,52);for(const[b,l]of k%2?[[1.63,.4],[3,.8]]:[[0,1.6],[2.63,.5]])v.forEach((m,i)=>x.play("piano",k,b+i*.01,m,l,.085,.3,.4));for(let b=0;b<4;b++){x.hit("brush",k,b,[.45,.05,.35],-.3);if(b%2){x.hit("brush",k,b,[.12,.1],-.3);x.hit("brush",k,b+.65,[.1,.055],-.3)}}});},{fb:.84,mix:.6})}
