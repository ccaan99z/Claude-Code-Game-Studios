using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using AirRTS.Core;
using AirRTS.CameraSystem;
using AirRTS.World;
using AirRTS.Data;
using AirRTS.Buildings;
using AirRTS.Orders;
using O=UnityEngine.Object;

[InitializeOnLoad]
public static class AB05 {
 const string Dir="Assets/AirWarfareDemo/Map01_v03/", Path05=Dir+"Airbase_v05.unity";
 static string folder;
 static AB05(){
  EditorApplication.playModeStateChanged+=state=>{
   if(!SessionState.GetBool("AB05check",false))return;
   if(state==PlayModeStateChange.EnteredPlayMode){frames=0;EditorApplication.update+=Test;}
   if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool("AB05check",false);EditorApplication.Exit(result);}
  };
 }
 static T Save<T>(T o,string name) where T:O{
  AssetDatabase.CreateAsset(o,folder+"/"+name+".asset");return o;
 }
 static T Read<T>(Component c,string field) where T:O => (T)new SerializedObject(c).FindProperty(field).objectReferenceValue;
 static void Check(bool ok,string msg){if(!ok)throw new System.Exception(msg);}
 static void Log(string msg)=>Debug.Log("AB05: "+msg);
 public static void Run(){
  try{
   if(!File.Exists(Path05)) Build();
   EditorSceneManager.OpenScene(Path05);
   SessionState.SetBool("AB05check",true);EditorApplication.EnterPlaymode();
  }catch(System.Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
 static void Build(){
  folder=AssetDatabase.GenerateUniqueAssetPath(Dir+"Gameplay05");
  AssetDatabase.CreateFolder(Dir.TrimEnd('/'),System.IO.Path.GetFileName(folder));
  var scene=EditorSceneManager.OpenScene(Dir+"Airbase_v04.unity");
  var t=Terrain.activeTerrain;
  var river=GameObject.Find("River | 85.25 m");
  var demo=GameObject.Find("Airbase | Demo 0.1");
  O.DestroyImmediate(GameObject.Find("Tactical camera"));
  var sandbox=EditorSceneManager.OpenScene("Assets/_AirRTS/Scenes/Sandbox_8km.unity",OpenSceneMode.Additive);
  foreach(var go in sandbox.GetRootGameObjects()){
   if(new[]{"SandboxBootstrap","GameSession","GameAudio","RTS Camera","AstraVisuals","StrategicLayer"}.Contains(go.name))
    SceneManager.MoveGameObjectToScene(go,scene);
  }
  EditorSceneManager.CloseScene(sandbox,true);
  var session=O.FindFirstObjectByType<GameSession>();
  var boot=session.Bootstrap;
  var controller=boot.CameraController;
  var view=boot.StrategicView;
  var layer=scene.GetRootGameObjects().First(g=>g.name=="StrategicLayer");
  var provider=session.GetComponent<PrefabBuildingVisualProvider>();
  var entries=provider.Entries.ToList();
  foreach(var pair in new[]{("command_center","B01 | Bina + platform"),("control_tower","B05 | Bina + platform"),("hangar","H01 | +0"),("runway","B03 Runway v04")}){
   var model=O.Instantiate(GameObject.Find(pair.Item2));
   var root=new GameObject(pair.Item1);
   model.transform.SetParent(root.transform,true);
   model.transform.position=Vector3.zero;
   var rs=model.GetComponentsInChildren<Renderer>();
   var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
   if(pair.Item1=="runway" && bounds.size.x>bounds.size.z) root.transform.Rotate(0,90,0);
   model.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
   if(root.transform.rotation!=Quaternion.identity){model.transform.SetParent(null,true);root.transform.rotation=Quaternion.identity;model.transform.SetParent(root.transform,true);}
   var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+"/"+pair.Item1+".prefab");
   Check(prefab!=null,"prefab "+pair.Item1);
   entries.RemoveAll(e=>e.buildingId==pair.Item1);
   entries.Add(new PrefabBuildingVisualProvider.Entry{buildingId=pair.Item1,prefab=prefab});
   Log(pair.Item1+" "+bounds.size);O.DestroyImmediate(root);
  }
  provider.Configure(entries);
  O.DestroyImmediate(demo);
  t.transform.position=Vector3.zero;river.transform.position+=new Vector3(2500,0,2500);
  var data=Save(O.Instantiate(t.terrainData),"Valley05");
  t.terrainData=data;t.GetComponent<TerrainCollider>().terrainData=data;
  var map=Save(O.Instantiate(boot.Map),"Map05");
  map.dedicatedAircraftBays=true;map.mapSizeMeters=5000;map.tilesPerSide=1;map.maxTerrainHeight=data.size.y;
  map.heightmapResolutionPerTile=data.heightmapResolution;map.alphamapResolutionPerTile=data.alphamapResolution;
  map.waterLevel=85.25f;map.startAreaA=new Vector2(1400,1450);
  map.fordAlongOffsets=new[]{0f};map.riverMeanderAmplitude=0;map.riverWidth=780;map.riverBankWidth=20;
  int n=data.heightmapResolution;
  var h=data.GetHeights(0,0,n,n);
  float step=5000f/(n-1);
  // Level both airfields on the scene-specific terrain. Keep the river visible around the crossing.
  for(int side=0;side<2;side++){
   var home=map.GetStartArea(side);
   float grade=Mathf.Max(96,data.GetInterpolatedHeight(home.x/5000,home.y/5000));
   Log("home "+home+" grade "+grade);
   for(int j=0;j<n;j++)for(int i=0;i<n;i++){
    float r=Vector2.Distance(new Vector2(i*step,j*step),home);
    if(r<640)h[j,i]=Mathf.Lerp(grade/2500,h[j,i],Mathf.SmoothStep(0,1,(r-490)/150));
   }
  }
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   float x=i*step,z=j*step;
   float distance=Mathf.Abs(x-z)*.707107f;
   if(distance<55 && x>1350 && x<3650)
    h[j,i]=Mathf.Max(h[j,i],Mathf.Lerp(87,82,Mathf.InverseLerp(32,55,distance))/2500);
  }
  data.SetHeights(0,0,h);EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
  var tiles=new[]{t};var query=TerrainQuery.FromTerrains(tiles,map);
  var sectors=Save(O.Instantiate(Read<SectorMap>(session,"_sectorMap")),"Sectors05");
  foreach(var sec in sectors.sectors){
   var pos=sec.home>=0 ? map.GetStartArea(sec.home)+new Vector2(0,sec.home==0?226:-226) : sec.point*.625f;
   if(sec.id=="mine0")pos=new Vector2(850,1750); if(sec.id=="mine1")pos=new Vector2(4150,3250);
   for(int radius=0;radius<=1200;radius+=20){
    bool found=false;
    for(int k=0;k<32;k++){
     var candidate=pos+radius*new Vector2(Mathf.Cos(k*.19635f),Mathf.Sin(k*.19635f));
     if(candidate.x<180||candidate.y<180||candidate.x>4820||candidate.y>4820)continue;
     if(query.GetHeight(candidate.x,candidate.y)<88)continue;
     sec.point=candidate;found=true;break;
    }
    if(found)break;
   }
   Log(sec.id+" "+sec.point);
  }
  session.ConfigureSectors(sectors);
  foreach(var asset in new O[]{map,sectors}){EditorUtility.SetDirty(asset);AssetDatabase.SaveAssetIfDirty(asset);}
  var style=new TopographyStyle();
  var tex=Save(StrategicTopography.BakeTexture(query.Field,map.waterLevel,style),"Contours");
  var topo=layer.transform.Find("Topography");
  topo.GetComponent<MeshFilter>().sharedMesh=Save(StrategicTopography.BuildMesh(query.Field,style.meshResolution),"Surface");
  var renderer=topo.GetComponent<MeshRenderer>();
  var mat=new Material(renderer.sharedMaterial);mat.SetTexture("_BaseMap",tex);renderer.sharedMaterial=Save(mat,"Strategic");
  for(int f=0;f<2;f++){
   var pos=map.GetStartArea(f);
   layer.transform.Find(f==0?"BaseSymbol_A":"BaseSymbol_B").position=new Vector3(pos.x,query.GetHeight(pos.x,pos.y)+12,pos.y);
  }
  view.Configure(tiles,new[]{river},new[]{layer});
  boot.Configure(map,Read<CameraSettings>(boot,"_cameraSettings"),tiles,controller,view);
  controller.gameObject.AddComponent<AirbaseShadowRange>();
  var cfg=new SerializedObject(controller);cfg.FindProperty("_height").floatValue=610;cfg.ApplyModifiedPropertiesWithoutUndo();
  var camera=controller.GetComponent<Camera>();camera.farClipPlane=16000;
  controller.transform.position=new Vector3(1030,query.GetHeight(1400,1450)+400,1080);
  controller.transform.LookAt(new Vector3(1400,query.GetHeight(1400,1450),1450));
  Check(EditorSceneManager.SaveScene(scene,Path05,true),"save");
  Log("saved");
 }
 static int frames,result=1;
 static void Test(){
  if(++frames<35)return;
  if(frames==35 && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
   var c=Camera.main;
   var rt=RenderTexture.GetTemporary(1024,576,24);
   var old=c.targetTexture;var active=RenderTexture.active;
   c.targetTexture=rt;c.Render();RenderTexture.active=rt;
   var photo=new Texture2D(1024,576,TextureFormat.RGB24,false);
   photo.ReadPixels(new Rect(0,0,1024,576),0,0);photo.Apply();
   File.WriteAllBytes("Library/AB05Preview.png",photo.EncodeToPNG());
   c.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);O.Destroy(photo);
  }
  if(frames<65)return;
  EditorApplication.update-=Test;
  try{
   var g=O.FindFirstObjectByType<GameSession>();var sim=g.Sim;var boot=g.Bootstrap;
   Log($"units {sim.Units.Count} buildings {sim.Buildings.Count} sectors {sim.Sectors.Count} map {sim.Terrain.MapSize}");
   Check(sim.Units.Count==30 && sim.Sectors.Count==12 && sim.Terrain.MapSize==5000,"setup");
   Check(Camera.allCamerasCount==1,"camera");
   Check(sim.Sectors.All(sec=>sim.Terrain.GetHeight(sec.Def.point.x,sec.Def.point.y)>85.25f),"wet sector");
   foreach(var f in new[]{0,1}){
    var hq=sim.Headquarters(f);
    var unit=sim.Units.First(u=>u.Faction==f && u.Def.canBuild);
    var start=unit.Flat;
    Check(sim.Execute(GameCommand.Produce(f,hq.Id,unit.Def)).Ok,"production");
    Check(sim.Execute(GameCommand.Move(f,new[]{unit.Id},new Vector3(start.x+50,0,start.y))).Ok,"move");
    for(int i=0;i<25;i++)sim.Tick();
    Check(Vector2.Distance(start,unit.Flat)>0.1f,"movement");
   }
   var probe=sim.Units.First(u=>u.Faction==0 && u.Def.canBuild);
   Check(sim.MoveUnit(probe,boot.Map.GetStartArea(1)),"crossing");
   Check(g.BuildingViews.Count()==sim.Buildings.Count && g.Views.Count()==sim.Units.Count,"visuals");
   Log("crossing order and visuals PASS");
   var cam=boot.CameraController;cam.SetHeightImmediate(4200);
   Check(boot.StrategicView.ShowingStrategic,"strategic");
   cam.SetHeightImmediate(400);Check(!boot.StrategicView.ShowingStrategic,"normal");
   Log("PLAY PASS");result=0;
  }catch(System.Exception e){Debug.LogException(e);}
  EditorApplication.ExitPlaymode();
 }
}
