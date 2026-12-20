const fs=require('fs'), base='Assets/Art/Codex/', dir=base+'Buildings/'
const A='Armor',D='Graphite',T='TeamColor',G='Glass',S='Steel',Y='Amber',L='Lamp'
let faces={},count=0,rows=[]
const add=(a,b)=>a.map((v,i)=>v+b[i]),sub=(a,b)=>a.map((v,i)=>v-b[i]),mul=(a,k)=>a.map(v=>v*k)
const cross=([a,b,c],[x,y,z])=>[b*z-c*y,c*x-a*z,a*y-b*x],unit=a=>mul(a,1/Math.hypot(...a))
function face(m,...p){
 for(let i=2;i<p.length;i++){
 let tri=[p[0],p[i-1],p[i]]
 if(Math.hypot(...cross(sub(tri[1],tri[0]),sub(tri[2],tri[0])))<1e-6)throw Error(m)
 ;(faces[m]??=[]).push(tri);count++
 }}
function loft(m,...rings){
 face(m,...rings[0].slice().reverse())
 for(let k=1;k<rings.length;k++){
 let a=rings[k-1],b=rings[k]
 a.forEach((p,i)=>{let j=(i+1)%a.length;face(m,p,a[j],b[j],b[i])})
 }
 face(m,...rings.at(-1))
}
function rod(m,a,b,r,n=8,end=r){
 let w=unit(sub(b,a)),u=unit(cross(w,Math.abs(w[1])>.9?[1,0,0]:[0,1,0])),v=cross(w,u)
 let ring=(p,h)=>Array.from({length:n},(_,i)=>{let t=i*2*Math.PI/n;return add(p,add(mul(u,h*Math.cos(t)),mul(v,h*Math.sin(t))))})
 loft(m,ring(a,r),ring(b,end))
}
function hull(m,...levels){
 loft(m,...levels.map(([y,w,l,z=0,c=.2,x=0])=>{
 let a=w/2,b=l/2
 return (c?[[a,b-c],[a,-b+c],[a-c,-b],[-a+c,-b],[-a,-b+c],[-a,b-c],[-a+c,b],[a-c,b]]:[[a,b],[a,-b],[-a,-b],[-a,b]]).map(([i,j])=>[x+i,y,z+j])
 }))
}
function box(m,x,y,z,w,h,l,c=0){hull(m,[y-h/2,w,l,z,c,x],[y+h/2,w,l,z,c,x])}
const both=f=>[-1,1].forEach(f)

