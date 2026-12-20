#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using AirRTS.Audio;
using AirRTS.Buildings;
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
    public class CodexAssetsPlayTests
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

        [UnityTest]
        public IEnumerator StartingBuildingsHaveFactionMaterials()
        {
            yield return Load();
            for (int faction = 0; faction < 2; faction++)
            {
                var buildings = _session.Sim.BuildingsOf(faction).ToList();
                Assert.IsNotEmpty(buildings);
                foreach (var building in buildings)
                {
                    var view = _session.BuildingViewOf(building.Id);
                    Assert.IsNotNull(view, building.Def.id);
                    var team = view.Model.transform.Find("TeamColor");
                    Assert.IsNotNull(team, building.Def.id);
                    Assert.AreEqual($"TeamColor {faction}", team.GetComponent<MeshRenderer>().sharedMaterial.name, building.Def.id);
                }
            }
        }

        [UnityTest]
        public IEnumerator CompletedRadarSpins()
        {
            yield return Load();
            var sim = _session.Sim;
            var def = _session.BuildingCatalog.Get("radar_station");
            var area = new Footprint(sim.Headquarters(0).Area.Centre, def.footprint, 30f);
            var radar = sim.PlaceBuilding(def, 0, area);
            var antenna = _session.BuildingViewOf(radar.Id).Model.transform.Find("Antenna");
            Assert.IsNotNull(antenna);
            var before = antenna.localRotation;
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(Quaternion.Angle(before, antenna.localRotation), 1f);
        }

        [UnityTest]
        public IEnumerator VisibleTankFirePlaysWorldSound()
        {
            yield return Load();
            var audio = Object.FindAnyObjectByType<GameAudio>();
            Assert.IsNotNull(audio);
            Assert.IsTrue(audio.HasAllClips);
            var sim = _session.Sim;
            var tank = sim.Units.First(u => u.Faction == 0 && u.Def.id == "ground_tank");
            var enemy = sim.Spawn(tank.Def, 1, tank.Flat + new Vector2(150f, 0f));
            sim.RefreshVisibility();
            Assert.IsTrue(sim.Execute(GameCommand.Attack(0, new[] { tank.Id }, enemy.Id)).Ok);
            int before = audio.PlayedCount;
            bool fired = false;
            void OnFire(UnitId attacker, UnitId target)
            {
                if (attacker.Value == tank.Id.Value && target.Value == enemy.Id.Value) fired = true;
            }
            sim.Fired += OnFire;
            try
            {
                for (int i = 0; i < 100 && !fired; i++) sim.Tick();
            }
            finally { sim.Fired -= OnFire; }
            Assert.IsTrue(fired);
            Assert.Greater(audio.PlayedCount, before);
        }

        [UnityTest]
        public IEnumerator HangarProductionButtonShowsCard()
        {
            yield return Load();
            var hangar = _session.Sim.BuildingsOf(0).First(b => b.Def.id == "hangar" && b.Complete);
            _sel.SelectBuilding(hangar.Id);
            yield return null;
            yield return null;
            var unit = hangar.Def.produces.First();
            var card = _hud.ButtonIcon(unit.displayName);
            Assert.IsNotNull(card);
            Assert.AreEqual(unit.id, card.name);
        }
    }
}
#endif
