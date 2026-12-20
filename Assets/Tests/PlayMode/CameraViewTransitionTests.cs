using System.Collections;
using AirRTS.CameraSystem;
using AirRTS.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    public class CameraViewTransitionTests
    {
        private sealed class Flat : ITerrainQuery
        {
            public float MapSize => 8000f;
            public float WaterLevel => 0f;
            public float GetHeight(float worldX, float worldZ) => 50f;
        }

        private GameObject _go;
        private RTSCameraController _controller;
        private StrategicViewController _view;
        private GameObject _normalLayer;
        private GameObject _strategicLayer;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestCamera");
            _go.AddComponent<Camera>();
            _controller = _go.AddComponent<RTSCameraController>();
            _controller.ReadDeviceInput = false;
            _view = _go.AddComponent<StrategicViewController>();
            _normalLayer = new GameObject("Normal");
            _strategicLayer = new GameObject("Strategic");
            _view.Configure(new Terrain[0], new[] { _normalLayer }, new[] { _strategicLayer });

            var settings = ScriptableObject.CreateInstance<CameraSettings>();
            _controller.Initialize(settings, new Flat());
            _controller.JumpTo(new Vector2(2000f, 3000f));
            _controller.SetHeightImmediate(500f);
            _view.Initialize(_controller);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_go);
            Object.Destroy(_normalLayer);
            Object.Destroy(_strategicLayer);
        }

        [UnityTest]
        public IEnumerator ZoomingOut_EntersStrategicView_AndKeepsFocus()
        {
            Vector2 focus = _controller.Focus;
            for (int i = 0; i < 120 && !_controller.IsStrategic; i++)
            {
                _controller.Step(new CameraInput { ZoomNotches = -3f }, 1f / 30f);
                yield return null;
            }
            Assert.IsTrue(_controller.IsStrategic, $"Still normal at height {_controller.Height}");
            Assert.IsTrue(_view.ShowingStrategic);
            Assert.IsTrue(_strategicLayer.activeSelf);
            Assert.IsFalse(_normalLayer.activeSelf);
            Assert.AreEqual(focus, _controller.Focus);
        }

        [UnityTest]
        public IEnumerator ToggleKey_RoundTripsBetweenViews_AtSameFocus()
        {
            Vector2 focus = _controller.Focus;
            _controller.Step(new CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { _controller.Step(default, 1f / 30f); yield return null; }
            Assert.IsTrue(_controller.IsStrategic);

            _controller.Step(new CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { _controller.Step(default, 1f / 30f); yield return null; }
            Assert.IsFalse(_controller.IsStrategic);
            Assert.AreEqual(focus, _controller.Focus);
            Assert.IsTrue(_normalLayer.activeSelf);
        }

        [UnityTest]
        public IEnumerator Panning_MovesFocus_AndStaysInsideMap()
        {
            for (int i = 0; i < 300; i++)
            {
                _controller.Step(new CameraInput { Pan = new Vector2(-1f, -1f) }, 1f / 30f);
                yield return null;
            }
            Assert.That(_controller.Focus.x, Is.InRange(0f, 8000f));
            Assert.That(_controller.Focus.y, Is.InRange(0f, 8000f));
            Assert.Less(_controller.Focus.x + _controller.Focus.y, 5000f);
        }

        [UnityTest]
        public IEnumerator ZoomingIn_StopsAtMinimumHeight()
        {
            for (int i = 0; i < 200; i++)
            {
                _controller.Step(new CameraInput { ZoomNotches = 5f }, 1f / 30f);
                yield return null;
            }
            Assert.AreEqual(_controller.Settings.minHeight, _controller.Height, 0.05f);
            Assert.GreaterOrEqual(_controller.transform.position.y, 50f + _controller.Settings.groundClearance);
        }
    }
}
