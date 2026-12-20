using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace Astra {
public sealed partial class AstraDemo : MonoBehaviour {
    public static readonly string[] Types={"Sahin","Pars","Kuzgun","Akrep"};
    public static readonly string[] Roles={"AVCI","ÇOK AMAÇLI","BOMBARDIMAN","TANKSAVAR"};
    public class Flight {
        public Transform model;
        public int type,ammo;
        public float fuel=1;
        public bool hostile;
    }
    readonly List<Flight> fleet=new List<Flight>();
    readonly List<Object> owned=new List<Object>();
    Camera cam;
    Light sun;
    Material sky;
    RenderTexture map;
    Flight active;
    bool evening,strategic;
    float distance=180;
    int next;
    T Keep<T>(T obj) where T:Object {owned.Add(obj);return obj;}
    Material Look(string id)=>Keep(new Material(Resources.Load<Shader>("Astra/"+id)));
    GameObject Node(string id){
        var go=new GameObject(id);
        go.transform.SetParent(transform,false);
        return go;
    }
    static float Channel(float z)=>420*Mathf.Sin(z*.0014f)+130*Mathf.Sin(z*.0032f);
    static float Height(float x,float z){
        float d=Mathf.Abs(x-Channel(z));
        float n=0;
        for(int k=1;k<=16;k*=2)
            n+=((Mathf.PerlinNoise(13+x*k/1250,21+z*k/1250)+Mathf.PerlinNoise(13-x*k/1250,21-z*k/1250))*.5f-.42f)/k;
        float ridge=Mathf.Clamp01((Mathf.Abs(z)-1100)/2200);
        float high=55+ridge*450+Mathf.Max(0,n)*(310+ridge*620);
        return Mathf.Lerp(-12,high,Mathf.Clamp01((d-65)/(high*.85f+42)));
    }
    void Ground(){
        const int N=513;
        var mesh=Keep(new Mesh{name="Astra valley",indexFormat=IndexFormat.UInt32});
        var v=new Vector3[N*N];var tri=new int[(N-1)*(N-1)*6];
        int p=0;
        for(int j=0;j<N;j++) for(int i=0;i<N;i++){
            float x=i*15.625f-4000,z=j*15.625f-4000;
            int a=j*N+i;
            v[a]=new Vector3(x,Height(x,z),z);
            if(i==N-1||j==N-1)continue;
            tri[p++]=a;tri[p++]=a+N;tri[p++]=a+1;
            tri[p++]=a+1;tri[p++]=a+N;tri[p++]=a+N+1;
        }
        mesh.vertices=v;mesh.triangles=tri;mesh.RecalculateNormals();
        var land=Node("8 km valley");
        land.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mat=Look("Land");mat.mainTexture=Resources.Load<Texture2D>("Astra/Atlas");
        land.AddComponent<MeshRenderer>().sharedMaterial=mat;
        var water=GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name="River";water.transform.SetParent(transform,false);
        water.transform.localScale=new Vector3(800,1,800);
        Destroy(water.GetComponent<Collider>());
        water.GetComponent<Renderer>().sharedMaterial=Look("River");
    }
    void Lighting(bool dusk){
        evening=dusk;
        sun.transform.rotation=Quaternion.Euler(dusk?12:52,dusk?210:145,0);
        sun.color=dusk?new Color(1,.58f,.32f):new Color(1,.96f,.87f);
        sun.intensity=dusk?1.05f:1.45f;
        sky.SetFloat("_Dusk",dusk?1:0);
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=dusk?new Color(.36f,.38f,.52f):new Color(.62f,.7f,.8f);
        RenderSettings.fogColor=dusk?new Color(.74f,.49f,.4f):new Color(.64f,.78f,.85f);
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=380;
        RenderSettings.fogEndDistance=dusk?5400:7400;
        RenderSettings.fog=!strategic;
    }
    /// <summary>Aircraft spawned so far (read-only view for tools and tests).</summary>
    public IReadOnlyList<Flight> Fleet=>fleet;
    void Start(){
        foreach(var id in Types)if(!Resources.Load<GameObject>("Astra/"+id)){
            Debug.LogError("[Astra] Prefab Resources/Astra/"+id+" missing. Run Tools > Astra > Create Visual Demo first.");
            enabled=false;return;
        }
        sky=Look("Sky");RenderSettings.skybox=sky;
        sun=Node("Sun").AddComponent<Light>();sun.type=LightType.Directional;RenderSettings.sun=sun;
        Lighting(false); Ground();
        cam=Node("RTS").AddComponent<Camera>();cam.tag="MainCamera";
        cam.nearClipPlane=1;cam.farClipPlane=18000;cam.fieldOfView=46;
        cam.allowHDR=true;cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        map=Keep(new RenderTexture(512,512,24));
        var mini=Node("Minimap").AddComponent<Camera>();
        mini.targetTexture=map;mini.orthographic=true;mini.orthographicSize=4000;
        mini.aspect=1;mini.farClipPlane=14000;
        mini.transform.SetPositionAndRotation(Vector3.up*8500,Quaternion.Euler(90,0,0));
        mini.depth=-10;
        // Minimap uses the fog-free view via the orthographic shader path.
        Spawn(0,new Vector3(-510,480,-220),false);
        Spawn(1,new Vector3(-430,470,-135),false);
        Spawn(2,new Vector3(-645,490,-125),false);
        Spawn(3,new Vector3(-580,455,-265),false);
        Spawn(1,new Vector3(1650,560,750),true);
        Spawn(0,new Vector3(1810,560,630),true);
        fleet[0].fuel=.82f; fleet[1].fuel=.67f; fleet[2].ammo=4;
        active=fleet[0];View();
    }
    public Flight Spawn(int type,Vector3 pos,bool hostile){
        var go=Instantiate(Resources.Load<GameObject>("Astra/"+Types[type]),pos,Quaternion.Euler(0,hostile?225:45,0),transform);
        var f=new Flight{model=go.transform,type=type,ammo=8-type,hostile=hostile};
        fleet.Add(f);return f;
    }
    void View(){
        cam.orthographic=strategic;
        RenderSettings.fog=!strategic;
        if(strategic){
            cam.orthographicSize=4400*Mathf.Max(1,1.55f/cam.aspect);
            cam.transform.SetPositionAndRotation(Vector3.up*8500,Quaternion.Euler(90,0,0));
        }else{
            Quaternion q=Quaternion.Euler(24,15,0);
            cam.transform.SetPositionAndRotation(active.model.position-q*Vector3.forward*distance,q);
        }
    }
    void LateUpdate(){View();}
    void OnDestroy(){
        if(RenderSettings.skybox==sky)RenderSettings.skybox=null;
        foreach(var o in owned)if(o)Destroy(o);
    }
}
}
