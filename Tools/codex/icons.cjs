// Logical canvas 128 x 128. Indexed scanline rasterizer, supersampled RGBA output.
const fs=require('node:fs'), path=require('node:path'), z=require('node:zlib')
const root=path.resolve(__dirname,'../../Assets/Art/Codex/UI/Icons')
const colors=['000000','101b21','263638','485648','75816a','abb599','e3ebd6','efb451','79c9ce','469fff','ff565c'].map(h=>Buffer.from(h,'hex'))
const S=6,N=128*S, pixels=Buffer.alloc(N*N)
function poly(c,...v){
 const ys=v.filter((_,i)=>i%2)
 for(let j=Math.max(0,Math.floor(Math.min(...ys)*S));j<Math.min(N,Math.max(...ys)*S);j++){
  const y=(j+.5)/S,x=[]
  for(let i=0,k=v.length-2;i<v.length;k=i,i+=2){
   const a=v[i+1],b=v[k+1]
   if((a>y)!=(b>y)) x.push(Math.round(S*(v[i]+(v[k]-v[i])*(y-a)/(b-a))))
  }
  x.sort((a,b)=>a-b)
  for(let i=0;i<x.length;i+=2) pixels.fill(c,j*N+Math.max(0,x[i]),j*N+Math.min(N,x[i+1]))
 }
}
function rect(c,x,y,w,h){poly(c,x,y,x+w,y,x+w,y+h,x,y+h)}
function oval(c,x,y,w,h=w){
 const p=[]
 for(let i=0;i<80;i++){const a=i*Math.PI/40;p.push(x+w*Math.cos(a),y+h*Math.sin(a))}
 poly(c,...p)
}
function line(c,w,x,y,u,v){
 const f=w/2/Math.hypot(u-x,v-y),a=(v-y)*f,b=(x-u)*f
 poly(c,x+a,y+b,u+a,v+b,u-a,v-b,x-a,y-b)
}
function uint(n){const b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b}
function chunk(type,data=Buffer.alloc(0)){
 const b=Buffer.concat([Buffer.from(type),data])
 let crc=-1
 for(const byte of b){crc^=byte;for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0)}
 return Buffer.concat([uint(data.length),b,uint(~crc)])
}
function save(name,card=true){
 const size=card?256:128,d=N/size,raw=Buffer.alloc(size*(size*4+1))
 if(card){
  const source=Buffer.from(pixels)
  for(let i=0;i<source.length;i++)if(!source[i]){
   for(let j=0;j<16;j++){
    const a=j*Math.PI/8
    if(source[i+Math.round(10*Math.sin(a))*N+Math.round(10*Math.cos(a))]){pixels[i]=1;break}
   }
  }
 }
 let offset=0
 for(let y=0;y<N;y+=d){
  offset++
  for(let x=0;x<N;x+=d){
   let r=0,g=0,b=0,n=0
   for(let j=y;j<y+d;j++)for(let i=x;i<x+d;i++){
    const index=pixels[j*N+i]
    if(index){const p=colors[index];r+=p[0];g+=p[1];b+=p[2];n++}
   }
   for(const value of [r/n,g/n,b/n,255*n/d/d])raw[offset++]=Math.round(value)
  }
 }
 const dir=path.join(root,card?'Cards':'Nato')
 fs.mkdirSync(dir,{recursive:true})
 fs.writeFileSync(path.join(dir,name+'.png'),Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([uint(size),uint(size),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(raw)),chunk('IEND')]))
 pixels.fill(0)
}
function cabin(x,y,w,h){
 rect(3,x,y,w,h);rect(4,x,y,w*.68,h);rect(5,x,y,w,3)
 for(let i=x+4;i<x+w-8;i+=11){rect(1,i,y+5,9,9);rect(8,i,y+6,8,5)}
}
function mast(x,y,h){rect(5,x-1,y-h,2,h);oval(7,x,y-h,2.5)}
function guns(x,y){
 for(let i of [8,0]){
  line(2,6,x+i,y,x+27+i,y-32);line(5,2,x+i,y-2,x+27+i,y-34)
  line(4,9,x+i,y,x+13+i,y-16)
 }
}
const units=['air_fighter','air_attack_helo','air_transport_helo','air_recon','ground_command','ground_supply','ground_builder','ground_apc','ground_tank','ground_aa']
for(const [i,id] of units.entries()){
 if(i===0||i===3){
  for(const s of [-1,1]){
   function wing(c,...p){poly(c,...p.map((v,j)=>j%2?v:64+s*v))}
   if(i===0){
    wing(4,4,30,49,75,49,83,10,73,24,105,24,112,4,104)
    wing(3,10,45,41,77,11,69,16,94,5,103)
    wing(5,4,30,49,75,49,79,6,40)
    rect(6,63+46*s,66,2,21);rect(7,62+34*s,66,5,9)
    rect(2,60+7*s,87,8,25)
   }else{
    wing(4,3,39,54,51,54,60,4,61);wing(5,3,39,54,51,54,54,3,45)
    wing(3,3,89,26,77,26,86,3,108);rect(7,62+48*s,50,4,10)
   }
  }
  oval(4,64,52,9,43);poly(5,64,9,64,103,55,55)
  oval(1,64,40,6,17);oval(8,63,37,4,12);rect(7,60,65,8,4)
  rect(3,61,77,6,39)
 }else if(i<3){
  const t=i===2
  poly(4,74,61,108,56,114,42,120,42,116,66,70,76)
  line(5,2,78,62,109,57);rect(7,102,56,4,10)
  oval(2,113,60,8);line(6,2,107,54,119,66);line(6,2,107,66,119,54)
  rect(2,50,32,5,24);rect(5,7,32,91,3);rect(7,7,32,8,3)
  if(t){cabin(25,51,57,35);oval(4,25,69,16,17);rect(2,39,56,20,29);rect(3,41,58,16,25);rect(7,42,62,6,4)}
  else{
   poly(4,9,77,38,51,76,51,82,67,53,82,15,82)
   rect(2,7,82,28,4);rect(3,46,69,25,12);oval(1,47,75,6);oval(7,47,75,3)
  }
  poly(1,11,73,27,52,42,52,31,72);poly(8,16,69,28,55,36,55,29,68)
  rect(3,39,44,31,9);rect(5,39,44,31,3)
  for(let x of [26,69]){rect(2,x,80,3,12);oval(1,x,93,5);oval(4,x,93,2)}
 }else if(i===5){
  rect(2,10,76,106,10);cabin(79,47,24,30);rect(4,102,62,14,15);rect(7,111,65,5,5)
  rect(3,10,40,65,36);rect(5,10,40,65,4)
  for(let x=13;x<74;x+=12)rect(4,x,45,9,23)
  for(let x of [24,48,96]){oval(1,x,86,11);oval(4,x,86,6);oval(2,x,86,3)}
 }else{
  const end=i===6?77:98
  poly(1,12,76,end,76,end-9,95,23,95)
  for(let x=25;x<end-4;x+=12){oval(4,x,85,5);oval(2,x,85,2)}
  poly(3,11,60,end-11,60,end+4,75,11,78);rect(5,11,60,end-20,4);rect(7,19,66,11,5)
  if(i===4){cabin(14,39,70,21);mast(26,39,21);rect(2,39,39,23,21);rect(6,49,42,3,15);rect(6,43,48,15,3)}
  if(i===6){cabin(22,33,31,32);rect(4,53,51,25,17);line(5,6,52,73,103,86);poly(4,98,56,109,56,108,81,119,94,97,94);rect(7,98,57,11,5);rect(5,97,90,22,4)}
  if(i===7){cabin(15,47,68,16);rect(3,44,40,20,8);rect(5,55,37,33,3);mast(21,47,17)}
  if(i===8){line(4,7,58,47,119,39);line(5,2,58,45,119,37);rect(3,43,32,17,7);poly(4,24,59,32,39,62,37,80,54,73,59);poly(5,24,59,32,39,62,37,34,45);rect(2,40,47,16,5)}
  if(i===9){guns(48,52);cabin(30,44,43,17)}
 }
 save(id)
}

