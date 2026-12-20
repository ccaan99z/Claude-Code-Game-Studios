#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.InputControl;
using AirRTS.Orders;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    /// <summary>
    /// Evidence screenshots of the playable sandbox, written to production/qa/evidence/.
    /// Explicit: run by name (-testFilter AirRTS.Tests.GameEvidenceCapture).
    /// The uGUI HUD is a screen-space overlay and does not appear in camera renders.
    /// </summary>
    [Explicit, Category("Evidence")]
    public class GameEvidenceCapture
    {
        const int W = 1600, H = 900;
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../production/qa/evidence"));

        [UnityTest]
        public IEnumerator CaptureP02()
        {
            Directory.CreateDirectory(Dir);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var rts = session.Bootstrap.CameraController;
            var cam = rts.GetComponent<Camera>();
            sel.ReadDeviceInput = false;
            rts.ReadDeviceInput = false;
            var map = session.Bootstrap.Map;

            // Base A with the starting forces, tanks selected.
            var tanks = session.Sim.UnitsOf(0).Where(u => u.Def.id == "ground_tank" || u.Def.id == "ground_apc").Select(u => u.Id).ToList();
            sel.SetSelection(tanks);
            rts.JumpTo(map.startAreaA + new Vector2(200, 150));
            rts.SetHeightImmediate(380f);
            for (int i = 0; i < 10; i++) yield return null;
            Shot(cam, "p02_base_selection.png");

            // Send the armour over the nearest ford and look at the crossing.
            sel.Issue(GameCommand.Move(0, tanks, new Vector3(map.StartAreaB.x - 900, 0, map.StartAreaB.y - 900)));
            var lead = session.Sim.Get(tanks[0]);
            Vector2 ford = new Vector2(lead.Path[1].x, lead.Path[1].z);
            session.TimeScale = 8f;
            float timeout = 120f;
            while (timeout > 0f && Vector2.Distance(lead.Flat, ford) > 60f) { timeout -= Time.deltaTime; yield return null; }
            session.TimeScale = 1f;
            rts.JumpTo(ford);
            rts.SetHeightImmediate(420f);
            for (int i = 0; i < 10; i++) yield return null;
            Shot(cam, "p02_ford_crossing.png");

            rts.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { rts.Step(default, 1f / 30f); yield return null; }
            Shot(cam, "p02_strategic.png");
        }

        [UnityTest]
        public IEnumerator CaptureP03()
        {
            Directory.CreateDirectory(Dir);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var placement = Object.FindAnyObjectByType<BuildPlacementController>();
            var rts = session.Bootstrap.CameraController;
            var cam = rts.GetComponent<Camera>();
            sel.ReadDeviceInput = false;
            rts.ReadDeviceInput = false;
            var sim = session.Sim;
            var hq = sim.Headquarters(0);

            // A factory site half built, a finished logistics centre, a hangar slot being built.
            var factory = session.BuildingCatalog.Get("ground_factory");
            var logistics = session.BuildingCatalog.Get("logistics_center");
            Vector3 Spot(AirRTS.Data.BuildingDefinition d, float startAngle)
            {
                for (float r = 120f; r < 650f; r += 30f)
                    for (int a = 0; a < 24; a++)
                    {
                        float ang = (startAngle + a * 15f) * Mathf.Deg2Rad;
                        Vector2 p = hq.Area.Centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                        if (sim.CheckPlacement(0, d, p, 45f, -1, out _) == "") return new Vector3(p.x, 0, p.y);
                    }
                return Vector3.zero;
            }
            var site = sim.Execute(GameCommand.Build(0, factory, Spot(factory, 90f), 45f, -1, null));
            var log = sim.Execute(GameCommand.Build(0, logistics, Spot(logistics, 180f), 45f, -1, null));
            var slot = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "hangar" && s.IsFree);
            sim.Execute(GameCommand.Build(0, session.BuildingCatalog.Get("hangar"), Vector3.zero, 0f, slot.Index, null));
            for (int i = 0; i < (int)(logistics.buildTime / sim.TickSeconds) + 2; i++) sim.Tick();
            var hangar = sim.BuildingsOf(0).First(b => b.Def.id == "hangar" && b.Complete);
            sim.Execute(GameCommand.Produce(0, hangar.Id, session.Catalog.Get("air_recon")));
            sel.SelectBuilding(site.Created);

            // Ghost for a radar station, valid spot.
            placement.Begin(session.BuildingCatalog.Get("radar_station"));
            placement.Preview(Spot(session.BuildingCatalog.Get("radar_station"), 300f));

            rts.JumpTo(hq.Area.Centre + new Vector2(260, -120));
            rts.SetHeightImmediate(650f);
            for (int i = 0; i < 10; i++) yield return null;
            Shot(cam, "p03_base_construction.png");

            placement.End();
            rts.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { rts.Step(default, 1f / 30f); yield return null; }
            Shot(cam, "p03_strategic.png");
        }

        [UnityTest]
        public IEnumerator CaptureP04()
        {
            Directory.CreateDirectory(Dir);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var rts = session.Bootstrap.CameraController;
            var cam = rts.GetComponent<Camera>();
            sel.ReadDeviceInput = false;
            rts.ReadDeviceInput = false;
            session.TimeScale = 0f;
            var sim = session.Sim;

            // A skirmish in front of our tanks: two enemy APCs and an attack helicopter.
            var tanks = sim.Units.Where(u => u.Faction == 0 && u.Def.id == "ground_tank").ToList();
            var aa = sim.Units.First(u => u.Faction == 0 && u.Def.id == "ground_aa");
            Vector2 centre = tanks[0].Flat;
            Vector2 fwd = (new Vector2(4000f, 4000f) - centre).normalized;
            var apc = session.Catalog.Get("ground_apc");
            var e1 = sim.Spawn(apc, 1, centre + fwd * 520f + new Vector2(-fwd.y, fwd.x) * 40f);
            var e2 = sim.Spawn(apc, 1, centre + fwd * 560f - new Vector2(-fwd.y, fwd.x) * 60f);
            var helo = sim.Spawn(session.Catalog.Get("air_attack_helo"), 1, aa.Flat + fwd * 700f);
            foreach (var e in new[] { e1, e2, helo }) sim.StopUnit(e);
            sim.RefreshVisibility();
            sim.Execute(GameCommand.Attack(0, tanks.Select(t => t.Id).ToList(), e1.Id));
            for (int i = 0; i < (int)(4.1f / sim.TickSeconds); i++) sim.Tick();
            sel.SetSelection(tanks.Select(t => t.Id));

            rts.JumpTo(centre + fwd * 330f);
            rts.SetHeightImmediate(170f);
            for (int i = 0; i < 4; i++) yield return null;
            Shot(cam, "p04_combat.png");

            // Enemy aircraft near our base: only anonymous radar rings on the strategic map.
            var hq = sim.Headquarters(0);
            var radar = session.BuildingCatalog.Get("radar_station");
            sim.PlaceBuilding(radar, 0, new AirRTS.Buildings.Footprint(hq.Area.Centre - fwd * 250f, radar.footprint, 0f));
            var jet = session.Catalog.Get("air_fighter");
            Vector2 side = new Vector2(-fwd.y, fwd.x);
            Vector2 test = hq.Area.Centre + side * 2600f;
            if (test.x < 400f || test.y < 400f || test.x > 7600f || test.y > 7600f) side = -side;
            // Keep the recon aircraft home so the contacts stay radar-only.
            foreach (var r in sim.Units.Where(u => u.Faction == 0 && u.Def.id == "air_recon").ToList()) sim.Remove(r);
            for (int k = 0; k < 3; k++)
            {
                var j = sim.Spawn(jet, 1, hq.Area.Centre + side * (2300f + k * 250f) + fwd * (k * 200f));
                sim.StopUnit(j);
            }
            for (int i = 0; i < (int)(4.1f / sim.TickSeconds); i++) sim.Tick();
            rts.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { rts.Step(default, 1f / 30f); yield return null; }
            Shot(cam, "p04_radar_strategic.png");
        }

        [UnityTest]
        public IEnumerator CaptureCodexUnits()
        {
            Directory.CreateDirectory(Dir);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var rts = session.Bootstrap.CameraController;
            var cam = rts.GetComponent<Camera>();
            rts.ReadDeviceInput = false;
            rts.enabled = false;
            for (int i = 0; i < 5; i++) yield return null;
            var tank = session.Views.First(v => v.State.Def.id == "ground_tank" && v.State.Faction == 0).transform;
            var q = Quaternion.Euler(28f, tank.eulerAngles.y + 150f, 0f);
            cam.transform.SetPositionAndRotation(tank.position + Vector3.up * 3f - q * Vector3.forward * 70f, q);
            Shot(cam, "p03_codex_ground.png");
            var helo = session.Views.First(v => v.State.Def.id == "air_attack_helo" && v.State.Faction == 0).transform;
            q = Quaternion.Euler(15f, helo.eulerAngles.y + 140f, 0f);
            cam.transform.SetPositionAndRotation(helo.position - q * Vector3.forward * 45f, q);
            Shot(cam, "p03_codex_helo.png");
        }

        [UnityTest, Explicit]
        public IEnumerator CaptureP05()
        {
            Directory.CreateDirectory(Dir);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            session.TimeScale = 0;
            var sim = session.Sim;
            var rts = session.Bootstrap.CameraController;
            rts.ReadDeviceInput = false;
            var cam = rts.GetComponent<Camera>();
            var selection = Object.FindAnyObjectByType<SelectionController>();
            selection.ReadDeviceInput = false;
            var truck = sim.UnitsOf(0).First(u => u.Def.id == "ground_supply");
            var hq = sim.Headquarters(0);
            var point = hq.Area.Centre + new Vector2(-250, -130);
            var def = session.BuildingCatalog.Get("ammo_depot");
            var depot = sim.PlaceBuilding(def, 0, new AirRTS.Buildings.Footprint(point, def.footprint, 0));
            selection.SetSelection(new[] { truck.Id });
            Assert.IsTrue(sim.Execute(GameCommand.SetRoute(0, selection.Selected, hq.Id, depot.Id)).Ok);
            for (int i = 0; i < 1500 && truck.Cargo == 0; i++) sim.Tick();
            Assert.Greater(truck.Cargo, 0);
            for (int i = 0; i < 180; i++) sim.Tick();
            rts.JumpTo((hq.Area.Centre + point) / 2);
            rts.SetHeightImmediate(310);
            for (int i = 0; i < 10; i++) yield return null;
            Shot(cam, "p05_supply_route.png");
            selection.SetSelection(new AirRTS.Units.UnitId[0]);
            rts.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { rts.Step(default, 1f / 30f); yield return null; }
            Shot(cam, "p05_sectors_strategic.png");
        }

        [UnityTest, Explicit]
        public IEnumerator CaptureP06()
        {
            Directory.CreateDirectory(Dir);
            yield return AirfieldPlayTests.UpgradeSandbox();
            var session = Object.FindAnyObjectByType<GameSession>();
            var sim = session.Sim;
            var rts = session.Bootstrap.CameraController;
            var cam = rts.GetComponent<Camera>();
            rts.JumpTo(sim.Headquarters(0).Area.Centre);
            rts.SetHeightImmediate(390);
            var hud = Object.FindAnyObjectByType<AirRTS.UI.GameHud>();
            var canvas = hud.transform.Find("HUD Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 1;
            try
            {
                for (int i = 0; i < 5; i++) yield return null;
                Shot(cam, "p06_tech_upgrade.png");
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
            var hangar = sim.BuildingsOf(0).First(b => b.Def.id == "hangar");
            for (int i = 0; i < 2; i++)
                Assert.IsTrue(sim.Execute(GameCommand.Produce(0, hangar.Id, session.Catalog.Get("air_fighter"))).Ok);
            for (int i = 0; i < 2600 && hangar.Queue.Count > 0; i++) sim.Tick();
            var jets = sim.UnitsOf(0).Where(u => u.Flight == AirRTS.Units.FlightState.Parked).ToArray();
            Assert.AreEqual(2, jets.Length);
            var ids = jets.Select(u => u.Id).ToArray();
            Object.FindAnyObjectByType<SelectionController>().SetSelection(ids);
            Assert.IsTrue(sim.Execute(GameCommand.TakeOff(0, ids)).Ok);
            for (int i = 0; i < 1000 && jets[0].Flight != AirRTS.Units.FlightState.Takeoff; i++) sim.Tick();
            for (int i = 0; i < 100; i++) sim.Tick();
            Assert.AreEqual(AirRTS.Units.FlightState.Takeoff, jets[0].Flight);
            Assert.AreEqual(AirRTS.Units.FlightState.TaxiOut, jets[1].Flight);
            rts.JumpTo((jets[0].Flat + jets[1].Flat) / 2);
            rts.SetHeightImmediate(230);
            for (int i = 0; i < 8; i++) yield return null;
            Shot(cam, "p06_airfield_traffic.png");
        }

        [UnityTest, Explicit]
        public IEnumerator CaptureP07()
        {
            Directory.CreateDirectory(Dir);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sim = session.Sim;
            var camera = session.Bootstrap.CameraController;
            camera.ReadDeviceInput = false;
            var cam = camera.GetComponent<Camera>();
            var canvas = Object.FindAnyObjectByType<AirRTS.UI.GameHud>().transform.Find("HUD Canvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 1;
            try
            {
                for (int i = 0; i < 5; i++) yield return null;
                Shot(cam, "p07_hud.png");
                sim.Headquarters(1).Hp = 0;
                sim.Tick();
                yield return null;
                yield return null;
                Shot(cam, "p07_victory.png");
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
        }

        internal static void Shot(Camera cam, string file)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = prevTarget;
            File.WriteAllBytes(Path.Combine(Dir, file), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
#endif
