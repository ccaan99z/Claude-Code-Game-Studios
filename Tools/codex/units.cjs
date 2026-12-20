const fs=require('fs'), base='Assets/Art/Codex/', dir=base+'Units/'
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
function save(id){
 let obj='',i=1
 for(let [m,tris] of Object.entries(faces)){
 obj+='usemtl '+m+'\n'
 for(let tri of tris){
 for(let [x,y,z] of tri)obj+='v '+[x,y,z].map(v=>+v.toFixed(5)).join(' ')+'\n'
 obj+='f '+[i,i+1,i+2].join(' ')+'\n';i+=3
 }}
 fs.writeFileSync(dir+id+'.obj',obj);faces={}
}
function done(id,label){save(id);if(count<300||count>1500)throw Error(id+count);rows.push('| '+id+' | '+label+' | '+count+' |');count=0}
for(let type of ['command','apc','tank','aa','builder','supply']){
 let tank=type==='tank',aa=type==='aa',cmd=type==='command',truck=type==='supply',build=type==='builder'
 let l=tank?6.6:truck?6.8:5.2,w=tank?3.4:2.8
 hull(A,[.48,w-.7,l-.7],[1.15,w,l],[1.5,w-.15,l-.48,-.12])
 both(s=>{
 let x=s*(w/2-.28)
 if(!truck){
 box(D,x,.55,0,.59,1.1,l-.38,.14)
 box(A,x,1.16,0,.68,.18,l-.25)
 }
 let wheels=truck?[-2.52,-1.33,2.12]:Array.from({length:5},(_,i)=>(i-2)*(l-1.5)/4)
 for(let z of wheels){
 let y=truck?.56:.52
 rod(D,[x-s*.27,y,z],[x+s*.33,y,z],truck?.56:.45)
 rod(S,[x+s*.33,y,z],[x+s*.38,y,z],.29,8,.23)
 }
 box(L,x,1.29,l/2-.06,.32,.16,.15)
 box(T,x,1.51,-1.45,.47,.12,1.25)
 })
 if(tank||aa){
 rod(D,[0,1.5,0],[0,1.73,0],1.07,12)
 hull(A,[1.7,2.6,3,-.24,.5],[2.32,2.32,2.55,-.35,.46],[2.54,1.76,2.2,-.4,.35])
 box(T,0,2.56,-1,1.66,.08,.56)
 rod(S,[-.47,2.54,-.14],[-.47,2.75,-.14],.36)
 box(G,.49,2.59,.25,.47,.21,.26)
 for(let x of aa?[-.45,.45]:[0]){
 let b=aa?[x,4.25,3.2]:[x,2.45,5.45]
 rod(D,[x,2.14,.5],b,aa?.12:.16,8,.1)
 rod(S,[x,2.14,.5],add(b,mul(sub([x,2.14,.5],b),.65)),.26)
 rod(D,b,add(b,[0,aa?.21:.02,.31]),.155)
 }
 if(aa)both(s=>box(A,s*1.09,2.6,0,.19,.92,1.8))
 for(let i=0;i<5;i++)box(D,0,1.52,-1.88-i*.21,1.65,.08,.1)
 }else if(build||truck){
 let z=truck?2.16:-.6
 box(A,0,1.83,z,2.25,.72,1.74,.16)
 box(G,0,2.52,z,2.16,.74,1.63,.2)
 box(T,0,2.94,z,2.33,.16,1.83,.18)
 both(s=>box(A,s*.94,2.52,z+.72,.15,.8,.15))
 if(truck){
 hull(S,[1.5,2.47,4.25,-.99],[2.68,2.47,4.25,-.99],[3.07,1.7,4.1,-.99])
 for(let i=0;i<4;i++)box(i===1?T:D,0,2.26,.58-i*1.05,2.5,1.68,.13)
 box(D,0,1.32,3.32,1.44,.48,.1)
 }else{
 both(s=>rod(Y,[s,1.52,.4],[s,.64,2.89],.17))
 hull(Y,[0,3.5,.56,3.1],[1.18,3.24,.42,2.83])
 box(D,0,.1,3.36,3.56,.2,.16)
 for(let i=-2;i<=2;i++)box(D,i*.54,1.17,2.85,.24,.07,.44)
 }
 }else{
 let h=cmd?2.93:2.14
 hull(A,[1.49,2.55,4.68,-.14],[h,2.24,cmd?3.83:4.05,-.35])
 box(T,0,h+.03,-.9,2.24,.08,.72)
 both(s=>{box(G,s*.52,h-.14,1.82-.1*Number(cmd),.75,.23,.18)
 box(S,s*1.21,1.68,-1.1,.25,.44,1.67)})
 rod(D,[0,h,.54],[0,h+.2,.54],.54)
 if(cmd){
 both(s=>rod(D,[s*.82,h,-1.6],[s*.82,h+1.45+s*.36,-1.6],.047,6,.021))
 rod(S,[0,h,-1.62],[0,h+.58,-1.62],.09)
 rod(A,[0,h+.6,-1.62],[0,h+.9,-1.97],.13,10,.57)
 }else{
 box(A,0,h+.37,.59,.67,.42,.58)
 rod(D,[0,h+.43,.76],[0,h+.55,2.54],.083)
 }
 }
 done('ground_'+type,({command:'M577',apc:'M113A2T',tank:'M60A3',aa:'M42A1',builder:'Dozer',supply:'M35'})[type])
}
for(let cargo of [false,true]){
 let id=cargo?'air_transport_helo':'air_attack_helo',w=cargo?2.84:1.64
 hull(A,[.52,w*.64,5.9,.92,.47],[1.22,w,7.7,1,.68],[2.28,w*.95,6.65,.85,.72],[2.96,w*.64,4.6,.38,.46])
 hull(G,[1.4,w*.86,2.7,3.35,.48],[1.9,w*.91,2.27,3.36,.44],[2.87,w*.64,1.7,2.16,.35])
 rod(A,[0,1.72,-2],[0,2.4,-7.78],.74,8,.2)
 hull(A,[1.93,.41,1.34,-7,.13],[4,.21,.88,-7.78,.08])
 box(T,0,2.51,-6.42,3.1,.14,.61,.06)
 rod(S,[0,2.86,-7.45],[.36,2.86,-7.45],.11)
 rod(D,[0,2.87,0],[0,3.81,0],.19)
 both(s=>{
 let x=s*w*.35
 rod(A,[x,2.72,-2.11],[x,2.72,1],.46)
 rod(D,[x,2.72,-2.48],[x,2.72,-2.1],.32)
 rod(D,[x,2.72,1],[x,2.72,1.09],.33)
 rod(D,[s*w*.6,.09,-2],[s*w*.6,.09,2.58],.09)
 rod(D,[s*w*.6,.09,2.58],[s*w*.6,.37,3],.09)
 for(let z of [-1.13,1.52])rod(S,[s*w*.6,.09,z],[x,1,z],.1)
 if(cargo){
 box(T,s*1.4,1.47,.22,.11,1.32,2.38)
 for(let z of [-1.39,-.41,.59,1.59])box(G,s*1.43,1.93,z,.12,.56,.78)
 }else{
 box(T,s*1.59,1.44,.31,2.26,.2,1.14,.09)
 for(let a of [1.47,2.34]){
 rod(S,[s*a,1.12,-.67],[s*a,1.12,1.55],.29)
 rod(D,[s*a,1.12,1.55],[s*a,1.12,1.62],.23)
 }}
 })
 if(!cargo){
 rod(D,[0,.71,3.68],[0,.71,5.42],.12)
 box(S,0,.72,3.76,.62,.61,.71,.14)}
 function rotor(tail){
 let r=tail?1.22:cargo?6.92:6.35,h=tail?.16:.34
 rod(S,[0,-.13,0],[0,.13,0],h)
 both(s=>{
 box(D,s*r/2,0,0,r,.075,h)
 box(Y,s*(r-.14),0,0,.21,.081,h+.01)
 if(cargo&&!tail){
 box(D,0,0,s*r/2,h,.075,r)
 box(Y,0,0,s*(r-.14),h+.01,.081,.21)
 }
 })
 if(tail)for(let tris of Object.values(faces))for(let tri of tris)for(let i=0;i<3;i++){let [x,y,z]=tri[i];tri[i]=[y,-x,z]}
 save(id+(tail?'_TailRotor':'_MainRotor'))
 }
 let body=faces;faces={};rotor(false);rotor(true);faces=body
 done(id,cargo?'Nakliye':'Saldırı')
}
console.log(rows)
fs.writeFileSync(base+'README.md','# Kara araçları ve helikopterler\n\nUnits altında dosya adı birim kimliğidir. Üçgen toplamına iki rotor da dahildir.\n\n| Birim | GDD rolü veya referansı | Üçgen |\n|---|---|---:|\n'+rows.join('\n')+'\n')
const guid=p=>require('crypto').createHash('sha256').update('AirRTS/'+p).digest('hex').slice(0,32)
const header='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
function meta(p,kind='DefaultImporter',extra='',folder=false){
 fs.writeFileSync(p+'.meta','fileFormatVersion: 2\nguid: '+guid(p)+'\n'+(folder?'folderAsset: yes\n':'')+kind+':\n'+extra+'  externalObjects: {}\n  userData: \n'.trimEnd()+'\n')
}
for(let p of [base.slice(0,-1),dir.slice(0,-1)])meta(p,'DefaultImporter','',true)
meta(base+'README.md','TextScriptImporter')
for(let [m,hex] of Object.entries({Armor:'677354',Graphite:'242D32',TeamColor:'28AFF1',Glass:'16495C',Steel:'899085',Amber:'E8A339',Lamp:'FFE2A3'})){
 let p=dir+m+'.mat', [r,g,b]=hex.match(/../g).map(x=>(parseInt(x,16)/255).toFixed(5))
 fs.writeFileSync(p,header+`--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_Name: ${m}
  m_Shader: {fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}
  m_CustomRenderQueue: -1
  m_EnableInstancingVariants: 1
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs: []
    m_Ints: []
    m_Floats:
    - _Smoothness: ${m===G?.84:.28}
    - _Metallic: ${m===S?.6:0}
    m_Colors:
    - _BaseColor: {r: ${r}, g: ${g}, b: ${b}, a: 1}
    - _Color: {r: ${r}, g: ${g}, b: ${b}, a: 1}
`)
 meta(p,'NativeFormatImporter','  mainObjectFileID: 2100000\n')
}
for(let row of rows){
 let id=row.split(' | ')[0].slice(2),yaml=header,next=100000,triangles=0,min=Infinity
 function object(name,parent,pos,children=[],mesh,mat){
 let i=next;next+=10
 let ids=children.map(f=>f(i+1))
 let [x,y,z]=pos
 yaml+=`--- !u!1 &${i}
GameObject:
  m_ObjectHideFlags: 0
  serializedVersion: 6
  m_Component:
  - component: {fileID: ${i+1}}
${mesh?'  - component: {fileID: '+(i+2)+'}\n  - component: {fileID: '+(i+3)+'}\n':''}  m_Layer: 0
  m_Name: ${name}
  m_TagString: Untagged
  m_IsActive: 1
--- !u!4 &${i+1}
Transform:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: ${i}}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: ${x}, y: ${y}, z: ${z}}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children:${ids.length?'\n'+ids.map(j=>'  - {fileID: '+j+'}').join('\n'):' []'}
  m_Father: {fileID: ${parent}}
`
 if(mesh)yaml+=`--- !u!33 &${i+2}
MeshFilter:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: ${i}}
  m_Mesh: {fileID: 4300000, guid: ${guid(mesh)}, type: 3}
--- !u!23 &${i+3}
MeshRenderer:
  m_ObjectHideFlags: 0
  m_GameObject: {fileID: ${i}}
  m_Enabled: 1
  m_CastShadows: 1
  m_ReceiveShadows: 1
  m_RenderingLayerMask: 1
  m_Materials:
  - {fileID: 2100000, guid: ${guid(dir+mat+'.mat')}, type: 2}
  m_LightProbeUsage: 1
  m_ReflectionProbeUsage: 1
`
 return i+1
 }
 let zero=[0,0,0]
 function part(name,pos){
 let prefix=dir+id+(name==='Body'?'':'_'+name)
 let parts=fs.readFileSync(prefix+'.obj','utf8').split('usemtl ').slice(1).map((block,k)=>{
 let [mat,...lines]=block.trim().split('\n'),n=0
 let p=prefix+(k?'_'+mat:'')+'.obj'
 let obj=lines.map(line=>{
 if(line.startsWith('v ')){n++;min=Math.min(min,pos[1]+Number(line.split(' ')[2]));return line}
 triangles++;return 'f '+[n-2,n-1,n].join(' ')
 }).join('\n')
 fs.writeFileSync(p,'o '+mat+'\ns off\n'+obj+'\n')
 meta(p,'ModelImporter',`  serializedVersion: 22200
  internalIDToNameTable:
  - first:
      43: 4300000
    second: ${mat}
  materials:
    materialImportMode: 0
  meshes:
    globalScale: 1
    useFileUnits: 0
    useFileScale: 0
    fileIdsGeneration: 0
    importPhysicalCameras: 0
    addColliders: 0
    weldVertices: 0
  tangentSpace:
    normalSmoothAngle: 0
    normalImportMode: 1
    tangentImportMode: 0
  animationType: 0
  importAnimation: 0
`)
 return parent=>object(mat,parent,zero,[],p,mat)
 })
 return parent=>object(name,parent,pos,parts)
 }
 let parts=[part('Body',zero)]
 if(id.startsWith('air'))parts.push(part('MainRotor',[0,3.81,0]),part('TailRotor',[.36,2.86,-7.45]))
 object(id,0,zero,parts)
 if(min!==0||triangles!==Number(row.split('|')[3])||!yaml.includes('m_Name: TeamColor'))throw Error(id)
 let path=dir+id+'.prefab'
 fs.writeFileSync(path,yaml);meta(path,'PrefabImporter')
}