function crate(x,y){
 rect(2,x,y,25,23);rect(4,x+2,y+2,21,19)
 line(3,3,x+3,y+3,x+22,y+20);line(3,3,x+22,y+3,x+3,y+20);rect(7,x+8,y+2,9,4)
}
function gate(x,y,w){
 rect(1,x,y,w,28)
 for(let j=2;j<21;j+=5)rect(3,x+2,y+j,w-4,3)
 rect(7,x+2,y+23,4,4)
}
function base(){rect(2,10,94,108,7);rect(5,10,94,108,2)}
base();cabin(22,70,84,24);guns(59,64);rect(4,42,57,39,13);save('aa_site')
base();poly(3,14,94,14,65,34,42,94,42,114,65,114,94)
poly(5,14,65,34,42,94,42,114,65,91,48,37,48)
gate(25,66,32)
for(let x of [72,84,96]){rect(5,x,69,8,17);poly(7,x,69,x+4,59,x+8,69)}
save('ammo_depot')
base();mast(33,59,35);mast(43,59,23);cabin(14,59,100,35);cabin(50,34,51,25);gate(48,66,29);rect(7,49,58,27,4);save('command_center')
rect(3,49,44,30,63);rect(4,49,49,12,58);rect(2,37,103,54,7)
poly(4,44,59,26,29,102,29,84,59);cabin(31,31,66,18);rect(5,24,25,80,6);mast(71,25,15);rect(7,45,55,38,4);save('control_tower')
function strip(){
 poly(3,13,111,47,17,81,17,115,111)
 for(const s of [-1,1])line(5,3,64+s*15,19,64+s*45,109)
 for(let y=24;y<92;y+=15)rect(6,62,y,4,9)
 for(let x=37;x<96;x+=10)rect(7,x,95,5,12)
}
strip();save('runway')
strip();rect(3,13,50,25,40);cabin(8,34,39,20);mast(22,34,16);rect(4,78,70,39,26);gate(83,72,28);save('forward_airfield')
base()
for(let x of [18,36]){rect(3,x,23,12,50);rect(7,x,29,12,5)}
for(let x of [13,47,81]){poly(4,x,93,x,57,x+34,40,x+34,93);line(5,3,x,57,x+34,40);gate(x+5,66,25)}
save('ground_factory')
base();oval(5,64,87,51,51);pixels.fill(0,94*S*N);base();rect(3,13,66,102,28)
gate(26,64,76);rect(1,26,90,76,4);rect(7,54,51,20,5);save('hangar')
oval(2,64,67,55,43);oval(4,64,62,55,42);oval(6,64,62,47,36);oval(3,64,62,43,32)
for(let x of [44,75])rect(6,x,41,9,42)
rect(6,48,58,32,8);rect(7,60,21,8,7);save('helipad')
base();cabin(14,36,98,58);gate(23,66,32);crate(57,71);crate(83,71);crate(70,48);save('logistics_center')
base();mast(91,62,42);rect(7,92,21,22,12);cabin(58,59,49,35);crate(10,71);crate(36,71);crate(23,48);save('logistics_outpost')
base();cabin(26,73,76,21);rect(3,53,50,17,24)
oval(4,59,40,36,25);poly(5,23,36,86,16,96,39,29,53);line(2,4,25,28,89,55);line(6,3,58,42,71,16);oval(7,71,16,5);save('radar_station')
base();mast(60,67,55);poly(7,61,13,106,22,61,40);cabin(31,61,66,33);gate(51,66,26);save('sector_control')

