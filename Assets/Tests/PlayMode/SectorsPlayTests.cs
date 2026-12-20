#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    public class SectorsPlayTests
    {
        [UnityTest]
        public IEnumerator SandboxCommandCapturesNearestSectorAndEarnsIncome()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            session.TimeScale = 0;
            var sim = session.Sim;
            Assert.AreEqual(12, sim.Sectors.Count);
            for (int f = 0; f < 2; f++)
            {
                var home = sim.SectorAt(sim.Headquarters(f).Area.Centre);
                Assert.AreEqual(SectorKind.Base, home.Def.kind);
                Assert.AreEqual(f, home.Owner);
                Assert.IsTrue(sim.Connected[f].Contains(home));
            }
            var command = sim.UnitsOf(0).First(u => u.Def.id == "ground_command");
            var target = sim.Sectors.Where(s => s.Owner < 0)
                .OrderBy(s => Vector2.Distance(s.Def.point, command.Flat)).First();
            Assert.AreEqual(SectorKind.Economy, target.Def.kind);
            int before = sim.Economy[0].Money;
            var p = target.Def.point;
            var result = sim.Execute(GameCommand.Move(0, new[] { command.Id }, new Vector3(p.x, 0, p.y)));
            Assert.IsTrue(result.Ok, result.Reason);
            for (int i = 0; i < 4000 && target.Owner != 0; i++) sim.Tick();
            Assert.AreEqual(0, target.Owner, command.Blocked);
            for (int i = 0; i < 40; i++) sim.Tick();
            Assert.Greater(sim.Economy[0].Money, before);
            yield return null;
            yield return null;
            StringAssert.Contains($"Gelir: {target.Def.perMinute}/dk", Object.FindAnyObjectByType<GameHud>().TopText);
        }
    }
}
#endif
