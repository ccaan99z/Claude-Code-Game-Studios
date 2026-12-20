#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.InputControl;
using AirRTS.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    /// <summary>P0.3 in the sandbox: base structures, placement, construction and production through the HUD.</summary>
    public class BaseBuildingPlayTests
    {
        GameSession _session;
        SelectionController _sel;
        BuildPlacementController _placement;
        GameHud _hud;

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            _session = Object.FindAnyObjectByType<GameSession>();
            _sel = Object.FindAnyObjectByType<SelectionController>();
            _placement = Object.FindAnyObjectByType<BuildPlacementController>();
            _hud = Object.FindAnyObjectByType<GameHud>();
            _sel.ReadDeviceInput = false;
            _session.Bootstrap.CameraController.ReadDeviceInput = false;
            yield return null;
        }

        /// <summary>A spot near the faction's HQ where the simulation accepts <paramref name="def"/>.</summary>
        Vector3 FreeSpot(BuildingDefinition def, int faction)
        {
            var sim = _session.Sim;
            var hq = sim.Headquarters(faction);
            for (float r = 80f; r < 650f; r += 30f)
                for (int a = 0; a < 24; a++)
                {
                    float ang = a * 15f * Mathf.Deg2Rad;
                    Vector2 p = hq.Area.Centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (sim.CheckPlacement(faction, def, p, 0f, -1, out _) == "") return new Vector3(p.x, 0f, p.y);
                }
            Assert.Fail("no free spot for " + def.id);
            return default;
        }

        void Fast(float seconds)
        {
            for (int i = 0, n = Mathf.CeilToInt(seconds / _session.Sim.TickSeconds); i < n; i++) _session.Sim.Tick();
        }

        [UnityTest]
        public IEnumerator Base_StartsWithMirroredStructures_AndCapacityForTheStartingForces()
        {
            yield return Load();
            var sim = _session.Sim;
            for (int f = 0; f < 2; f++)
            {
                var ids = sim.BuildingsOf(f).Select(b => b.Def.id).OrderBy(x => x).ToArray();
                CollectionAssert.AreEqual(new[] { "command_center", "control_tower", "hangar", "helipad", "runway" }, ids);
                var e = sim.Economy[f];
                Assert.Greater(e.Free(CapacityKind.Air), 0);
                Assert.Greater(e.Free(CapacityKind.Ground), 0);
                Assert.AreEqual(6000, e.Money);
            }
            Assert.AreEqual(sim.Buildings.Count, _session.BuildingViews.Count());
            StringAssert.Contains("Para: 6000", _hud.TopText);
        }

        [UnityTest]
        public IEnumerator Placement_GhostValidatesAndPlaces_ThenBaseCrewsBuild()
        {
            yield return Load();
            var sim = _session.Sim;
            var factory = _session.BuildingCatalog.Get("ground_factory");
            var builder = sim.UnitsOf(0).First(u => u.Def.canBuild);
            _sel.SetSelection(new[] { builder.Id });
            yield return null;
            Assert.IsTrue(_hud.ButtonLabels.Any(l => l.StartsWith("İnşa: Kara aracı fabrikası")), "builder shows build buttons");
            Assert.IsTrue(_hud.Press("İnşa: Kara aracı fabrikası"));
            Assert.AreEqual(factory, _placement.Active);
            Assert.IsTrue(_sel.MouseCaptured);

            var hq = sim.Headquarters(0);
            Assert.AreNotEqual("", _placement.Preview(new Vector3(hq.Area.Centre.x, 0, hq.Area.Centre.y)), "on top of the HQ is refused");
            yield return null;
            StringAssert.Contains("yer dolu", _hud.CommandText);

            var spot = FreeSpot(factory, 0);
            Assert.AreEqual("", _placement.Preview(spot));
            int money = sim.Economy[0].Money;
            var r = _placement.Place(spot);
            Assert.IsTrue(r.Ok, r.Reason);
            _placement.End();
            Assert.AreEqual(money - factory.cost, sim.Economy[0].Money);
            yield return null;
            yield return null;
            Assert.IsFalse(_sel.MouseCaptured, "mouse returns to selection after placing");

            var site = sim.GetBuilding(r.Created);
            Assert.IsNotNull(_session.BuildingViewOf(site.Id), "site has a view");
            Fast(factory.buildTime + 1f);
            Assert.IsTrue(site.Complete);
        }

        [UnityTest]
        public IEnumerator Production_ThroughTheHud_SpawnsAUnitWithAView()
        {
            yield return Load();
            var sim = _session.Sim;
            var hangar = sim.BuildingsOf(0).First(b => b.Def.id == "hangar");
            _sel.SelectBuilding(hangar.Id);
            yield return null;
            Assert.IsTrue(_hud.Press("Keşif uçağı"), string.Join(" | ", _hud.ButtonLabels));
            Assert.AreEqual(1, hangar.Queue.Count);
            yield return null;
            Assert.IsTrue(_hud.ButtonLabels.Any(l => l.StartsWith("İptal: Keşif uçağı")));
            int before = sim.UnitsOf(0).Count();
            var recon = hangar.Queue[0].Unit;
            Fast(recon.buildTime + 0.5f);
            yield return null;
            Assert.AreEqual(before + 1, sim.UnitsOf(0).Count());
            var made = sim.UnitsOf(0).Last();
            Assert.AreEqual("air_recon", made.Def.id);
            Assert.IsNotNull(_session.ViewOf(made.Id));
            Assert.AreEqual(AirRTS.Units.FlightState.Parked, made.Flight);
            Assert.AreEqual(0f, made.Speed);
        }

        [UnityTest]
        public IEnumerator Production_RefusedWhenBroke_ShowsTheReason()
        {
            yield return Load();
            var sim = _session.Sim;
            sim.Economy[0].Money = 10;
            var hq = sim.Headquarters(0);
            _sel.SelectBuilding(hq.Id);
            yield return null;
            Assert.IsTrue(_hud.Press("İnşaat aracı"));
            Assert.AreEqual(0, hq.Queue.Count);
            StringAssert.Contains("para yetmiyor", _sel.LastMessage);
        }
    }
}
#endif
