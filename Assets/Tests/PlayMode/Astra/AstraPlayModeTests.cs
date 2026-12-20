#if UNITY_EDITOR
using System.Collections;
using AirRTS.CameraSystem;
using AirRTS.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astra.Tests
{
    /// <summary>
    /// Play Mode checks the Astra package arrived without: the demo scene runs clean,
    /// effects clean up, and the sandbox bridge sits on the shared terrain and the
    /// existing strategic view. Any Debug.LogError or exception fails a test.
    /// </summary>
    public class AstraPlayModeTests
    {
        internal const string DemoScene = "Assets/Art/Astra/AstraDemo.unity";
        internal const string SandboxScene = "Assets/_AirRTS/Scenes/Sandbox_8km.unity";

        internal static IEnumerator Load(string path)
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Demo_StartsWithSixAircraftAndNoErrors()
        {
            yield return Load(DemoScene);
            var demo = Object.FindAnyObjectByType<AstraDemo>();
            Assert.IsNotNull(demo, "AstraDemo component missing from demo scene");
            Assert.IsTrue(demo.enabled, "AstraDemo disabled itself (prefabs missing?)");
            Assert.AreEqual(6, demo.Fleet.Count);
            Assert.AreEqual(2, CountHostile(demo));
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsNotNull(Camera.main, "Demo camera missing");
        }

        static int CountHostile(AstraDemo demo)
        {
            int n = 0;
            foreach (var f in demo.Fleet) if (f.hostile) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator Demo_SpawnAddsAircraft()
        {
            yield return Load(DemoScene);
            var demo = Object.FindAnyObjectByType<AstraDemo>();
            var f = demo.Spawn(2, new Vector3(0, 500, 0), true);
            yield return null;
            Assert.AreEqual(7, demo.Fleet.Count);
            Assert.IsNotNull(f.model);
            Assert.AreEqual(6, f.ammo);
        }

        [UnityTest]
        public IEnumerator Demo_EveryEffectPlaysAndCleansUp()
        {
            yield return Load(DemoScene);
            var demo = Object.FindAnyObjectByType<AstraDemo>();
            var target = demo.Fleet[0].model;
            int kinds = System.Enum.GetValues(typeof(AstraEffect)).Length;
            for (int i = 0; i < kinds; i++) demo.Preview((AstraEffect)i, target);
            yield return null;
            var player = Object.FindAnyObjectByType<AstraEffectPlayer>();
            Assert.IsNotNull(player);
            Assert.AreEqual(kinds, player.transform.childCount, "one effect object per kind");
            Assert.AreEqual(kinds, player.GetComponentsInChildren<ParticleSystem>().Length);
            yield return new WaitForSeconds(9f);
            Assert.AreEqual(0, player.transform.childCount, "effects left behind");
        }

        [UnityTest]
        public IEnumerator Effects_NullTargetIsIgnored()
        {
            var go = new GameObject("fx");
            var player = go.AddComponent<AstraEffectPlayer>();
            player.Preview(AstraEffect.Explosion, null);
            yield return null;
            Assert.AreEqual(0, go.transform.childCount);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Sandbox_BridgeFliesAircraftAboveSharedTerrain()
        {
            yield return Load(SandboxScene);
            var bootstrap = Object.FindAnyObjectByType<SandboxBootstrap>();
            var bridge = Object.FindAnyObjectByType<AstraSandboxBridge>();
            Assert.IsNotNull(bridge, "AstraVisuals missing from the sandbox scene");
            Assert.AreEqual(6, bridge.AircraftList.Count);

            var before = new Vector3[bridge.AircraftList.Count];
            for (int i = 0; i < before.Length; i++) before[i] = bridge.AircraftList[i].Model.position;
            yield return new WaitForSeconds(1f);

            for (int i = 0; i < before.Length; i++)
            {
                var a = bridge.AircraftList[i];
                var p = a.Model.position;
                float ground = bootstrap.Terrain.GetHeight(p.x, p.z);
                Assert.AreEqual(ground + 350f, p.y, 1f, $"{a.Model.name} altitude");
                Assert.Greater(Vector3.Distance(before[i], p), 20f, $"{a.Model.name} is hovering");
                Vector2 home = bootstrap.Map.GetStartArea(a.Faction);
                Assert.Less(Vector2.Distance(home, new Vector2(p.x, p.z)), 1000f, $"{a.Model.name} left its area");
            }
            Assert.AreEqual(4, Count(bridge, 0));
            Assert.AreEqual(2, Count(bridge, 1));
            foreach (var a in bridge.AircraftList)
                Assert.IsNotNull(AstraUnitCatalog.GddUnitId(a.Type), $"{a.Model.name} has no GDD unit");
        }

        static int Count(AstraSandboxBridge b, int faction)
        {
            int n = 0;
            foreach (var a in b.AircraftList) if (a.Faction == faction) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator Sandbox_SymbolsFollowTheStrategicView()
        {
            yield return Load(SandboxScene);
            var bootstrap = Object.FindAnyObjectByType<SandboxBootstrap>();
            var bridge = Object.FindAnyObjectByType<AstraSandboxBridge>();
            RTSCameraController cam = bootstrap.CameraController;
            cam.ReadDeviceInput = false;
            foreach (var a in bridge.AircraftList) Assert.IsFalse(a.Marker.activeSelf, "symbol shown in normal view");

            cam.Step(new CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { cam.Step(default, 1f / 30f); yield return null; }
            Assert.IsTrue(bootstrap.StrategicView.ShowingStrategic);
            foreach (var a in bridge.AircraftList) Assert.IsTrue(a.Marker.activeSelf, "symbol hidden in strategic view");

            cam.Step(new CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { cam.Step(default, 1f / 30f); yield return null; }
            Assert.IsFalse(bootstrap.StrategicView.ShowingStrategic);
            foreach (var a in bridge.AircraftList) Assert.IsFalse(a.Marker.activeSelf);
        }

        [UnityTest]
        public IEnumerator Sandbox_MissileEffectUsesOneRound()
        {
            yield return Load(SandboxScene);
            var bridge = Object.FindAnyObjectByType<AstraSandboxBridge>();
            var lead = bridge.AircraftList[0];
            int ammo = lead.Ammo;
            bridge.PlayEffect(AstraEffect.Missile);
            yield return null;
            Assert.AreEqual(ammo - 1, lead.Ammo);
            Assert.AreEqual(1, bridge.Effects.transform.childCount);
        }
    }
}
#endif
