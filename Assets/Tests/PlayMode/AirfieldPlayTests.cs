#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.InputControl;
using AirRTS.UI;
using AirRTS.Units;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    public class AirfieldPlayTests
    {
        internal static IEnumerator UpgradeSandbox()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            session.TimeScale = 0;
            session.Bootstrap.CameraController.ReadDeviceInput = false;
            var sel = Object.FindAnyObjectByType<SelectionController>();
            sel.ReadDeviceInput = false;
            var sim = session.Sim;
            var hq = sim.Headquarters(0);
            var factory = session.BuildingCatalog.Get("ground_factory");
            sim.PlaceBuilding(factory, 0, new Footprint(hq.Area.ToWorld(new Vector2(-100, 0)), factory.footprint, hq.Area.Yaw));
            var slot = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "parking");
            var module = session.BuildingCatalog.Get("airbase_parking_spot");
            Assert.AreEqual("slot locked", sim.CheckPlacement(0, module, default, 0, slot.Index, out _));
            sel.SelectBuilding(hq.Id);
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<GameHud>().Press("Teknolojiyi yükselt"));
            Assert.Greater(hq.UpgradeRemaining, 0);
            for (int i = 0; i < 1300 && hq.UpgradeRemaining > 0; i++) sim.Tick();
            Assert.AreEqual(2, sim.Economy[0].TechLevel);
            Assert.AreEqual("", sim.CheckPlacement(0, module, default, 0, slot.Index, out _));
            yield return null;
        }

        [UnityTest]
        public IEnumerator UpgradeAndLaunchThroughHud()
        {
            yield return UpgradeSandbox();
            var sim = Object.FindAnyObjectByType<GameSession>().Sim;
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var hud = Object.FindAnyObjectByType<GameHud>();
            var hangar = sim.BuildingsOf(0).First(b => b.Def.id == "hangar");
            sel.SelectBuilding(hangar.Id);
            yield return null;
            Assert.IsTrue(hud.Press("Avcı uçağı"));
            for (int i = 0; i < 1300 && hangar.Queue.Count > 0; i++) sim.Tick();
            var jet = sim.UnitsOf(0).Single(u => u.Def.id == "air_fighter" && u.Flight == FlightState.Parked);
            sel.SetSelection(new[] { jet.Id });
            yield return null;
            Assert.IsTrue(hud.Press("Kalkış"));
            Assert.AreEqual(FlightState.TaxiOut, jet.Flight);
            for (int i = 0; i < 1600 && jet.Flight != FlightState.Airborne; i++) sim.Tick();
            Assert.AreEqual(FlightState.Airborne, jet.Flight);
            yield return null;
            Assert.IsTrue(hud.ButtonLabels.Any(label => label.StartsWith("İniş:")));
        }
    }
}
#endif
