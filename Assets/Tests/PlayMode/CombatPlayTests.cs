#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using AirRTS.Core;
using AirRTS.InputControl;
using AirRTS.Orders;
using AirRTS.UI;
using AirRTS.Units;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    /// <summary>P0.4 in the sandbox: fog of war hides enemy views, radar shows anonymous rings, right-click attacks.</summary>
    public class CombatPlayTests
    {
        GameSession _session;
        SelectionController _sel;
        GameHud _hud;

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            _session = Object.FindAnyObjectByType<GameSession>();
            _sel = Object.FindAnyObjectByType<SelectionController>();
            _hud = Object.FindAnyObjectByType<GameHud>();
            _sel.ReadDeviceInput = false;
            _session.Bootstrap.CameraController.ReadDeviceInput = false;
            yield return null;
        }

        static bool Drawn(UnitView v) => v.Model.activeInHierarchy || v.Symbol.activeInHierarchy;

        void Fast(float seconds)
        {
            for (int i = 0, n = Mathf.CeilToInt(seconds / _session.Sim.TickSeconds); i < n; i++) _session.Sim.Tick();
        }

        [UnityTest]
        public IEnumerator FogOfWar_HidesEnemyUnitsAndBases_UntilSeen()
        {
            yield return Load();
            yield return null;
            var sim = _session.Sim;
            Assert.AreEqual(0, _sel.ControlledFaction);
            foreach (var v in _session.Views)
            {
                bool own = v.State.Faction == 0;
                Assert.AreEqual(!own && !sim.IsVisible(0, v.State.Id), v.Hidden, v.State.Def.id);
                if (v.Hidden) Assert.IsFalse(Drawn(v), "hidden enemy draws nothing");
            }
            Assert.IsTrue(_session.Views.Any(v => v.State.Faction == 1 && v.Hidden), "enemy start forces are out of sight");
            Assert.IsTrue(_session.BuildingViews.Where(b => b.State.Faction == 1).All(b => b.Hidden), "enemy base not scouted yet");
            StringAssert.Contains("Görülen düşman: 0", _hud.TopText);

            // Spotted: an enemy builder right next to our tank.
            var tank = sim.Units.First(u => u.Faction == 0 && u.Def.id == "ground_tank");
            var spy = sim.Spawn(_session.Sim.Units.First(u => u.Def.id == "ground_builder").Def, 1, tank.Flat + new Vector2(150f, 0f));
            sim.RefreshVisibility();
            yield return null;
            Assert.IsFalse(_session.ViewOf(spy.Id).Hidden);
            StringAssert.Contains("Görülen düşman: 1", _hud.TopText);

            _session.RevealAll = true;
            yield return null;
            Assert.IsTrue(_session.Views.All(v => !v.Hidden), "F10 debug: fog off");
            _session.RevealAll = false;
        }

        [UnityTest]
        public IEnumerator Radar_ShowsAnonymousRings_ForAircraftOutOfSight()
        {
            yield return Load();
            var sim = _session.Sim;
            var hq = sim.Headquarters(0);
            var jetDef = sim.Units.First(u => u.Def.id == "air_fighter").Def;
            // A radar station (4000 m) at the base; the jet goes inside its coverage, outside every own sight.
            var radarDef = _session.BuildingCatalog.Get("radar_station");
            sim.PlaceBuilding(radarDef, 0, new AirRTS.Buildings.Footprint(hq.Area.Centre + new Vector2(0f, 1f) * 0.1f, radarDef.footprint, 0f));
            Vector2 spot = Vector2.zero;
            bool found = false;
            for (int a = 0; a < 36 && !found; a++)
                for (float r = 1500f; r <= 3600f && !found; r += 150f)
                {
                    float ang = a * 10f * Mathf.Deg2Rad;
                    Vector2 p = hq.Area.Centre + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (p.x < 300f || p.y < 300f || p.x > 7700f || p.y > 7700f) continue;
                    bool clear = sim.Units.Where(u => u.Faction == 0).All(u => Vector2.Distance(u.Flat, p) > u.Def.sightRange + 500f)
                        && sim.BuildingsOf(0).All(b => Vector2.Distance(b.Area.Centre, p) > b.Def.sightRange + 500f);
                    if (clear) { spot = p; found = true; }
                }
            Assert.IsTrue(found, "no spot out of sight");
            var jet = sim.Spawn(jetDef, 1, spot);
            sim.StopUnit(jet);
            Fast(4.5f);
            yield return null;
            Assert.IsFalse(sim.IsVisible(0, jet.Id) && sim.Units.Where(u => u.Faction == 0).All(u => Vector3.Distance(u.Position, jet.Position) > u.Def.sightRange),
                "only sight reveals units");
            if (!sim.IsVisible(0, jet.Id))
            {
                Assert.IsTrue(_session.ViewOf(jet.Id).Hidden);
                Assert.Greater(_session.RadarPingsShown, 0, "radar ring drawn");
                StringAssert.Contains("Radar: ", _hud.TopText);
                StringAssert.DoesNotContain("Radar: 0", _hud.TopText);
            }
            else Assert.Inconclusive("the jet flew into sight of a start unit");
        }

        [UnityTest]
        public IEnumerator RightClickOnVisibleEnemy_Attacks_UntilDestroyed()
        {
            yield return Load();
            var sim = _session.Sim;
            var tank = sim.Units.First(u => u.Faction == 0 && u.Def.id == "ground_tank");
            var builderDef = sim.Units.First(u => u.Def.id == "ground_builder").Def;
            var target = sim.Spawn(builderDef, 1, tank.Flat + new Vector2(0f, 250f));
            sim.StopUnit(target);
            sim.RefreshVisibility();

            var rts = _session.Bootstrap.CameraController;
            rts.JumpTo(target.Flat);
            rts.SetHeightImmediate(220f);
            yield return null;
            yield return null;
            var cam = rts.GetComponent<Camera>();
            Vector3 sp = cam.WorldToScreenPoint(_session.ViewOf(target.Id).transform.position);
            _sel.SetSelection(new[] { tank.Id });
            _sel.CommandAt(new Vector2(sp.x, sp.y));
            Assert.AreEqual(UnitOrder.Attack, tank.Order, _sel.LastMessage);

            int ammo = tank.Ammo;
            int frames = 0;
            while (sim.Get(target.Id) != null && frames++ < 400)
            {
                _session.TimeScale = 8f;
                yield return new WaitForSeconds(0.05f);
            }
            _session.TimeScale = 1f;
            Assert.IsNull(sim.Get(target.Id), "target destroyed");
            Assert.IsNull(_session.ViewOf(target.Id), "its view removed");
            Assert.Less(tank.Ammo, ammo, "ammo spent");
        }

        [UnityTest]
        public IEnumerator AttackOnRadarOnlyContact_IsRefusedWithAMessage()
        {
            yield return Load();
            var sim = _session.Sim;
            var tank = sim.Units.First(u => u.Faction == 0 && u.Def.id == "ground_tank");
            var enemyTank = sim.Units.First(u => u.Faction == 1 && u.Def.id == "ground_tank");
            Assert.IsFalse(sim.IsVisible(0, enemyTank.Id));
            _sel.SetSelection(new[] { tank.Id });
            var r = _sel.Issue(GameCommand.Attack(0, new[] { tank.Id }, enemyTank.Id));
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("hedef görünmüyor", _sel.LastMessage);
            yield return null;
        }
    }
}
#endif
