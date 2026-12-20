#if UNITY_EDITOR
using System.Collections;
using AirRTS.CameraSystem;
using AirRTS.Core;
using AirRTS.Units;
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

        static UnitView FirstView(GameSession session, string unitId, int faction)
        {
            foreach (var v in session.Views)
                if (v.State.Def.id == unitId && v.State.Faction == faction) return v;
            return null;
        }

        [UnityTest]
        public IEnumerator Sandbox_FighterAndReconUseAstraModelsWithTeamStripes()
        {
            yield return Load(SandboxScene);
            var session = Object.FindAnyObjectByType<GameSession>();
            Assert.IsNotNull(Object.FindAnyObjectByType<AstraSandboxBridge>(), "AstraVisuals missing from the sandbox scene");
            foreach (var id in new[] { "air_fighter", "air_recon" })
                for (int f = 0; f < 2; f++)
                {
                    var v = FirstView(session, id, f);
                    Assert.IsNotNull(v, $"{id} faction {f} not spawned");
                    Assert.IsNotNull(v.Model.GetComponentInChildren<LODGroup>(), $"{id} is not using the Astra model");
                    bool tinted = false;
                    foreach (var r in v.Model.GetComponentsInChildren<Renderer>())
                        foreach (var m in r.sharedMaterials)
                            if (m != null && m.name == "Stripe " + f) tinted = true;
                    Assert.IsTrue(tinted, $"{id} faction {f} stripe not tinted");
                }
            // Other types keep the grey-box models.
            Assert.IsNull(FirstView(session, "ground_tank", 0).Model.GetComponentInChildren<LODGroup>());
        }

        [UnityTest]
        public IEnumerator Sandbox_EffectKeysPlayOnAnOwnAircraft()
        {
            yield return Load(SandboxScene);
            var bridge = Object.FindAnyObjectByType<AstraSandboxBridge>();
            yield return null;
            bridge.PlayEffect(AstraEffect.Missile);
            yield return null;
            Assert.AreEqual(1, bridge.Effects.transform.childCount);
        }
    }
}
#endif
