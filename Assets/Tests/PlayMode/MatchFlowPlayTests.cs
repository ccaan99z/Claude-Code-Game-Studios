#if UNITY_EDITOR
using System.Collections;
using AirRTS.Core;
using AirRTS.InputControl;
using AirRTS.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    public class MatchFlowPlayTests
    {
        [UnityTest]
        public IEnumerator SandboxContinuesAfterVictory()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sim = session.Sim;
            var camera = session.Bootstrap.CameraController;
            camera.ReadDeviceInput = false;
            var selection = Object.FindAnyObjectByType<SelectionController>();
            selection.ReadDeviceInput = false;
            var menu = Object.FindAnyObjectByType<HudMenu>();
            var map = Object.FindAnyObjectByType<HudMinimap>();
            Assert.IsNotNull(map);
            camera.JumpTo(Vector2.one * 500);
            map.Click(RectTransformUtility.WorldToScreenPoint(null, map.transform.position));
            Assert.Less(Vector2.Distance(camera.Focus, session.Bootstrap.Map.Center), 5);
            int money = sim.Economy[0].Money;
            selection.AddSandboxMoney();
            Assert.AreEqual(money + 5000, sim.Economy[0].Money);
            session.TimeScale = 2;
            menu.TogglePause();
            Assert.AreEqual(0, session.TimeScale);
            menu.TogglePause();
            Assert.AreEqual(2, session.TimeScale);
            sim.Headquarters(1).Hp = 0;
            sim.Tick();
            yield return null;
            StringAssert.StartsWith("Zafer!", menu.Title);
            menu.PressContinue();
            Assert.IsEmpty(menu.Title);
            long tick = sim.TickCount;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.Greater(sim.TickCount, tick);
            Assert.IsEmpty(menu.Title);
        }
    }
}
#endif
