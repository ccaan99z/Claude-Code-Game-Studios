using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class AirbaseCamera03
{
    const string Folder="Assets/AirWarfareDemo/Map01_v03/";
    const string Src=Folder+"Airbase_v02.unity", Dest=Folder+"Airbase_v03.unity";
    const string Out=@"C:/Projects/AI-Workspace/Air_Warfare_RTS/04_Unity_Exports/MAP01_v03/";
    static void Capture(Camera c,string file){
        var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;var target=c.targetTexture;
        var img=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try{
            c.targetTexture=rt;c.Render();RenderTexture.active=rt;
            img.ReadPixels(new Rect(0,0,1920,1080),0,0);img.Apply();
            File.WriteAllBytes(Out+file+".png",img.EncodeToPNG());
        }finally{RenderTexture.active=prev;c.targetTexture=target;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(img);}
    }
    static void Set(Camera c,float pitch,float yaw,float fov,float distance,float right,float north){
        var root=GameObject.Find("Airbase | Demo 0.1").transform;
        c.orthographic=false;c.fieldOfView=fov;
        c.transform.rotation=Quaternion.Euler(pitch,-yaw,0);
        c.transform.position=root.position+new Vector3(right,0,north)-c.transform.forward*distance;
    }
    public static void Batch(){
        EditorSceneManager.OpenScene(Src);
        Create();
    }
    [MenuItem("AirRTS/MAP01/Create camera v03")]
    public static void Create(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=Src||scene.isDirty||SceneManager.sceneCount!=1||File.Exists(Dest)||EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!AssetDatabase.CopyAsset(Src,Dest))throw new Exception("Scene copy failed");
        scene=EditorSceneManager.OpenScene(Dest);
        var c=Camera.main;

        Set(c,42,9,31,632,191,-19);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Camera save failed");
        EditorSceneManager.OpenScene(Dest);
        c=Camera.main;
        if(c.orthographic||Mathf.Abs(c.fieldOfView-31)>.01f||Mathf.Abs(c.transform.eulerAngles.x-42)>.01f)throw new Exception("Projection");
        Capture(c,"Camera_v03");
        float oldAspect=c.aspect;
        c.aspect=16f/9;
        var rw=GameObject.Find("B03 Runway v04").transform;
        var a=c.WorldToViewportPoint(rw.position-Vector3.forward*180);
        var b=c.WorldToViewportPoint(rw.position+Vector3.forward*180);
        if(Mathf.Abs(a.x-.095f)>.015f||Mathf.Abs(b.x-.296f)>.015f||Mathf.Abs(a.y-.226f)>.022f||Mathf.Abs(b.y-.845f)>.018f||a.y<.05f||b.y>.98f||b.y-a.y<.59f)throw new Exception("Runway crop "+a+b);
        c.ResetAspect();
        File.WriteAllText(Out+"Camera_v03-check.txt","PASS scene reload, 42 deg, 31 FOV, runway "+a.ToString("F3")+" to "+b.ToString("F3"));
        Debug.Log("Camera v03 PASS");
    }
}

