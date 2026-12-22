using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AirRTS.Core;
using AirRTS.Orders;
using System.Linq;

[InitializeOnLoad]
public static class AB05Arrival
{
    const string Key = "AB05Arrival";
    static int frames;
    static AB05Arrival()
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
    static void Test()
    {
        if (++frames < 40) return;
        EditorApplication.update -= Test;
        try {
            var g = Object.FindFirstObjectByType<GameSession>();
            var sim = g.Sim;
            bool ok = true;
            foreach (int f in new[]{0,1}) {
                var h = sim.Headquarters(f);
                var model = sim.Units.First(x=>x.Faction==f && x.Def.canBuild);
                var before = sim.Units.ToArray();
                if (h.Queue.Count!=0 || !sim.Execute(GameCommand.Produce(f,h.Id,model.Def)).Ok)
                    throw new System.Exception("ARR05 production rejected");
                int ticks=0;
                while (h.Queue.Count>0 && ticks*sim.TickSeconds<120) { sim.Tick(); ticks++; }
                var u = sim.Units.Single(x=>!before.Contains(x) && x.Faction==f && x.Def==model.Def);
                Debug.Log($"ARR05 team {f} produced {u.Def.name} in {ticks*sim.TickSeconds}s queue={h.Queue.Count}");
                ok &= u.Alive && h.Queue.Count==0;
                var start=u.Flat; u.Hp=1000000f;
                foreach(var target in new[]{start+new Vector2(50,0),g.Bootstrap.Map.GetStartArea(1-f)}) {
                    bool accepted=sim.Execute(GameCommand.Move(f,new[]{u.Id},new Vector3(target.x,0,target.y))).Ok;
                    ticks=0;
                    float initial=Vector2.Distance(u.Flat,target);
                    while(accepted && u.Alive && u.Path.Count>0 && ticks*sim.TickSeconds<900) {sim.Tick(); ticks++;}
                    float distance=Vector2.Distance(u.Flat,target);
                    bool pass=accepted && u.Alive && u.Path.Count==0 && distance<=4 && initial>4;
                    Debug.Log($"ARR05 team {f} target={target} from={initial} elapsed={ticks*sim.TickSeconds} hp={u.Hp} alive={u.Alive} pos={u.Flat} remaining={distance} path={u.Path.Count} blocked={u.Blocked} pass={pass}");
                    ok &= pass;
                }
            }
            if(ok) SessionState.SetInt(Key+"Result",0);
        } catch(System.Exception e) { Debug.LogException(e); }
        EditorApplication.ExitPlaymode();
    }
}