fs.mkdirSync(dir,{recursive:true})
const defs=base+'../../_AirRTS/Data/BuildingDefinitions/'
const sizes={}
for(const file of fs.readdirSync(defs).filter(f=>f.endsWith('.asset'))){
 const data=fs.readFileSync(defs+file,'utf8'),id=data.match(/^  id: (\w+)/m)?.[1]
 if(id)sizes[id]=data.match(/footprint: {x: ([\d.]+), y: ([\d.]+)}/).slice(1).map(Number)
}
if(Object.keys(sizes).length!==13)throw Error('Definitions')
Object.assign(sizes,{airbase_parking_spot:[30,36],airbase_taxiway_straight:[30,30],airbase_taxiway_corner:[30,30],airbase_revetment:[30,36]})
function save(id,w,d){
 const points=Object.values(faces).flat(2)
 for(const [axis,min,max] of [[0,-w/2,w/2],[1,0],[2,-d/2,d/2]]){
 const values=points.map(p=>p[axis])
 if(Math.min(...values)!==min || (max && Math.max(...values)!==max))throw Error(id+' bounds '+axis)
 }
 if(!faces[T]||count<200||count>2500)throw Error(id+count)
 for(const [m,tris] of Object.entries(faces)){
 let out='o '+m+'\ns off\n',i=1
 for(const tri of tris){
 for(const p of tri)out+='v '+p.map(v=>+v.toFixed(5)).join(' ')+'\n'
 out+='f '+[i,i+1,i+2].join(' ')+'\n';i+=3
 }
 fs.writeFileSync(dir+id+(m===D?'':'_'+m)+'.obj',out)
 }
 rows.push('| '+id+' | '+w+' × '+d+' | '+count+' |')
 faces={};count=0
}
const line=(m,x,z,w,d)=>box(m,x,.22,z,w,.04,d)
function arc(m,x,z,r,width,angle,n){
 const p=(i,h)=>[x-h*Math.cos(i*angle/n),.245,z-h*Math.sin(i*angle/n)]
 for(let i=0;i<n;i++)face(m,p(i,r),p(i+1,r),p(i+1,r+width),p(i,r+width))
}
function mast(x,y,z,h){
 rod(S,[x,y,z],[x,h-.5,z],.35,6,.12)
 box(Y,x,h-.25,z,.46,.5,.46)
}
function office(x,z,w,d,h){
 hull(A,[.2,w,d,z,1,x],[h-2,w-1,d-1,z,1,x])
 box(G,x,h-1.4,z,w-.8,1.2,d-.8,1)
 box(T,x,h-.64,z,w,.32,d,1)
 box(S,x,h-.24,z,w+.4,.48,d+.4,1)
 for(let i=-2;i<=2;i++)box(D,x+i*w*.16,h-1.42,z+d/2-.4,.23,1.25,.26)
 box(D,x,1.72,z+d/2,3,3,.36)
}
function shed(x,z,w,d,h){
 hull(A,[.2,w,d,z,.6,x],[h*.68,w,d,z,.6,x],[h,w*.6,d,z,.6,x])
 box(D,x,h*.32,z+d/2,w*.81,h*.61,.4)
 for(let i=-2;i<=2;i++)box(S,x+i*w*.15,h*.31,z+d/2+.24,w*.142,h*.57,.15)
 box(T,x,h*.67,z+d/2,w*.86,.66,.6)
 for(let i=-2;i<=2;i++)box(i===0?T:S,x,h,z+i*d*.21,w*.55,.24,d*.06)
 both(s=>box(Y,x+s*w*.43,1.2,z+d/2,.55,2,.8))
}
for(const [id,[w,d]] of Object.entries(sizes)){
 box(D,0,.1,0,w,.2,d)
 switch(id){
 case 'runway':case 'forward_airfield':
 both(s=>{
 line(L,s*w*.34,0,.8,d-8)
 line(T,s*w*.43,0,3,18)
 for(let i=0;i<6;i++)line(L,(i-2.5)*w*.09,s*(d/2-16),w*.05,21)
 for(let i=-8;i<=8;i++)box(i===0?Y:L,s*w*.37,.4,i*d/18,1,.4,1)
 })
 for(let i=-6;i<=6;i++)line(L,0,i*d/16,1.4,d/32)
 break
 case 'airbase_taxiway_corner':case 'airbase_taxiway_straight':
 for(const r of [3,15,27]){
 const m=r===15?Y:L
 if(id.endsWith('corner'))arc(m,15,15,r-.2,.4,Math.PI/2,24)
 else line(m,15-r,0,.4,30)
 }
 both(s=>{for(let i=-3;i<=3;i++)box(i===0?T:G,s*14,.225,i*4,.8,.05,1.6)})
 if(id.endsWith('corner'))both(s=>line(T,s*10,-13,2,.8))
 if(id.endsWith('straight'))both(s=>line(T,s*13,0,.6,4))
 break
 case 'airbase_revetment':case 'airbase_parking_spot':
 line(Y,0,4,.42,28)
 line(Y,0,-10,6,.48)
 both(s=>{
 line(L,s*10,0,.3,30)
 for(let i=-3;i<=3;i++)line(i===0?T:L,s*9,i*4,1.5,.5)
 if(id.endsWith('revetment'))hull(A,[.2,4,32,-2,1,s*13],[5,2,30,-2,.5,s*13])
 })
 if(id.endsWith('revetment'))hull(S,[.2,22,4,-16,1],[5,24,2,-16,.5])
 break
 case 'helipad':
 arc(L,0,0,10,.8,2*Math.PI,40)
 both(s=>{line(L,s*3,0,1.4,11);line(T,s*12,0,2,5)
 both(t=>rod(Y,[s*12,.2,t*12],[s*12,1,t*12],.52))})
 line(L,0,0,4.6,1.4)
 break
 case 'hangar':shed(0,-6,46,44,17.88)
 both(s=>line(Y,s*16,23,.4,13))
 break
 case 'ground_factory':
 both(s=>{shed(s*14,-2,26,32,12)
 rod(S,[s*22,.2,-21],[s*22,15,-21],2,10,1.4)
 rod(Y,[s*22,15,-21],[s*22,16,-21],1.4,10)})
 break
 case 'ammo_depot':
 both(s=>{shed(s*7,-4,12,19,7.88)
 for(let i=0;i<4;i++)box(i%2?Y:S,s*(2+i*3),.9,11,2.8,1.4,1)})
 break
 case 'logistics_center':case 'logistics_outpost':{
 const big=w===50
 shed(-w*.17,-5,w*.54,d*.53,big?11.88:7.88)
 for(const z of [-9,0]){
 let x=w*.31
 rod(S,[x,.2,z],[x,6,z],3.7,12)
 rod(T,[x,6,z],[x,6.8,z],3.7,12,3)
 rod(D,[x,6.8,z],[x,7,z],1)
 }
 for(let i=0;i<(big?5:3);i++){
 let x=w*.38-i*5
 box(A,x,1.7,d/2-5,4,3,8,.25)
 both(s=>box(S,x,1.75,d/2-5+s*3,4.1,3.1,.34))
 }
 break}
 case 'command_center':
 office(0,-5,34,21,8);office(0,-8,20,12,15)
 mast(-6,15,-10,24);mast(6,15,-10,20)
 both(s=>{box(A,s*13,2.3,10,7,4.2,9,1);line(Y,s*6,13,.4,13)})
 break
 case 'sector_control':
 office(-3,-3,14,12,6)
 mast(7,.2,0,14);box(T,4,11,0,6,3,.22)
 break
 case 'control_tower':
 hull(A,[.2,9,9,0,1],[4,5,5,0,1],[19,5,5,0,1],[21,10,10,0,2])
 box(T,0,21.3,0,10,.6,10,2)
 hull(G,[21.6,9,9,0,2],[25,11,11,0,2])
 box(S,0,25.4,0,11.6,.8,11.6,2)
 box(D,0,1.7,4,2,3,1.1);box(L,0,3.4,3.6,2,.3,.7)
 mast(0,25.8,0,30)
 break
 case 'radar_station':
 office(0,0,14,12,6)
 rod(A,[0,6,0],[0,18,0],3,8,1.5)
 rod(S,[0,18,0],[0,19,0],2)
 for(let i=-4;i<=4;i++){
 let z=i*i*.12,h=7-Math.abs(i)*.85
 box('Antenna',i*1.8,21.5,z,1.76,h,.45)
 rod('Antenna',[0,19,0],[i*1.8,21.5,z+.4],.16,6)
 }
 rod('Antenna',[0,21,0],[0,21,5],.23)
 break
 case 'aa_site':
 rod(S,[0,.2,0],[0,1,0],9,12)
 rod(T,[0,1,0],[0,1.6,0],5,12)
 box(A,0,2.7,0,7,2.2,6,1)
 both(s=>{
 box(D,s*4,3,0,2.6,3,5,.35)
 for(let i=0;i<2;i++)rod(S,[s*(3.5+i),3,1],[s*(3.5+i),5.6,8],.38)
 box(A,s*10,1,0,2,1.6,14,.5)
 })
 break
 default:throw Error(id)
 }
 save(id,w,d)
}
console.log(rows.join('\n'))


