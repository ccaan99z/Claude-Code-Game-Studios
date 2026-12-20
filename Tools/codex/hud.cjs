'use strict';
const fs = require('node:fs'), path = require('node:path'), z = require('node:zlib');
const out = path.resolve(__dirname,'../../Assets/Art/Codex/UI/HUD');
fs.mkdirSync(out,{recursive:true});
function word(n) {
  const b=Buffer.alloc(4); b.writeUInt32BE(n>>>0); return b;
}
function chunk(type,data=Buffer.alloc(0)) {
  const payload=Buffer.concat([Buffer.from(type),data]);
  let crc=-1;
  for(const byte of payload) {
    crc^=byte;
    for(let i=0;i<8;i++) crc=(crc>>>1)^((crc&1)?0xedb88320:0);
  }
  return Buffer.concat([word(data.length),payload,word(~crc)]);
}
// Four samples per axis. Average in premultiplied space to preserve edge color.
const S=4;
let w,h,p;
function canvas(width,height=width) {
  w=width; h=height; p=new Uint32Array(w*h*S*S);
}
function save(name) {
  const raw=Buffer.alloc((4*w+1)*h);
  for(let y=0;y<h;y++) for(let x=0;x<w;x++) {
    let r=0,g=0,b=0,a=0;
    for(let j=0;j<S;j++) for(let i=0;i<S;i++) {
      const c=p[(y*S+j)*w*S+x*S+i], t=c&255;
      r+=(c>>>24)*t; g+=((c>>>16)&255)*t; b+=((c>>>8)&255)*t; a+=t;
    }
    if(a) raw.set([r/a,g/a,b/a,a/(S*S)].map(Math.round),y*(4*w+1)+1+x*4);
  }
  const header=Buffer.concat([word(w),word(h),Buffer.from([8,6,0,0,0])]);
  fs.writeFileSync(path.join(out,name+'.png'),Buffer.concat([
    Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
    chunk('IDAT',z.deflateSync(raw,{level:9})),chunk('IEND')]));
}
function poly(color,...v) {
  const c=parseInt(color.length===6?color+'ff':color,16);
  for(let row=0;row<h*S;row++) {
    const y=(row+.5)/S, xs=[];
    for(let i=0,j=v.length-2;i<v.length;j=i,i+=2) {
      if((v[i+1]>y)!==(v[j+1]>y))
        xs.push(v[i]+(y-v[i+1])*(v[j]-v[i])/(v[j+1]-v[i+1]));
    }
    xs.sort((a,b)=>a-b);
    const at=x=>row*w*S+Math.ceil(x*S-.5);
    for(let i=0;i<xs.length;i+=2) p.fill(c,at(xs[i]),at(xs[i+1]));
  }
}
const ink='0B1213', rim='859992', pale='DFEBDF', gold='FFB746', clear='00000000';
function rect(c,x,y,a,b) {poly(c,x,y,a,y,a,b,x,b)}
function plate(c,d,k) {
  const a=w-d,b=h-d;
  poly(c,d+k,d,a-k,d,a,d+k,a,b-k,a-k,b,d+k,b,d,b-k,d,d+k);
}
function shell(edge,face,k=8) {
  plate(ink,0,k); plate(edge,1,k-.5); plate(face,2,k-1);
}
for(const [id,width,height,k,face] of [
  ['main',320,128,10,'172423F5'],['small',160,72,7,'202E2DF7'],['tooltip',240,96,5,'101919FC']]) {
  canvas(width,height);
  shell(id==='tooltip'?'B89A64':rim,face,k);
  rect(gold,k+2,1,k+14,3);
  rect('40514D',k+1,h-4,w-k-1,h-3);
  if(id==='main') for(const x of [w-23,w-18]) poly(rim,x,5,x+3,5,x,10,x-3,10);
  save('panel_'+id);
}
for(const [id,edge,face,light] of [
  ['normal',rim,'293A38','465955'],['hover',gold,'374641','826739'],
  ['pressed',gold,'191F1D','101616'],['disabled','485451','202928','2C3634']]) {
  canvas(144,48); shell(edge,face,6);
  rect(light,7,2,w-7,5);
  rect(id==='pressed'?gold:ink,7,h-5,w-7,h-2);
  if(id==='hover') rect(gold,7,2,w-7,3);
  save('button_'+id);
}
canvas(72); shell(rim,ink); plate(clear,5,6);
rect(gold,10,2,22,5); save('button_icon_frame');
canvas(64);
for(const y of [42,32,22]) {
  poly(ink,5,y,13,y-6,51,y-6,59,y,59,y+9,51,y+14,13,y+14,5,y+9);
  poly(gold,8,y,56,y,56,y+7,50,y+11,14,y+11,8,y+7);
}
poly(ink,5,15,14,9,50,9,59,15,59,25,50,31,14,31,5,25);
poly('FFDA89',9,19,16,13,48,13,55,19,48,25,16,25);
rect(ink,24,17,40,21); save('res_money');
canvas(64);
poly(pale,29,6,32,2,35,6,37,23,60,36,60,42,37,36,36,48,44,55,44,59,32,56,20,59,20,55,28,48,27,36,4,42,4,36,27,23);
rect(ink,30,15,34,25); save('res_air_capacity');
canvas(64);
poly(pale,6,26,17,26,22,17,39,17,44,22,61,22,61,27,47,27,57,34,57,37,6,37);
poly(pale,4,40,60,40,60,46,52,54,12,54,4,46);
for(const x of [16,32,48]) poly(ink,x-4,45,x,42,x+4,45,x+4,48,x,51,x-4,48);
save('res_ground_capacity');
canvas(512); shell(rim,'192624',16);
plate('465955',9,11); plate(ink,10,10); plate(clear,12,9);
for(let i=0;i<4;i++) {
  const mark=(c,x,y,a,b)=>poly(c,...[[x,y],[a,y],[a,b],[x,b]].flatMap(([u,v])=>
    [[u,v],[512-v,u],[512-u,512-v],[v,512-u]][i]));
  for(let x=32;x<512;x+=16) mark(x===256?gold:rim,x-1,3,x+1,x%64?6:9);
  mark(gold,17,3,26,6);
}
save('minimap_frame');
canvas(160,16); shell('60736D','101918',4); save('progress_bar_bg');
canvas(152,8); plate(gold,0,2); rect('FFDA89',2,0,150,1); save('progress_bar_fill');
canvas(96);
for(const u of [1,-1]) for(const v of [1,-1]) {
  const corner=(c,d,t)=>poly(c,...[d,d,22,d,22,t,t,t,t,22,d,22].map((x,i)=>(i%2?v:u)>0?x:96-x));
  corner(ink,0,5); corner(gold,1,4);
}
save('selection_bracket');
