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
    /// <summary>P0.2 in the real sandbox scene: forces, views, selection, orders, HUD.</summary>
    public class SandboxMatchTests
    {
        const string ScenePath = "Assets/_AirRTS/Scenes/Sandbox_8km.unity";

        static IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            for (int i = 0; i < 3; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Match_SpawnsMirroredForcesWithViews()
        {
            yield return Load();
            var session = Object.FindAnyObjectByType<GameSession>();
            Assert.IsNotNull(session);
            var a = session.Sim.UnitsOf(0).ToList();
            var b = session.Sim.UnitsOf(1).ToList();
            Assert.Greater(a.Count, 10);
            Assert.AreEqual(a.Count, b.Count);
            Assert.AreEqual(session.Sim.Units.Count, session.Views.Count());
            var map = session.Bootstrap.Map;
            foreach (var u in a)
            {
                // The matching B unit sits at the point mirror.
                var mirror = new Vector2(map.mapSizeMeters - u.Position.x, map.mapSizeMeters - u.Position.z);
                Assert.IsTrue(b.Any(x => x.Def == u.Def && Vector2.Distance(x.Flat, mirror) < 1f), $"{u.Def.id} has no mirror");
            }
            foreach (var u in session.Sim.Units)
            {
                float ground = session.Sim.Terrain.GetHeight(u.Position.x, u.Position.z);
                if (u.Def.IsAir) Assert.Greater(u.Position.y, ground + 20f, u.Def.id);
                else Assert.AreEqual(ground, u.Position.y, 0.5f, u.Def.id);
            }
        }

        [UnityTest]
        public IEnumerator Selection_OnlyOwnUnits_AndMoveOrderMovesThem()
        {
            yield return Load();
            var session = Object.FindAnyObjectByType<GameSession>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            sel.ReadDeviceInput = false;
            session.Bootstrap.CameraController.ReadDeviceInput = false;
            yield return null;

            // A full-screen box selects only the controlled faction's units.
            sel.SelectInRect(new Rect(0, 0, Screen.width, Screen.height), false);
            Assert.Greater(sel.Selected.Count, 0);
            Assert.IsTrue(sel.SelectedUnits.All(u => u.Faction == sel.ControlledFaction));

            var tanks = session.Sim.UnitsOf(0).Where(u => u.Def.id == "ground_tank").Select(u => u.Id).ToList();
            sel.SetSelection(tanks);
            var start = session.Sim.Get(tanks[0]).Position;
            var r = sel.Issue(GameCommand.Move(sel.ControlledFaction, sel.Selected, start + new Vector3(150, 0, 150)));
            Assert.AreEqual(tanks.Count, r.Accepted);
            yield return new WaitForSeconds(3f);
            Assert.Greater(Vector3.Distance(start, session.Sim.Get(tanks[0]).Position), 1f, "tank did not move");

            // Ordering the other side's units while controlling A is refused.
            var enemy = session.Sim.UnitsOf(1).First().Id;
            var refused = sel.Issue(GameCommand.Move(0, new[] { enemy }, start));
            Assert.AreEqual(0, refused.Accepted);
            StringAssert.Contains("reddedildi", sel.LastMessage);

            sel.SetControlledFaction(1, false);
            Assert.AreEqual(0, sel.Selected.Count, "switching side clears the selection");
            sel.SetSelection(new[] { enemy });
            Assert.AreEqual(1, sel.Selected.Count);
        }

        [UnityTest]
        public IEnumerator Groups_AndHud_ShowTheSelection()
        {
            yield return Load();
            var session = Object.FindAnyObjectByType<GameSession>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var hud = Object.FindAnyObjectByType<GameHud>();
            sel.ReadDeviceInput = false;
            var helos = session.Sim.UnitsOf(0).Where(u => u.Def.id == "air_attack_helo").Select(u => u.Id).ToList();
            sel.SetSelection(helos);
            sel.AssignGroup(3);
            sel.SetSelection(new UnitId[0]);
            sel.SelectGroup(3);
            CollectionAssert.AreEquivalent(helos, sel.Selected);
            yield return null;
            StringAssert.Contains("Seçili: 2", hud.SelectionText);
            StringAssert.Contains("Kontrol", hud.TopText);
        }

        [UnityTest]
        public IEnumerator GroundUnitsAndHelicopters_UseTheCodexModelsInTeamColour()
        {
            yield return Load();
            var session = Object.FindAnyObjectByType<GameSession>();
            foreach (var id in new[] { "ground_tank", "ground_builder", "air_attack_helo", "air_transport_helo" })
                for (int f = 0; f < 2; f++)
                {
                    var v = session.Views.First(x => x.State.Def.id == id && x.State.Faction == f);
                    Assert.IsNotNull(v.Model.transform.Find("Body"), id + " is not the Codex model");
                    bool team = v.Model.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)
                        .Any(m => m != null && m.name == "TeamColor " + f);
                    Assert.IsTrue(team, $"{id} faction {f} not in team colour");
                }
            var helo = session.Views.First(x => x.State.Def.id == "air_attack_helo");
            var rotor = helo.Model.GetComponentsInChildren<Transform>().First(t => t.name == "MainRotor");
            var before = rotor.localRotation;
            yield return null;
            yield return null;
            Assert.AreNotEqual(before, rotor.localRotation, "main rotor spins");
        }

        [UnityTest]
        public IEnumerator StrategicView_ShowsSymbolsInsteadOfModels()
        {
            yield return Load();
            var session = Object.FindAnyObjectByType<GameSession>();
            var cam = session.Bootstrap.CameraController;
            cam.ReadDeviceInput = false;
            var view = session.Views.First();
            Assert.IsTrue(view.Model.activeSelf);
            Assert.IsFalse(view.Symbol.activeSelf);
            cam.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { cam.Step(default, 1f / 30f); yield return null; }
            Assert.IsFalse(view.Model.activeSelf);
            Assert.IsTrue(view.Symbol.activeSelf);
        }
    }
}
#endif
