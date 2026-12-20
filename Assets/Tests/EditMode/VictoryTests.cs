using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class VictoryTests
    {
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void FirstResultSticksAndHqBreaksScoringTie(bool destroy, bool score)
        {
            var sim = new Simulation(new TestFixtures.FlatTerrain(0), null);
            var def = ScriptableObject.CreateInstance<BuildingDefinition>();
            def.id = "command_center";
            def.maxHp = 100;
            var hq = sim.PlaceBuilding(def, 1, new Footprint(Vector2.one * 500, Vector2.one * 40, 0));
            int calls = 0;
            sim.MatchEnded += (winner, reason) =>
            {
                calls++;
                Assert.AreEqual(destroy ? 0 : 1, winner);
                Assert.AreEqual(destroy ? "hq destroyed" : "victory points", reason);
            };
            sim.VictoryPoints[1] = 999;
            sim.Tick();
            Assert.AreEqual(-1, sim.Winner);
            if (score) sim.VictoryPoints[1]++;
            if (destroy) hq.Hp = 0;
            sim.Tick();
            Assert.AreEqual(1, calls);
            hq.Hp = 0;
            sim.VictoryPoints[0] = sim.VictoryPoints[1] = 1100;
            sim.Tick();
            Assert.AreEqual(1, calls);
            Assert.AreEqual(destroy ? 0 : 1, sim.Winner);
            Assert.AreEqual(destroy ? "hq destroyed" : "victory points", sim.WinReason);
            Object.DestroyImmediate(def);
        }

        [TestCase(73)]
        [TestCase(219)]
        public void SightMatchesExhaustiveTerrainQueries(int seed)
        {
            var terrain = new TestFixtures.BlockTerrain { Block = Rect.MinMaxRect(3900,0,4100,8000), BlockHeight = 100 };
            var sim = new Simulation(terrain, null);
            var rng = new System.Random(seed);
            var def = ScriptableObject.CreateInstance<UnitDefinition>();
            def.movementKind = MovementKind.Ground;
            def.maxHp = 100;
            def.sightRange = 950;
            for (int i = 0; i < 100; i++)
                sim.Spawn(def, i % 2, new Vector2(rng.Next(8000), rng.Next(8000)));
            var tower = ScriptableObject.CreateInstance<BuildingDefinition>();
            tower.id = "test_tower";
            tower.height = 20;
            tower.sightRange = 1250;
            tower.maxHp = 100;
            for (int f = 0; f < 2; f++)
                sim.PlaceBuilding(tower, f, new Footprint(new Vector2(3650 + 700 * f, 4000), Vector2.one * 40, 0));
            sim.RefreshVisibility();
            foreach (var target in sim.Units)
            {
                int f = 1 - target.Faction;
                bool expected = false;
                Vector3 aim = target.Position + Vector3.up * 2;
                foreach (var viewer in sim.Units)
                    if (viewer.Faction == f && Vector3.Distance(viewer.Position, aim) <= def.sightRange &&
                        Simulation.HasLineOfSight(terrain, viewer.Position + Vector3.up * 3, aim))
                    { expected = true; break; }
                foreach (var building in sim.Buildings)
                    if (building.Faction == f && Vector3.Distance(building.Position, aim) <= tower.sightRange &&
                        Simulation.HasLineOfSight(terrain, building.Position + Vector3.up * 22, aim))
                        expected = true;
                Assert.AreEqual(expected, sim.IsVisible(f, target.Id), target.Position.ToString());
            }
            Object.DestroyImmediate(tower);
            Object.DestroyImmediate(def);
        }
    }
}
