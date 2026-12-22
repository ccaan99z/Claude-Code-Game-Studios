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
public static class AB05Flight
{
    const string Key = "AB05Flight";
    static int frames;
    static AB05Flight()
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
            var sim=Object.FindFirstObjectByType<GameSession>().Sim;
            bool ok=true;
            void Check(bool pass,string msg){
                Debug.Log($"AIR05 {msg} {pass}");
                ok &= pass;
            }
            foreach(int f in new[]{0,1}){
                var buildings=sim.BuildingsOf(f).ToList();
                Debug.Log($"AIR05 {f} "+string.Join(",",buildings.Select(b=>b.Def.id)));
                var h=buildings.Single(b=>b.Def.id=="hangar");
                var r=buildings.Single(b=>b.Def.id=="runway");
                var enemy=sim.BuildingsOf(1-f).Single(b=>b.Def.id=="runway");
                var fighter=h.Def.produces.First(d=>d.id=="air_fighter");
                Check(sim.Execute(GameCommand.Produce(f,h.Id,fighter)).Reason=="tech level too low","tech gate");
                var jet=h.Def.produces.First(d=>d.id=="air_recon");
                var old=sim.Units.ToArray();
                var result=sim.Execute(GameCommand.Produce(f,h.Id,jet));
                Check(result.Ok,"produce "+result.Reason);
                for(int i=0;i<4000 && h.Queue.Count>0;i++) sim.Tick();
                var u=sim.Units.Single(x=>!old.Contains(x) && x.Def==jet && x.Faction==f);
                var home=u.Flat;
                Check(u.Flight==FlightState.Parked && h.Area.Contains(home,1) && h.Queue.Count==0,"park "+home);
                var ids=new[]{u.Id};
                Check(!sim.Execute(GameCommand.Land(f,ids,r.Id)).Ok,"reject parked landing");
                Check(sim.Execute(GameCommand.TakeOff(f,ids)).Ok && !sim.Execute(GameCommand.TakeOff(f,ids)).Ok,"takeoff once");
                var states=new HashSet<FlightState>();
                void Wait(FlightState target){
                    for(int i=0;i<6000 && u.Alive;i++){
                        states.Add(u.Flight);
                        if(u.Flight==target)return;
                        sim.Tick();
                    }
                    throw new System.Exception("AIR05 timeout "+u.Flight+" alive="+u.Alive);
                }
                Wait(FlightState.Airborne);
                var origin=u.Flat;
                for(int i=0;i<40;i++) sim.Tick();
                Check(Vector2.Distance(origin,u.Flat)>10 && u.Position.y>sim.Terrain.GetHeight(u.Flat.x,u.Flat.y)+1,"climb");
                Check(!sim.Execute(GameCommand.Land(f,ids,enemy.Id)).Ok,"reject hostile runway");
                Check(sim.Execute(GameCommand.Land(f,ids,r.Id)).Ok,"approach");
                Wait(FlightState.Parked);
                Check(states.Count==8 && Vector2.Distance(home,u.Flat)<1 && u.Speed==0,"return "+string.Join(",",states));
                var other=sim.Spawn(jet,f,home+Vector2.right*100);
                if(other!=null){
                    var second=sim.Execute(GameCommand.Land(f,new[]{other.Id},r.Id));
                    Check(!second.Ok && second.Reason=="no parking","single bay "+second.Reason);
                    sim.Remove(other);
                var h2=sim.PlaceBuilding(h.Def,f,new Footprint(h.Area.Centre+new Vector2(0,100),h.Def.footprint,0));
                var inbound=sim.Spawn(jet,f,home+Vector2.right*200);
                Check(sim.Execute(GameCommand.Land(f,new[]{inbound.Id},r.Id)).Ok && sim.Execute(GameCommand.TakeOff(f,ids)).Ok,"mixed requests");
                bool landed=false,departed=false,exclusive=true;
                for(int i=0;i<6000 && !departed;i++){
                    sim.Tick();
                    if(inbound.Flight==FlightState.Parked) landed=true;
                    if(u.Flight==FlightState.Takeoff && !landed) exclusive=false;
                    departed=u.Flight==FlightState.Airborne;
                }
                Check(exclusive && landed && departed && h2.Area.Contains(inbound.Flat,1),"runway order");
                var pad=buildings.Single(b=>b.Def.id=="helipad");
                var heli=pad.Def.produces.First(d=>d.id=="air_transport_helo");
                var existing=sim.Units.ToArray();
                var order=sim.Execute(GameCommand.Produce(f,pad.Id,heli));
                Check(order.Ok,"heli order "+order.Reason);
                if(!order.Ok)continue;
                for(int i=0;i<4000 && pad.Queue.Count>0;i++)sim.Tick();
                var rotor=sim.Units.Single(x=>!existing.Contains(x) && x.Def==heli);
                var rid=new[]{rotor.Id};
                Check(rotor.Flight==FlightState.Parked && pad.Area.Contains(rotor.Flat,1),"heli parked");
                Check(sim.Execute(GameCommand.TakeOff(f,rid)).Ok && rotor.Flight==FlightState.Airborne,"vertical takeoff");
                Check(!sim.Execute(GameCommand.Land(f,rid,r.Id)).Ok && sim.Execute(GameCommand.Land(f,rid,pad.Id)).Ok,"pad only");
                for(int i=0;i<1000 && rotor.Flight!=FlightState.Parked;i++)sim.Tick();
                Check(rotor.Flight==FlightState.Parked,"heli return");
                }
            }
            if(ok) SessionState.SetInt(Key+"Result",0);
        }catch(System.Exception e){Debug.LogException(e);}
        EditorApplication.ExitPlaymode();
    }
}


