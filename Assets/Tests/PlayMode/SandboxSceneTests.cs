#if UNITY_EDITOR
using System.Collections;
using AirRTS.CameraSystem;
using AirRTS.Core;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    /// <summary>Integration checks on the generated Sandbox_8km scene.</summary>
    public class SandboxSceneTests
    {
        private const string ScenePath = "Assets/_AirRTS/Scenes/Sandbox_8km.unity";

        private static IEnumerator LoadSandbox()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sandbox_HasFourSeamlessTilesCoveringEightKilometres()
        {
            yield return LoadSandbox();
            var bootstrap = Object.FindAnyObjectByType<SandboxBootstrap>();
            Assert.IsNotNull(bootstrap, "SandboxBootstrap missing");
            var terrains = Terrain.activeTerrains;
            Assert.AreEqual(4, terrains.Length);
            Bounds b = new Bounds(terrains[0].transform.position, Vector3.zero);
            foreach (var t in terrains)
            {
                b.Encapsulate(t.transform.position);
                b.Encapsulate(t.transform.position + t.terrainData.size);
            }
            Assert.AreEqual(0f, b.min.x, 0.01f);
            Assert.AreEqual(8000f, b.max.x, 0.01f);
            Assert.AreEqual(8000f, b.max.z, 0.01f);
            Assert.AreEqual(bootstrap.Map.startAreaHeight,
                bootstrap.Terrain.GetHeight(bootstrap.Map.startAreaA.x, bootstrap.Map.startAreaA.y), 0.5f);
            Assert.AreEqual(bootstrap.Map.startAreaHeight,
                bootstrap.Terrain.GetHeight(bootstrap.Map.StartAreaB.x, bootstrap.Map.StartAreaB.y), 0.5f);
        }

        [UnityTest]
        public IEnumerator Sandbox_StrategicToggle_PreservesFocusAndHidesTerrain()
        {
            yield return LoadSandbox();
            var bootstrap = Object.FindAnyObjectByType<SandboxBootstrap>();
            RTSCameraController cam = bootstrap.CameraController;
            cam.ReadDeviceInput = false;
            Vector2 focus = cam.Focus;
            Assert.IsFalse(cam.IsStrategic);

            cam.Step(new CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { cam.Step(default, 1f / 30f); yield return null; }

            Assert.IsTrue(cam.IsStrategic);
            Assert.AreEqual(focus, cam.Focus);
            foreach (var t in Terrain.activeTerrains)
                Assert.IsFalse(t.drawHeightmap, $"{t.name} still drawn in strategic view");
            Assert.IsTrue(bootstrap.StrategicView.ShowingStrategic);
        }
    }
}
#endif
