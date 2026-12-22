using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AirRTS.Core;
using AirRTS.Orders;
using AirRTS.Units;
using AirRTS.Buildings;
using System.Collections.Generic;
using System.Linq;

[InitializeOnLoad]
public static class AB05Shots
{
    const string Key = "AB05Shots";
    static int frames;
    static AB05Shots()
    {
        EditorApplication.playModeStateChanged += state => {
            if (!SessionState.GetBool(Key,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.update += Test;
            if (state == PlayModeStateChange.EnteredEditMode) {
                SessionState.EraseBool(Key);
                EditorApplication.Exit(SessionState.GetInt(Key+"Result",1));
            }
        };
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/AirWarfareDemo/Map01_v03/Airbase_v05.unity");
        SessionState.SetInt(Key+"Result",1);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Test() {
        if (++frames < 65) return;
        try {
            var g=Object.FindFirstObjectByType<GameSession>();
            var c=g.Bootstrap.CameraController;
            var cam=Camera.main;
            var canvas=Object.FindFirstObjectByType<AirRTS.UI.GameHud>().transform.Find("HUD Canvas").GetComponent<Canvas>();
            if(frames==65){
                c.ReadDeviceInput=false;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=cam.nearClipPlane+1;
            }
            if(frames!=80 && frames!=110 && frames!=140)return;
            var rt=RenderTexture.GetTemporary(1920,1080,24);
            var prev=RenderTexture.active;
            cam.targetTexture=rt;
            cam.aspect=16f/9;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();
            System.IO.File.WriteAllBytes("C:/Projects/AI-Workspace/Airbase05-"+frames+".png",tex.EncodeToPNG());
            Debug.Log("SHOT05 "+frames);
            Object.Destroy(tex);cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
            if(frames==80){
                canvas.enabled=false;
                c.JumpTo(g.Sim.BuildingsOf(0).First(b=>b.Def.id=="hangar").Area.Centre);
                c.SetHeightImmediate(185);return;
            }
            if(frames==110){c.JumpTo(new Vector2(2500,2500));c.SetHeightImmediate(5000);return;}
            SessionState.SetInt(Key+"Result",0);
        }catch(System.Exception e){Debug.LogException(e);}
        EditorApplication.update-=Test;
        EditorApplication.ExitPlaymode();
    }
}