// Simplified tactical glyphs
for(const [i,id] of units.entries())for(const enemy of [false,true]){
 for(const [r,c] of [[60,1],[57,enemy?10:9],[48,1]]){
  if(enemy)poly(c,64,64-r,64+r,64,64,64+r,64-r,64)
  else rect(c,64-r,24+(60-r),2*r,80-2*(60-r))
 }
 const bar=(x,y,u,v)=>line(6,6,x,y,u,v)
 if(i===0){bar(64,37,64,88);poly(6,39,70,64,46,89,70,64,60);rect(6,53,78,22,6)}
 if(i===1||i===2){bar(44,52,84,52);bar(64,51,64,63);oval(6,64,65,21,6)
 if(i===1){bar(51,82,64,72);bar(64,72,77,82)}else rect(6,54,74,20,9)}
 if(i===3){poly(6,34,64,64,47,94,64,64,81);oval(1,64,64,12);oval(6,64,64,6)}
 if(i===4){rect(6,51,41,6,44);rect(6,55,46,24,16)}
 if(i===5){rect(6,46,48,36,32);rect(1,51,53,26,22);bar(46,64,82,64)}
 if(i===6){rect(6,44,53,40,6);for(let x of [44,61,78])rect(6,x,57,6,19)}
 if(i===7||i===8){oval(6,64,64,26,14);oval(1,64,64,19,8);if(i===7){bar(48,48,80,80);bar(48,80,80,48)}}
 if(i===9){oval(6,64,75,21,23);oval(1,64,75,15,17);rect(1,43,75,42,24);oval(6,64,43,4)}
 save(id+(enemy?'_enemy':'_friend'),false)
}

