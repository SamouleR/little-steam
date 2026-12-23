// Musique originale du teaser, 120 à la noire, calée sur le montage (1 mesure = 2 s). node musique-teaser.js → Travail/teaser/musique/teaser.wav
const fs=require("fs");let src=fs.readFileSync("B:/PetiteVapeur/Travail/outils/musique.js","utf8");src=src.slice(0,src.indexOf("// 1. Menu")).replace(/OUT="[^"]*"/,'OUT="B:/PetiteVapeur/Travail/teaser/musique/"');fs.mkdirSync("B:/PetiteVapeur/Travail/teaser/musique",{recursive:true});
eval(src+`
// 0-3 ouverture | 4-5 Anis | 6-16 mécanismes | 17-24 petites bêtes | 25-26 riposte | 27-29 montage | 30-31 la tasse | 32-35 logo | 36-37 silence
const ch="Dm Bb Gm A7 D G D Bm G A7 D F#m G Em A7 D A7 Dm A7 Dm Gm Dm Bb Gm A7 D A7 D G A7 G A7 D G A7 D D D".split(" ");
piece("teaser",120,4,ch,x=>{
 // ouverture : boîte à musique seule
 x.tune("bell",0,"D5:1 F5:1 A5:1 F5:1|D5:1 F5:1 Bb5:2|G5:1 Bb5:1 D6:1 Bb5:1|A5:1 C#6:1 E6:2",.2,{pan:-.1,wet:.7});x.tune("vibe",0,"D4:4|Bb3:4|G3:4|A3:4",.2,{pan:.2,wet:.6});
 const A="D5:.5 F#5:.5 A5:1 F#5:.5 A5:.5 D6:1|B5:1 G5:1 D5:1 G5:1",T="A5:.5 F#5:.5 D5:1 F#5:.5 A5:.5 D6:1|D6:.5 C#6:.5 B5:1 F#5:1 B5:1|B5:.5 A5:.5 G5:1 D5:1 G5:1|A5:.5 G5:.5 E5:1 C#5:1 E5:1|F#5:.5 A5:.5 D6:1 A5:1 F#5:1|A5:.5 F#5:.5 C#6:1 A5:1 F#5:1|G5:.5 B5:.5 D6:1 B5:1 G5:1|E5:.5 G5:.5 B5:1 G5:1 E5:1|C#5:.5 E5:.5 A5:1 G5:1 E5:1|F#5:1 A5:1 D6:2|C#6:1 E6:1 A5:2";
 x.tune("accordion",4,A,.2,{pan:-.15});x.tune("accordion",6,T,.18,{pan:-.15});x.tune("bell",10,T.split("|").slice(4).join("|"),.09,{pan:.35,up:12});
 // les bêtes : pizzicati sournois
 const S="D4:.5 -:.5 F4:.5 -:.5 A4:.5 G#4:.5 A4:1|C#4:.5 -:.5 E4:.5 -:.5 G4:.5 F#4:.5 G4:1|D4:.5 -:.5 F4:.5 -:.5 A4:.5 Bb4:.5 A4:1|G4:.5 -:.5 Bb4:.5 -:.5 D5:.5 C#5:.5 D5:1|F4:.5 -:.5 A4:.5 -:.5 D5:.5 C#5:.5 D5:1|D4:.5 -:.5 F4:.5 -:.5 Bb4:.5 A4:.5 Bb4:1|G4:.5 Bb4:.5 D5:.5 G5:.5 F5:.5 D5:.5 Bb4:1|A4:.5 C#5:.5 E5:.5 A5:.5 G5:.5 E5:.5 C#5:1";
 x.tune("pluck",17,S,.5,{pan:-.2,leg:.5,wet:.5});x.tune("piano",17,S,.2,{pan:.2,up:-12,leg:.5});x.tune("flute",21,"A5:3 G#5:1|Bb5:3 A5:1|D6:2 Bb5:2|C#6:3 -:1",.11,{pan:.3});
 // riposte et montage : tout le monde
 const R="D6:.5 A5:.5 F#5:.5 A5:.5 D6:1 F#6:1|E6:.5 C#6:.5 A5:.5 C#6:.5 E6:2|F#6:1 D6:1 A5:1 D6:1|G6:1 D6:1 B5:1 D6:1|E6:.5 F#6:.5 G6:.5 E6:.5 C#6:1 E6:1";
 x.tune("accordion",25,R,.2,{pan:-.15});x.tune("bell",25,R,.1,{pan:.3});x.tune("piano",25,R,.2,{pan:.1,up:-12});
 // la tasse : on retient son souffle
 x.tune("vibe",30,"B4:1 D5:1 G5:2|C#5:1 E5:1 A5:2",.24,{wet:.7});x.tune("bell",30,"-:4|A5:.5 B5:.5 C#6:.5 D6:.5 E6:.5 F#6:.5 G6:.5 A6:.5",.13,{wet:.6});
 // logo
 const Z="D6:1.5 A5:.5 F#5:1 A5:1|B5:1.5 G5:.5 D6:2|C#6:1 E6:1 A5:1 C#6:1|D6:4";x.tune("accordion",32,Z,.22,{pan:-.15});x.tune("bell",32,Z,.13,{pan:.3,up:12});x.tune("piano",32,Z,.24,{pan:.1});
 x.chords.forEach((c,k)=>{if(k<4||k>35)return;const n=bassNote(c),v=voice(c,57);if(k==35){x.play("bass",k,0,n,3,.5);v.forEach((m,i)=>x.play("pluck",k,i*.05,m,3,.3,.2));return}if(k==30||k==31){x.play("bass",k,0,n,3.5,.3);return}
  const sly=k>16&&k<25,hot=k>=25;x.play("bass",k,0,n,sly?.5:.9,.42);x.play("bass",k,2,n+7,sly?.5:.9,.34);if(hot){x.play("bass",k,1,n,.5,.28);x.play("bass",k,3,n+7,.5,.28)}
  for(const b of sly?[1,3]:[1,1.5,3,3.5])v.forEach((m,i)=>x.play("pluck",k,b+i*.01,m,.25,sly?.15:.19,.3,.25));
  for(let b=0;b<4;b+=.5)if(!sly||b%1)x.hit("shaker",k,b,[b%1?.13:.07],-.4);for(const b of[1,3])x.hit("brush",k,b,[.18,hot?.26:.17,.7],.1);for(const b of sly?[0,1.5,2,3.5]:[1.75,3.75])x.hit("wood",k,b,[.08],.45);
  x.hit("bass",k,0,[55,.35,.5],0,.05);x.hit("bass",k,2,[55,.35,hot?.45:.3],0,.05)});
 for(const k of[3,24,31])for(let i=0;i<8;i++)x.hit("brush",k,2+i*.25,[.12,.05+i*.025,.8],0);for(const k of[4,17,25,32])x.hit("brush",k,0,[1.4,.42,.95],0,.6);
},{fb:.79,mix:.45});`);
