using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Map01ImportV03
{
    const string A="Assets/AirWarfareDemo/Map01_v03/";
    const string W=@"C:/Projects/AI-Workspace/Air_Warfare_RTS/";
    const string Src=W+"04_Unity_Exports/MAP01_v03/";
    const string Map=W+"05_References/MAP01_v03/Build/001/";
    const int N=1025;
    const float step=5000f/1024, baseX=-590,baseZ=-70;

    static void Require(bool pass,string msg){if(!pass)throw new Exception(msg);}
    static T Asset<T>(T item,string path) where T:Object{
        AssetDatabase.CreateAsset(item,A+path+".asset");return item;
    }
    static Texture2D Tex(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(A+name);
    static Material Lit(string name,Color color,string tex=null){
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.16f);
        if(tex!=null)m.SetTexture("_BaseMap",Tex(tex));
        if(name.Contains("Diamond")){
            m.SetFloat("_Cull",0);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.30f);
            m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;m.SetOverrideTag("RenderType","TransparentCutout");
        }
        if(name.Contains("Glass")||name.Contains("Glazing"))m.SetFloat("_Smoothness",.7f);
        if(name=="River"){m.SetFloat("_Smoothness",.52f);m.SetFloat("_Cull",0);}
        AssetDatabase.CreateAsset(m,A+"Materials/"+name.Replace("|","-")+".mat");return m;
    }
    static float[,] Raw(string name){
        var bytes=File.ReadAllBytes(Map+name+".raw");Require(bytes.Length==N*N*2,"Bad RAW "+name);
        var v=new float[N,N];
        for(int i=0;i<N*N;i++)v[1024-i/N,i%N]=BitConverter.ToUInt16(bytes,i*2)/65535f;
        return v;
    }
    static TerrainLayer Layer(string name,string file,Color tint,float size){
        var l=new TerrainLayer{diffuseTexture=Tex(file),tileSize=Vector2.one*size,diffuseRemapMax=tint,smoothness=0};
        AssetDatabase.CreateAsset(l,A+name+".terrainlayer");return l;
    }
    static float Landscape(){
        var h=Raw("Snow_Out");var water=Raw("River_Out");var snow=Raw("Snow_Snow");
        var d=new TerrainData{heightmapResolution=N,size=new Vector3(5000,2500,5000),alphamapResolution=1024};
        double mean=0;int count=0;
        for(int j=0;j<N;j++)for(int i=0;i<N;i++)
            if(Mathf.Abs(i*step-2500-baseX)<135&&Mathf.Abs(j*step-2500-baseZ)<200){mean+=h[j,i];count++;}
        float flat=(float)(mean/count);
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            float dx=Mathf.Max(0,Mathf.Abs(i*step-2500-baseX)-131);
            float dz=Mathf.Max(0,Mathf.Abs(j*step-2500-baseZ)-202);
            float f=Mathf.SmoothStep(0,1,Mathf.Sqrt(dx*dx+dz*dz)/76);
            if(f<1){Require(water[j,i]==0,"grading touches river");h[j,i]=Mathf.Lerp(flat,h[j,i],f);}
        }
        d.SetHeights(0,0,h);
        float grade=d.GetHeight(391,498)+.045f;
        Asset(d,"Valley");
        var t=Terrain.CreateTerrainGameObject(d).GetComponent<Terrain>();t.name="MAP01 | Snow Valley 5 km";
        t.transform.position=new Vector3(-2500,0,-2500);t.heightmapPixelError=2;t.drawInstanced=true;
        var tm=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
        AssetDatabase.CreateAsset(tm,A+"Materials/Valley.mat");t.materialTemplate=tm;
        d.terrainLayers=new[]{Layer("Snow02","snow_02_diff_2k.jpg",Color.white,17),
            Layer("Snow01","snow_01_diff_2k.jpg",new Color(.82f,.86f,.91f,1),9),
            Layer("Rock","snow_01_diff_2k.jpg",new Color(.19f,.18f,.17f,1),23)};
        var weights=new float[1024,1024,3];
        for(int j=0;j<1024;j++)for(int i=0;i<1024;i++){
            float mix=Mathf.PerlinNoise(i*.040f,j*.040f);
            float rock=Mathf.Clamp01((1-snow[j,i])*.81f+water[j,i]*.19f);
            weights[j,i,0]=(1-mix)*(1-rock);weights[j,i,1]=mix*(1-rock);weights[j,i,2]=rock;
        }
        d.SetAlphamaps(0,0,weights);
        var v=new List<Vector3>();var tri=new List<int>();
        for(int j=0;j<N;j++){
            int a=0,b=N-1;while(a<N&&water[j,a]<.5f)a++;while(b>=0&&water[j,b]<.5f)b--;
            Require(a<b,"river mask");
            for(int k=Mathf.Clamp((a+b)/2,0,1024);k>0&&h[j,k]*2500<85.4f;k--)a=Math.Min(k,a);
            for(int k=(a+b)/2;k<N&&h[j,k]*2500<85.4f;k++)b=Math.Max(k,b);
            v.Add(new Vector3((a-2)*step-2500,85.25f,j*step-2500));v.Add(new Vector3((b+2)*step-2500,85.25f,j*step-2500));
            int q=j*2;if(j>0)tri.AddRange(new[]{q-2,q,q-1,q-1,q,q+1});
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
        var river=new GameObject("River | 85.25 m");river.AddComponent<MeshFilter>().sharedMesh=Asset(mesh,"River");
        river.AddComponent<MeshRenderer>().sharedMaterial=Lit("River",new Color(.20f,.37f,.45f));
        Debug.Log("MAP01 grade "+grade+" and river rows "+N);
        return grade;
    }
    static Vector3 Point(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static string Label(BinaryReader r)=>System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    static void Airfield(float grade){
        var root=new GameObject("Airbase | Demo 0.1");root.transform.position=new Vector3(baseX-90,grade,baseZ);
        using var r=new BinaryReader(File.OpenRead(Src+"base.bin"));
        var materials=new Material[r.ReadInt32()];
        for(int i=0;i<materials.Length;i++){
            var label=Label(r);var rgb=Point(r);var col=new Color(rgb.x,rgb.y,rgb.z).gamma;
            string tex=label.EndsWith("_Surface")?label.Substring(0,3)+"_Palette.png":label.Contains("Diamond")?"ENV03_Diamond.png":null;
            if(label.Contains("Snow 02")||label.StartsWith("Kar")){tex="snow_02_diff_2k.jpg";col=Color.white;}
            materials[i]=Lit(label,col,tex);
        }
        int groups=r.ReadInt32();var cached=new Dictionary<string,Mesh>();
        for(int i=0;i<groups;i++){
            var name=Label(r);var pos=Point(r);int k=r.ReadInt32();
            var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.localPosition=pos;
            var mats=new Material[k];var verts=new List<Vector3>();var ns=new List<Vector3>();var uvs=new List<Vector2>();
            var idx=new List<int[]>();
            for(int j=0;j<k;j++){
                int mi=r.ReadInt32(),num=r.ReadInt32();mats[j]=materials[mi];var tr=new int[num];
                for(int l=0;l<num;l++){
                    var p=Point(r);var normal=Point(r);var uv=new Vector2(r.ReadSingle(),r.ReadSingle());
                    if(mats[j].name.Contains("Snow 02")||mats[j].name.StartsWith("Kar"))uv=new Vector2(p.x+pos.x,p.z+pos.z)/17f;
                    tr[l]=verts.Count;verts.Add(p);ns.Add(normal);uvs.Add(uv);
                }
                idx.Add(tr);
            }
            string key=name.StartsWith("H01")?"Hangar":name.StartsWith("ENV03_")?name.Split('.')[0]:name;
            if(!cached.TryGetValue(key,out var mesh)){
                mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(verts);mesh.SetNormals(ns);mesh.SetUVs(0,uvs);
                mesh.subMeshCount=k;for(int j=0;j<k;j++)mesh.SetTriangles(idx[j],j,false);
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                cached[key]=Asset(mesh,"Meshes/Part"+i.ToString("D2"));
            }
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=mats;
            if(name.StartsWith("ENV03_Light")){
                var led=new GameObject("LED");led.transform.SetParent(go.transform,false);led.transform.localPosition=new Vector3(0,6.4f,-1.08f);
                var l=led.AddComponent<Light>();l.type=LightType.Spot;l.range=14;l.spotAngle=100;l.intensity=3;l.transform.rotation=Quaternion.Euler(90,0,0);l.color=new Color(1,.92f,.75f);
            }
        }
        Require(r.BaseStream.Position==r.BaseStream.Length&&groups==49,"Incomplete mesh file");
    }
    const string FileName=A+"Airbase_v01.unity";

    static void SetView(Camera c,Vector3 focus,Vector3 offset,float width){
        c.orthographic=true;c.orthographicSize=width*9/32;
        c.transform.position=focus+offset;c.transform.LookAt(focus);
        c.nearClipPlane=1;c.farClipPlane=9000;c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color(.69f,.77f,.85f);
    }
    public static void Build(){
        Require(!File.Exists(FileName),"Existing scene protected");
        Require(GraphicsSettings.currentRenderPipeline!=null,"URP required");
        Debug.Log("MAP01 pipeline "+GraphicsSettings.currentRenderPipeline);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        float grade=Landscape();Airfield(grade);
        var sun=new GameObject("Winter sun").AddComponent<Light>();sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(34,-38,0);sun.color=new Color(1,.945f,.87f);sun.intensity=1.32f;sun.shadows=LightShadows.Soft;
        RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.66f,.72f,.81f);
        var cam=new GameObject("Tactical camera").AddComponent<Camera>();cam.tag="MainCamera";
        var center=new Vector3(baseX,grade,baseZ);
        SetView(cam,center,new Vector3(56,343,-205),680);
        Require(EditorSceneManager.SaveScene(scene,FileName),"Scene save");AssetDatabase.SaveAssets();
        Check();
    }
    static void Render(Camera c,string key,Vector3 focus,Vector3 offset,float width){
        SetView(c,focus,offset,width);
        var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);
        c.targetTexture=rt;c.Render();RenderTexture.active=rt;
        var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);t.Apply();
        File.WriteAllBytes(Src+key+".png",t.EncodeToPNG());
        RenderTexture.active=null;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(t);
    }
    public static void Show(){
        EditorSceneManager.OpenScene(FileName);
        EditorApplication.delayCall+=()=>{
            var view=SceneView.lastActiveSceneView;
            var cam=Camera.main;
            if(view!=null && cam!=null){
                var focus=GameObject.Find("Airbase | Demo 0.1").transform.position+Vector3.right*90;
                view.pivot=focus;view.rotation=cam.transform.rotation;view.size=380f;view.orthographic=true;
                view.Repaint();
            }
            Debug.Log("MAP01 visible: "+SceneManager.GetActiveScene().path);
        };
    }
    public static void ValidateFromCommandLine(){
        EditorSceneManager.OpenScene(FileName);
        VerifyDemo();
    }
    static Texture2D Powder(){
        var tex=Tex("PowderWhite.asset");
        if(tex)return tex;
        tex=new Texture2D(8,8,TextureFormat.RGB24,false);
        tex.SetPixels(Enumerable.Repeat(Color.white,64).ToArray());tex.Apply();
        return Asset(tex,"PowderWhite");
    }
    [MenuItem("AirRTS/MAP01/Verify demo and render views")]
    public static void VerifyDemo(){
        if(SceneManager.GetActiveScene().path!=FileName||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Open the saved Airbase_v01 scene alone first.");
        var powder=AssetDatabase.LoadAssetAtPath<TerrainLayer>(A+"Powder.terrainlayer");
        if(!powder.diffuseTexture){
            powder.diffuseTexture=Powder();EditorUtility.SetDirty(powder);
            AssetDatabase.SaveAssets();AssetDatabase.ImportAsset(A+"Powder.terrainlayer",ImportAssetOptions.ForceUpdate);
        }
        try{Check();}finally{Show();}
    }
    public static void Finish(){
        EditorSceneManager.OpenScene(FileName);
        var c=Camera.main;
        if(!c.GetComponent<AirbaseShadowRange>())c.gameObject.AddComponent<AirbaseShadowRange>();
        var d=Terrain.activeTerrain.terrainData;
        var layers=d.terrainLayers;
        layers[0].tileSize=new Vector2(37,37);layers[1].tileSize=new Vector2(19,19);
        foreach(var layer in layers)EditorUtility.SetDirty(layer);
        var bright=new TerrainLayer{diffuseTexture=Powder(),tileSize=Vector2.one*100,diffuseRemapMax=new Color(.67f,.74f,.81f,1),smoothness=0};
        AssetDatabase.CreateAsset(bright,A+"Powder.terrainlayer");
        d.terrainLayers=new[]{layers[0],layers[1],layers[2],bright};
        var snow=Raw("Snow_Snow");var water=Raw("River_Out");
        var weights=new float[1024,1024,4];
        for(int j=0;j<1024;j++)for(int i=0;i<1024;i++){
            float mix=Mathf.PerlinNoise(i*.049f,j*.049f);
            float powder=.28f+.48f*Mathf.PerlinNoise(i*.023f+2,j*.023f+9);
            float rock=Mathf.Clamp01((1-snow[j,i])*.86f+water[j,i]*.14f);
            weights[j,i,0]=(1-mix)*(1-rock)*(1-powder);weights[j,i,1]=mix*(1-rock)*(1-powder);
            weights[j,i,2]=rock;weights[j,i,3]=powder*(1-rock);
        }
        d.SetAlphamaps(0,0,weights);EditorUtility.SetDirty(d);
        var root=GameObject.Find("Airbase | Demo 0.1").transform;
        SetView(c,root.position+new Vector3(90,0,0),new Vector3(56,343,-205),680);
        var scene=SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene),"Save demo");
        AssetDatabase.SaveAssets();Check();
    }
    public static void Check(){
        EditorSceneManager.OpenScene(FileName);
        var t=Terrain.activeTerrain;var d=t.terrainData;
        Require(d.terrainLayers.All(l=>l.diffuseTexture&&AssetDatabase.Contains(l.diffuseTexture)),"Missing terrain layer");
        Require(GameObject.Find("River | 85.25 m").GetComponent<MeshFilter>().sharedMesh.vertexCount==2050,"River geometry");
        Require(d.heightmapResolution==1025&&d.size==new Vector3(5000,2500,5000),"Terrain dimensions");
        var r=GameObject.Find("Airbase | Demo 0.1").transform;
        Require(r.childCount==49,"Group count");
        var center=r.position+Vector3.right*90;
        var all=r.GetComponentsInChildren<MeshRenderer>();
        Require(all.Count(o=>o.name.StartsWith("H01"))==5&&all.All(o=>o.sharedMaterials.All(m=>m&&m.shader.isSupported)&&o.GetComponent<MeshFilter>().sharedMesh),"Missing models");
        var rw=r.Find("B03 Runway v04").GetComponent<MeshRenderer>();
        Require(Mathf.Abs(rw.bounds.size.z-364)<1,"Runway dimensions");
        for(int i=-180;i<=180;i+=5){
            float gap=r.position.y-t.SampleHeight(r.position+Vector3.forward*i);
            Require(gap>0&&gap<.11f,"Runway gap "+gap);
        }
        Debug.Log("MAP01 PASS terrain, river, "+all.Length+" renderers, 5 hangars, 73 runway samples. "+rw.bounds);
        var c=Camera.main;
        var pipe=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var oldDistance=pipe.shadowDistance;
        Render(c,"Tactical",center,new Vector3(56,343,-205),680);
        Render(c,"Apron",r.position+new Vector3(123,3,34),new Vector3(-46,64,-36),167);
        Render(c,"Gate",r.position+new Vector3(141,2,-157),new Vector3(-11,11,-22),29);
        Render(c,"Valley",new Vector3(-325,103,-40),new Vector3(260,990,-640),1630);
        Render(c,"Map",new Vector3(0,0,0),new Vector3(0,4500,-1),8990);
        Require(pipe.shadowDistance==oldDistance,"Shadow restore");Debug.Log("MAP01 PREVIEWS SAVED, restored "+oldDistance);
    }
}
