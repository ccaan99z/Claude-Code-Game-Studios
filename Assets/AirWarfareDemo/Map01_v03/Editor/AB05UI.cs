using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AirRTS.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using AirRTS.UI;
using AirRTS.InputControl;
using System.Collections;
using System.Linq;

[InitializeOnLoad]
public static class AB05UI
{
    const string Key = "AB05UI";
    static int frames;
    static AB05UI()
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
    static Mouse mouse;
    static Keyboard kb;
    static bool ok=true;
    static IEnumerator steps;
    static void Test()
    {
        if (++frames<40) return;
        try {
            if(steps==null) { steps=RunChecks(); Object.FindFirstObjectByType<GameSession>().StartCoroutine(Play()); }
            if(!done && frames<5000) return;
            EditorApplication.update-=Test;
            EditorApplication.ExitPlaymode();
        } catch(System.Exception e){Debug.LogException(e); EditorApplication.Exit(1);}
    }
    static bool done;
    static IEnumerator Play(){
        while(true){
        try {
            if(!steps.MoveNext()) {
            if(ok) SessionState.SetInt(Key+"Result",0); break; }
        } catch(System.Exception ex){Debug.LogException(ex); break;}
        yield return null; }
        done=true;
    }
    static void Check(bool pass,string name){
        ok &= pass;
        Debug.Log($"UI05 {name} {pass}");
    }
    static void Send(Vector2 p,int buttons=0,float wheel=0,float dx=0){
        InputSystem.QueueStateEvent(mouse,new MouseState{position=p,buttons=(ushort)buttons,scroll=new Vector2(0,wheel),delta=new Vector2(dx,0)});
    }
    static void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(kb,new KeyboardState(keys));
    static Vector2 ButtonPoint(string prefix){
        var button=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.GetComponentInChildren<Text>().text.StartsWith(prefix));
        var rect=(RectTransform)button.transform;
        return rect.TransformPoint(rect.rect.center);
    }
    static IEnumerator RunChecks(){
        var g=Object.FindFirstObjectByType<GameSession>();
        var sel=Object.FindFirstObjectByType<SelectionController>();
        var hud=Object.FindFirstObjectByType<GameHud>();
        var c=g.Bootstrap.CameraController;
        var config=Object.Instantiate(InputSystem.settings);
        config.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        config.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings=config;
        mouse=InputSystem.AddDevice<Mouse>(); kb=InputSystem.AddDevice<Keyboard>();
        var mid=new Vector2(Screen.width,Screen.height)/2;
        Send(mid); Keys(); yield return null; yield return null;
        Check(hud.TopText.Length>0,"HUD "+mid*2);
        var focus=c.Focus;
        Keys(UnityEngine.InputSystem.Key.W); yield return null; yield return null; Keys(); yield return null;
        Check(c.Focus!=focus,"W");
        var yaw=c.Yaw;
        Send(mid,4,0,40); yield return null; Send(mid); yield return null;
        Check(c.Yaw!=yaw,"middle drag");
        float z=c.TargetHeight;
        Send(mid,0,120); yield return null; yield return null;
        Check(c.TargetHeight<z,"wheel");
        Keys(UnityEngine.InputSystem.Key.Tab); yield return null; Keys(); yield return null;
        for(float end=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<end && !c.IsStrategic;) yield return null;
        Check(c.IsStrategic,$"Tab {c.Height} target {c.TargetHeight} threshold {c.Settings.strategicEnterHeight} dt {Time.deltaTime}");
        Keys(UnityEngine.InputSystem.Key.Tab); yield return null; Keys(); yield return null;
        for(float end=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<end && c.IsStrategic;) yield return null;
        Check(!c.IsStrategic,"return");
        var h=g.Sim.Headquarters(0);
        c.JumpTo(h.Area.Centre); c.SetHeightImmediate(610);
        yield return null; yield return null;
        var v=g.Views.First(x=>x.State.Faction==0 && x.State.Def.canBuild);
        Vector2 p=Camera.main.WorldToScreenPoint(v.transform.position);
        Send(p); yield return null; Send(p,1); yield return null; Send(p); yield return null; yield return null;
        Check(sel.Selected.Contains(v.State.Id) && hud.SelectionText.Length>0,"select "+p);
        var dest=mid+new Vector2(100,60);
        Send(dest,2); yield return null; Send(dest); yield return null;
        Check(v.State.Path.Count>0,"right move "+sel.LastMessage);
        Send(p-Vector2.one*45,1); yield return null; Send(p+Vector2.one*45,1); yield return null;
        Check(sel.DragRect!=null,"box");
        Send(p+Vector2.one*45); yield return null; yield return null;
        Check(sel.Selected.Count>0,"box selection");
        Send(mid); yield return null; Send(mid,1); yield return null; Send(mid); yield return null; yield return null;
        Check(sel.SelectedBuildingState==h,"HQ "+hud.ButtonLabels.Count());
        p=ButtonPoint(v.State.Def.displayName);
        z=c.TargetHeight;
        Send(p,0,120); yield return null; yield return null;
        Check(z==c.TargetHeight,"HUD blocks zoom");
        p=ButtonPoint(v.State.Def.displayName);
        Send(p,1); yield return null; Send(p); yield return null; yield return null;
        Check(h.Queue.Count==1 && sel.SelectedBuildingState==h,"produce "+p);
        p=ButtonPoint("İptal:");
        Send(p); yield return null; Send(p,1); yield return null; Send(p); yield return null; yield return null;
        Check(h.Queue.Count==0 && sel.SelectedBuildingState==h,"cancel "+p);
        var scroll=hud.GetComponentInChildren<ScrollRect>();
        var before=scroll.content.anchoredPosition.y;
        Send(p,0,-120); yield return null; yield return null;
        Check(scroll.content.anchoredPosition.y>before,"scroll orders");
        Send(p,0,120); yield return null; yield return null;
        p=ButtonPoint("İnşa: Hangar");
        Send(p); yield return null; Send(p,1); yield return null; Send(p); yield return null; yield return null;
        Check(sel.MouseCaptured,"placement");
        Keys(UnityEngine.InputSystem.Key.Escape); yield return null; Keys(); yield return null;
        Check(!sel.MouseCaptured,"escape");
        Keys(UnityEngine.InputSystem.Key.F9); yield return null; Keys(); yield return null;
        Check(sel.ControlledFaction==1 && sel.Selected.Count==0 && sel.SelectedBuildingState==null,"switch");
    }
}





