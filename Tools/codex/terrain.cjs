'use strict';
const fs=require('node:fs'), path=require('node:path'), z=require('node:zlib');
const out=path.resolve(__dirname,'../../Assets/Art/Codex/Terrain');
fs.mkdirSync(out,{recursive:true});
const N=1024, count=N*N;
function word(n){const b=Buffer.alloc(4); b.writeUInt32BE(n>>>0); return b}
function chunk(tag,data){
  const body=Buffer.concat([Buffer.from(tag),data]);
  return Buffer.concat([word(data.length),body,word(z.crc32(body))]);
}
function save(name,rgb){
  const raw=Buffer.alloc(count*3+N);
  for(let y=0;y<N;y++) rgb.copy(raw,y*(3*N+1)+1,y*N*3,(y+1)*N*3);
  const header=Buffer.concat([word(N),word(N),Buffer.from([8,2,0,0,0])]);
  fs.writeFileSync(path.join(out,name+'.png'),Buffer.concat([
    Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
    chunk('IDAT',z.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]));
  function edge(step){
    let seam=0,inside=0;
    for(let i=0;i<count;i++){
      const last=Math.floor(i/step)%N===N-1;
      const j=i+(last?1-N:1)*step;
      for(let c=0;c<3;c++){
        const d=Math.abs(rgb[i*3+c]-rgb[j*3+c]);
        if(last) seam+=d; else inside+=d;
      }
    }
    return (seam*(N-1)/inside).toFixed(2);
  }
  console.log(name,'seam/interior',edge(1),edge(N));
}
let seed=98765;
function random(){
  seed=(Math.imul(seed,1664525)+1013904223)>>>0;
  return seed/4294967296;
}
const mix=(a,b,t)=>a+(b-a)*t, fade=t=>t*t*(3-2*t);
function noise(n){
  const grid=Float32Array.from({length:n*n},()=>random()*2-1);
  return (x,y)=>{
    x=(x/N+2)*n%n; y=(y/N+2)*n%n;
    const a=x|0,b=y|0,c=(a+1)%n,d=(b+1)%n,u=fade(x-a);
    return mix(mix(grid[b*n+a],grid[b*n+c],u),mix(grid[d*n+a],grid[d*n+c],u),fade(y-b));
  };
}
// Wrapped distances to the two closest jittered sites.
function fractures(n){
  const sites=Array.from({length:n*n},()=>[random(),random()]);
  return (x,y)=>{
    x*=n/N; y*=n/N;
    let first=10,second=10;
    for(let j=Math.floor(y)-1;j<=Math.floor(y)+1;j++)
      for(let i=Math.floor(x)-1;i<=Math.floor(x)+1;i++){
        const p=sites[((j+n)%n)*n+(i+n)%n];
        const r=(i+p[0]-x)**2+(j+p[1]-y)**2;
        if(r<first){second=first;first=r}
        else if(r<second) second=r;
      }
    return Math.sqrt(second)-Math.sqrt(first);
  };
}
const byte=x=>Math.min(255,Math.max(0,Math.round(x)));
for(const [name,base,tint,strength] of [
  ['grass',[87,103,53],[22,5,-6],.63],
  ['forest_floor',[83,68,47],[-9,14,1],.72],
  ['rock',[112,108,99],[11,3,-9],1.1],
  ['sand_mud',[139,113,79],[16,14,10],.48],
  ['snow',[190,198,204],[3,2,-2],.32]
]){
  const [a,b,c,d,e,f,g,w,v]=[4,9,21,43,102,231,512,7,13].map(noise);
  const fault=fractures(9),chip=fractures(37);
  const rgb=Buffer.alloc(count*3),normal=Buffer.alloc(count*3),h=new Float32Array(count);
  let sum=0;
  for(let i=0;i<count;i++){
    const x=i%N,y=i>>10;
    const u=x+34*w(x,y)+7*d(x,y),t=y+31*v(x,y)+6*c(x,y);
    const patch=a(u,t)+.67*b(u,t)+.4*c(u,t);
    const mid=d(u,t)+.65*e(x,y),fine=f(x,y)+.7*g(x,y),grain=random()-.5;
    let tone,height;
    if(name==='rock'){
      const gap=fault(u+2*f(x,y),t+e(x,y)),small=chip(u,t);
      const crack=Math.exp(-gap*36)+.42*Math.exp(-small*25);
      const ledge=Math.abs(c(u,t)+.5*mid+.13*fine);
      height=6*Math.min(gap,.18)+.9*small-1.2*crack+1.2*ledge+.32*fine+.17*grain;
      tone=15*patch+13*mid+11*fine+16*grain+16*ledge-46*crack;
    }else if(name==='sand_mud'){
      const dry=Math.tanh(2*patch+.5*mid);
      const ripples=Math.sin((t*19+u*5)*2*Math.PI/N+2*b(u,t))*(1+dry);
      height=.45*ripples+mid+.24*fine+.23*grain;
      tone=16*dry+4*ripples+8*mid+6*fine+14*grain;
    }else if(name==='snow'){
      const drift=c(u,t*.5+y*.5)+.4*mid;
      height=2*drift+.4*fine+.32*grain;
      tone=7*patch+7*drift+4*fine+9*grain;
    }else{
      const forest=name==='forest_floor';
      const litter=forest?Math.max(0,f(u,t)+.3*mid-.42)*2:
        g(x+3*w(x,y),y*.25+t*.75)+f(y,x);
      height=.62*mid+.48*fine+.5*litter+.37*grain;
      tone=15*patch+14*mid+13*fine+21*grain+(forest?32:10)*litter;
    }
    h[i]=height;
    const color=b(x,y)+.6*c(u,t)+.25*mid;
    for(let k=0;k<3;k++) rgb[i*3+k]=byte(base[k]+tone+tint[k]*color);
    sum+=.2126*rgb[3*i]+.7152*rgb[3*i+1]+.0722*rgb[3*i+2];
  }
  // Tapered blades and fallen needles crossing tile boundaries.
  if(name==='grass'||name==='forest_floor'){
    const grass=name==='grass';
    for(let j=0;j<(grass?85000:14500);j++){
      const x=random()*N,y=random()*N,angle=random()*6.283+2*w(x,y);
      const len=3+random()*(grass?6:10),light=random()*61-22;
      for(let s=0;s<len;s++){
        const i=((Math.round(y+s*Math.sin(angle))+N)%N)*N+
          (Math.round(x+s*Math.cos(angle))+N)%N;
        const weight=1-s/len;
        h[i]+=.45*weight;
        for(let k=0;k<3;k++){
          const p=i*3+k,old=rgb[p];
          rgb[p]=byte(old+weight*(light+(grass?[2,6,-4]:[14,3,-6])[k]));
          sum+=(rgb[p]-old)*[.2126,.7152,.0722][k];
        }
      }
    }
  }
  console.log(name,'luma %',sum/count/2.55);
  for(let i=0;i<count;i++){
    // PNG rows run downwards, tangent Y points upwards.
    const dx=(h[i+(i%N===0?N-1:-1)]-h[i+(i%N===N-1?1-N:1)])*strength;
    const dy=(h[(i+N)%count]-h[(i+count-N)%count])*strength;
    const scale=127.5/Math.hypot(dx,dy,1);
    normal[3*i]=byte(127.5+scale*dx);
    normal[3*i+1]=byte(127.5+scale*dy);
    normal[3*i+2]=byte(127.5+scale);
  }
  save(name+'_albedo',rgb); save(name+'_normal',normal);
}