fs.appendFileSync(base+'README.md',`
## Kullanım

Units içindeki birim kimliğiyle adlandırılmış prefabı kullanın. 1 birim 1 metre, ileri yön +Z, yukarı yön +Y. Kök pivot zeminde, taşıyıcı gövdenin merkezindedir. Namlu ve kuyruk gibi çıkıntılar merkezi değiştirmez.

Her renk grubu ayrı bir OBJ parçasıdır. Ek içermeyen OBJ o grubun ilk parçasıdır. Body/TeamColor altındaki MeshRenderer'ın ilk materyalini değiştirerek takım rengini atayın. Materyaller URP/Lit kullanır. MainRotor yerel Y, TailRotor yerel X ekseninde döner. Hareket kodu dahil değildir.

Proje kökünde \`node Tools/codex/units.cjs\` dosyaları yeniden üretir ve elle yapılan değişikliklerin üzerine yazar.

Unity batch çalıştırılamadığı için prefab ve meta dosyaları betikle yazıldı. GUID eşleşmeleri, geometri ve üçgen sayıları dosya düzeyinde kontrol edildi. Unity içe aktarımı, özellikle OBJ mesh fileID 4300000 bağlantıları ve sahnedeki görünüm doğrulanamadı.
`)
const files=fs.readdirSync(dir),refs=new Set()
for(const f of files.filter(f=>f.endsWith('.meta'))){
 const g=fs.readFileSync(dir+f,'utf8').match(/guid: (\w+)/)[1]
 if(refs.has(g)||!fs.existsSync(dir+f.slice(0,-5)))throw Error(f)
 refs.add(g)
}
for(const f of files.filter(f=>f.endsWith('.prefab'))){
 const data=fs.readFileSync(dir+f,'utf8')
 for(const [,g] of data.matchAll(/guid: (\w+)/g))if(!refs.has(g))throw Error(g)
 for(const [,i] of data.matchAll(/fileID: (\d+)}/g))if(i!=='0'&&!data.includes('&'+i+'\n'))throw Error(i)
}
console.log('Verified assets:',refs.size)
