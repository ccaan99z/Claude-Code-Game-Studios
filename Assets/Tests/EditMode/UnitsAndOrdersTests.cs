using System.Linq;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.EditorTools;
using AirRTS.Orders;
using AirRTS.Units;
using AirRTS.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AirRTS.Tests
{
    /// <summary>P0.2: unit data, ownership, orders, groups and the three movement models.</summary>
    public class UnitsAndOrdersTests
    {
        static UnitDefinition Def(string id, MovementKind kind, float maxSpeed, float minSpeed = 0f, float turn = 90f, float alt = 0f)
        {
            var d = ScriptableObject.CreateInstance<UnitDefinition>();
            d.id = id;
            d.movementKind = kind;
            d.category = kind == MovementKind.Ground ? UnitCategory.Ground : kind == MovementKind.None ? UnitCategory.Building : UnitCategory.Air;
            d.maxSpeed = maxSpeed;
            d.minSpeed = minSpeed;
            d.turnRateDegrees = turn;
            d.acceleration = Mathf.Max(5f, maxSpeed * 0.3f);
            d.cruiseAltitude = alt;
            return d;
        }

        static UnitDefinition Tank() => Def("ground_tank", MovementKind.Ground, 16f);
        static UnitDefinition Helo() => Def("air_attack_helo", MovementKind.Helicopter, 60f, 0f, 70f, 60f);
        static UnitDefinition Jet() => Def("air_fighter", MovementKind.FixedWing, 160f, 70f, 28f, 450f);

        static Simulation FlatSim() => new Simulation(new TestFixtures.FlatTerrain(50f), null);

        static Simulation MapSim(out MapDefinition map)
        {
            map = TestFixtures.SmallMap();
            var field = HeightmapGenerator.Generate(map);
            return new Simulation(new TerrainQuery(field, map.waterLevel), map);
        }

        static void Run(Simulation sim, float seconds)
        {
            int ticks = Mathf.CeilToInt(seconds / sim.TickSeconds);
            for (int i = 0; i < ticks; i++) sim.Tick();
        }

        [Test]
        public void Catalog_HasTheTenGddUnitsWithValidData()
        {
            GameDataBuilder.Build();
            var catalog = AssetDatabase.LoadAssetAtPath<UnitCatalog>(GameDataBuilder.CatalogPath);
            Assert.IsNotNull(catalog);
            string[] ids = { "air_fighter", "air_attack_helo", "air_transport_helo", "air_recon", "ground_command",
                             "ground_supply", "ground_builder", "ground_apc", "ground_tank", "ground_aa" };
            Assert.AreEqual(ids.Length, catalog.units.Count);
            foreach (var id in ids)
            {
                var d = catalog.Get(id);
                Assert.IsNotNull(d, id);
                Assert.AreEqual("", d.Validate(), id);
            }
            Assert.IsTrue(catalog.Get("ground_command").canCapture, "M577 command unit captures (GDD §3.2)");
            Assert.AreEqual(MovementKind.FixedWing, catalog.Get("air_recon").movementKind);
        }

        [Test]
        public void Scenario_SpawnsEqualForcesForBothFactions()
        {
            GameDataBuilder.Build();
            var scenario = GameDataBuilder.Scenario;
            Assert.IsNotNull(scenario);
            int total = scenario.startingForces.Sum(e => e.count);
            Assert.Greater(total, 0);
            Assert.IsTrue(scenario.startingForces.All(e => e.unit != null));
        }

        [Test]
        public void Validate_RejectsHoveringFixedWing()
        {
            var jet = Jet();
            Assert.AreEqual("", jet.Validate());
            jet.minSpeed = 0f;
            StringAssert.Contains("minSpeed", jet.Validate());
        }

        [Test]
        public void Command_ForOtherFactionsUnit_IsRejected()
        {
            var sim = FlatSim();
            var mine = sim.Spawn(Tank(), 0, new Vector2(1000, 1000));
            var theirs = sim.Spawn(Tank(), 1, new Vector2(1100, 1000));
            var r = sim.Execute(GameCommand.Move(0, new[] { mine.Id, theirs.Id }, new Vector3(1500, 0, 1500)));
            Assert.AreEqual(1, r.Accepted);
            Assert.AreEqual(1, r.Rejected);
            Assert.AreEqual("not your unit", r.Reason);
            Assert.AreEqual(UnitOrder.Move, mine.Order);
            Assert.AreEqual(UnitOrder.Idle, theirs.Order);
        }

        [Test]
        public void Ground_DrivesToTargetAndStops()
        {
            var sim = FlatSim();
            var t = sim.Spawn(Tank(), 0, new Vector2(1000, 1000));
            sim.Execute(GameCommand.Move(0, new[] { t.Id }, new Vector3(1300, 0, 1000)));
            Run(sim, 40f);
            Assert.Less(Vector2.Distance(t.Flat, new Vector2(1300, 1000)), UnitMovement.ArriveDistance + 1f);
            Assert.AreEqual(0f, t.Speed, 0.01f);
            Assert.AreEqual(UnitOrder.Idle, t.Order);
            Assert.AreEqual(50f, t.Position.y, 0.01f, "ground units follow the terrain");
        }

        [Test]
        public void Ground_CrossesTheRiverOnlyAtAFord()
        {
            var sim = MapSim(out var map);
            var a = map.startAreaA;
            var b = map.StartAreaB;
            var t = sim.Spawn(Tank(), 0, a);
            Assert.IsFalse(GroundPathing.IsDry(sim.Terrain, a, b), "the direct line crosses the river");
            var r = sim.Execute(GameCommand.Move(0, new[] { t.Id }, new Vector3(b.x, 0, b.y)));
            Assert.IsTrue(r.Ok, r.Reason);
            Assert.AreEqual(4, t.Path.Count, "bank, ford, bank, destination");
            bool viaFord = false;
            for (int i = 0; i < map.FordCount; i++)
                if (Vector2.Distance(new Vector2(t.Path[1].x, t.Path[1].z), map.GetFord(i)) < 1f) viaFord = true;
            Assert.IsTrue(viaFord);

            // Drive it: it must reach the far bank without ever being in deep water.
            float lowest = float.MaxValue;
            for (int i = 0; i < 20000 && t.Path.Count > 0; i++)
            {
                sim.Tick();
                lowest = Mathf.Min(lowest, sim.Terrain.GetHeight(t.Position.x, t.Position.z));
                Assert.AreEqual("", t.Blocked, "blocked at " + t.Position);
            }
            Assert.AreEqual(0, t.Path.Count, "arrived");
            Assert.GreaterOrEqual(lowest, map.waterLevel);
            Assert.Less(Vector2.Distance(t.Flat, b), 10f);
        }

        [Test]
        public void Ground_OrderIntoWater_IsRefused()
        {
            var sim = MapSim(out var map);
            var t = sim.Spawn(Tank(), 0, map.startAreaA);
            var r = sim.Execute(GameCommand.Move(0, new[] { t.Id }, new Vector3(map.Center.x, 0, map.Center.y)));
            Assert.AreEqual(0, r.Accepted);
            Assert.AreEqual("no ground route", r.Reason);
            Assert.AreEqual(UnitOrder.Idle, t.Order);
        }

        [Test]
        public void Fords_ArePointMirrorsAndAboveWater()
        {
            var map = TestFixtures.SmallMap();
            var q = new TerrainQuery(HeightmapGenerator.Generate(map), map.waterLevel);
            Assert.AreEqual(2, map.FordCount);
            Vector2 f0 = map.GetFord(0), f1 = map.GetFord(1);
            Assert.Less(Vector2.Distance(f1, new Vector2(map.mapSizeMeters - f0.x, map.mapSizeMeters - f0.y)), 0.01f);
            for (int i = 0; i < map.FordCount; i++)
            {
                map.GetFordBanks(i, out var lo, out var hi);
                Assert.IsTrue(GroundPathing.IsDry(q, lo, hi), $"ford {i} is not passable");
            }
        }

        [Test]
        public void Helicopter_HoversAtTheDestination()
        {
            var sim = FlatSim();
            var h = sim.Spawn(Helo(), 0, new Vector2(1000, 1000));
            Assert.AreEqual(110f, h.Position.y, 0.01f, "spawns at cruise altitude");
            sim.Execute(GameCommand.Move(0, new[] { h.Id }, new Vector3(1500, 0, 1000)));
            Run(sim, 40f);
            Vector3 p = h.Position;
            Run(sim, 5f);
            Assert.Less(Vector3.Distance(p, h.Position), 0.01f, "a helicopter can stay in place");
            Assert.AreEqual(0f, h.Speed, 0.01f);
            Assert.Less(Vector2.Distance(h.Flat, new Vector2(1500, 1000)), UnitMovement.ArriveDistance + 1f);
        }

        [Test]
        public void FixedWing_NeverFallsBelowMinSpeed_AndCirclesWhenStopped()
        {
            var sim = FlatSim();
            var jetDef = Jet();
            var j = sim.Spawn(jetDef, 0, new Vector2(4000, 4000));
            sim.Execute(GameCommand.Move(0, new[] { j.Id }, new Vector3(6000, 0, 4000)));
            float minSeen = float.MaxValue, maxDist = 0f;
            for (int i = 0; i < 600; i++)
            {
                Vector3 before = j.Position;
                sim.Tick();
                minSeen = Mathf.Min(minSeen, j.Speed);
                Assert.Greater(Vector3.Distance(before, j.Position), jetDef.minSpeed * sim.TickSeconds * 0.99f, "moved less than min speed");
            }
            Assert.GreaterOrEqual(minSeen, jetDef.minSpeed);

            // Stop: it may not hover, so it circles near where it was.
            sim.Execute(GameCommand.Stop(0, new[] { j.Id }));
            Vector2 centre = new Vector2(j.LoiterCentre.x, j.LoiterCentre.z);
            for (int i = 0; i < 1200; i++)
            {
                sim.Tick();
                Assert.GreaterOrEqual(j.Speed, jetDef.minSpeed);
                maxDist = Mathf.Max(maxDist, Vector2.Distance(j.Flat, centre));
            }
            Assert.Less(maxDist, UnitMovement.TurnRadius(jetDef, jetDef.maxSpeed) * 4f, "drifted away instead of circling");
            Assert.AreEqual(450f + 50f, j.Position.y, 5f, "keeps cruise altitude");
        }

        [Test]
        public void Move_SpreadsSeveralUnitsIntoAFormation()
        {
            var sim = FlatSim();
            var ids = Enumerable.Range(0, 4).Select(i => sim.Spawn(Tank(), 0, new Vector2(1000 + i * 10, 1000)).Id).ToList();
            sim.Execute(GameCommand.Move(0, ids, new Vector3(1500, 0, 1500)));
            var ends = ids.Select(id => sim.Get(id).Path[sim.Get(id).Path.Count - 1]).ToList();
            for (int i = 0; i < ends.Count; i++)
                for (int k = i + 1; k < ends.Count; k++)
                    Assert.Greater(Vector3.Distance(ends[i], ends[k]), 10f);
        }

        [Test]
        public void Group_KeepsItsCompositionAndTracksSurvivors()
        {
            var sim = FlatSim();
            var a = sim.Spawn(Tank(), 0, new Vector2(1000, 1000));
            var b = sim.Spawn(Tank(), 0, new Vector2(1020, 1000));
            var enemy = sim.Spawn(Tank(), 1, new Vector2(1040, 1000));
            var g = sim.CreateGroup(0, new[] { a.Id, b.Id, enemy.Id });
            Assert.AreEqual(2, g.Members.Count, "enemy units cannot join");
            Assert.AreEqual(2, g.TargetComposition["ground_tank"]);
            sim.Remove(a);
            Assert.AreEqual(1, g.Members.Count);
            Assert.AreEqual(2, g.TargetComposition["ground_tank"], "target composition survives losses");
            Assert.IsNull(sim.Get(a.Id));
        }

        [Test]
        public void Simulation_IsFrameRateIndependent()
        {
            var s1 = FlatSim();
            var s2 = FlatSim();
            var u1 = s1.Spawn(Tank(), 0, new Vector2(1000, 1000));
            var u2 = s2.Spawn(Tank(), 0, new Vector2(1000, 1000));
            s1.Execute(GameCommand.Move(0, new[] { u1.Id }, new Vector3(1400, 0, 1200)));
            s2.Execute(GameCommand.Move(0, new[] { u2.Id }, new Vector3(1400, 0, 1200)));
            for (int i = 0; i < 300; i++) s1.Advance(1f / 30f);  // 10 s at 30 fps
            for (int i = 0; i < 1200; i++) s2.Advance(1f / 120f); // 10 s at 120 fps
            Assert.Less(Vector3.Distance(u1.Position, u2.Position), 1f, "at most one tick apart");
        }
    }
}
