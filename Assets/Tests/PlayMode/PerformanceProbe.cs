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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirRTS.Buildings;
using AirRTS.Orders;

namespace AirRTS.Tests
{
    public class PerformanceProbe
    {
        [UnityTest, Explicit]
        public IEnumerator MeasureP07()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sim = session.Sim;
            var camera = session.Bootstrap.CameraController;
            camera.ReadDeviceInput = false;
            session.TimeScale = 1;
            Object.FindAnyObjectByType<SelectionController>().ReadDeviceInput = false;
            var center = session.Bootstrap.Map.Center;
            camera.JumpTo(center);
            camera.SetHeightImmediate(1400);
            var depot = session.BuildingCatalog.Get("ammo_depot");
            for (int f = 0; f < 2; f++)
            {
                var home = sim.Headquarters(f);
                var truck = sim.UnitsOf(f).First(u => u.Def.id == "ground_supply");
                var p = home.Area.Centre + (1 - 2 * f) * new Vector2(-250,-130);
                var dest = sim.PlaceBuilding(depot, f, new Footprint(p, depot.footprint, 0));
                Assert.IsTrue(sim.Execute(GameCommand.SetRoute(f, new[] { truck.Id }, home.Id, dest.Id)).Ok);
            }
            string[] types = { "ground_tank", "ground_aa", "air_attack_helo", "ground_apc" };
            for (int i = 0; sim.Units.Count < 100; i++)
            {
                int f = i % 2, row = i / 2;
                float x = (1 - 2 * f) * (210 + 180 * (row / 8));
                sim.Spawn(session.Catalog.Get(types[row % types.Length]), f,
                    center + new Vector2(x, (row % 8 - 3.5f) * 90), f == 0 ? -90 : 90);
            }
            sim.RefreshVisibility();
            var frames = new List<float>(16384);
            yield return null;
            int initial = sim.Units.Count;
            long first = sim.TickCount, last = first;
            double total = 0, start = Time.realtimeSinceStartupAsDouble;
            do
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000);
                total += session.LastTickMs * (sim.TickCount - last);
                last = sim.TickCount;
            } while (Time.realtimeSinceStartupAsDouble - start < 20);
            Assert.Greater(last, first);
            frames.Sort();
            float avg = frames.Average(), p95 = frames[Mathf.CeilToInt(frames.Count * .95f) - 1];
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../production/qa"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "perf_p07.md"),
                $"# P0.7 sandbox performance\n\nUnity {Application.unityVersion} Editor PlayMode, batch={Application.isBatchMode}, " +
                $"20 real seconds, session speed 1, two supply routes, units {initial} to {sim.Units.Count}.\n\n" +
                $"{Screen.width} × {Screen.height}, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}.\n\n" +
                $"{frames.Count} unscaled frames, mean {avg:F2} ms ({1000 / avg:F1} FPS), p95 {p95:F2} ms. " +
                $"Stopwatch around Advance on ticking frames, mean {total / (last - first):F3} ms per tick over {last - first} ticks. " +
                "Editor and batch rendering costs may differ from the Windows player.\n");
        }
    }
}
#endif
