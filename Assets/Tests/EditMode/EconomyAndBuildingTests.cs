using System.Linq;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.EditorTools;
using AirRTS.Orders;
using AirRTS.Units;
using AirRTS.World;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    /// <summary>P0.3: money, capacity, placement, construction and production queues.</summary>
    public class EconomyAndBuildingTests
    {
        UnitDefinition _tank, _jet, _builder;
        BuildingDefinition _hq, _factory, _hangar, _logistics, _runway;
        BuildingCatalog _catalog;
        GameRules _rules;

        [SetUp]
        public void SetUp()
        {
            _tank = Unit("ground_tank", UnitCategory.Ground, MovementKind.Ground, 500, 2, 10f);
            _builder = Unit("ground_builder", UnitCategory.Ground, MovementKind.Ground, 250, 1, 5f);
            _builder.canBuild = true;
            _jet = Unit("air_fighter", UnitCategory.Air, MovementKind.FixedWing, 900, 2, 10f);
            _jet.minSpeed = 70; _jet.maxSpeed = 160; _jet.cruiseAltitude = 450; _jet.turnRateDegrees = 28;

            _hq = Building("command_center", 0, PlacementKind.Socket, "hq", 40, 40, air: 4, ground: 6, _builder);
            _runway = Building("runway", 0, PlacementKind.Socket, "runway", 110, 720, 0, 0);
            _hangar = Building("hangar", 800, PlacementKind.Socket, "hangar", 50, 60, air: 6, ground: 0, _jet);
            _factory = Building("ground_factory", 1500, PlacementKind.Free, "", 60, 50, 0, 0, _tank);
            _logistics = Building("logistics_center", 900, PlacementKind.Free, "", 50, 40, 0, ground: 10);
            _catalog = ScriptableObject.CreateInstance<BuildingCatalog>();
            _catalog.buildings.AddRange(new[] { _hq, _runway, _hangar, _factory, _logistics });

            _rules = ScriptableObject.CreateInstance<GameRules>();
            _rules.startingMoney = 6000;
            Sock("hq", new Vector2(-160, 160), new Vector2(40, 40), "command_center");
            Sock("runway", new Vector2(32, 0), new Vector2(110, 720), "runway");
            Sock("hangar", new Vector2(150, -230), new Vector2(50, 60), "hangar");
            Sock("hangar", new Vector2(150, -150), new Vector2(50, 60), "");
        }

        void Sock(string kind, Vector2 local, Vector2 size, string starting) =>
            _rules.baseSockets.Add(new GameRules.SocketDef { kind = kind, local = local, size = size, startingBuilding = starting });

        static UnitDefinition Unit(string id, UnitCategory cat, MovementKind kind, int price, int cap, float time)
        {
            var d = ScriptableObject.CreateInstance<UnitDefinition>();
            d.id = id; d.category = cat; d.movementKind = kind; d.price = price; d.capacityCost = cap; d.buildTime = time;
            d.maxSpeed = 16; d.acceleration = 5;
            return d;
        }

        static BuildingDefinition Building(string id, int cost, PlacementKind placement, string socket, float w, float l, int air, int ground, params UnitDefinition[] produces)
        {
            var d = ScriptableObject.CreateInstance<BuildingDefinition>();
            d.id = id; d.cost = cost; d.buildTime = 20; d.placement = placement; d.socketKind = socket;
            d.footprint = new Vector2(w, l); d.airCapacity = air; d.groundCapacity = ground;
            d.produces.AddRange(produces);
            return d;
        }

        /// <summary>Flat world with only faction A's command building at (1000, 1000).</summary>
        Simulation FlatSim(out BuildingState hq)
        {
            var sim = new Simulation(new TestFixtures.FlatTerrain(50f), null);
            sim.SetupEconomy(_rules, _catalog);
            hq = sim.PlaceBuilding(_hq, 0, new Footprint(new Vector2(1000, 1000), _hq.footprint, 0f));
            return sim;
        }

        Simulation MapSim(out MapDefinition map)
        {
            map = TestFixtures.SmallMap();
            var sim = new Simulation(new TerrainQuery(HeightmapGenerator.Generate(map), map.waterLevel), map);
            sim.SetupEconomy(_rules, _catalog);
            return sim;
        }

        static void Run(Simulation sim, float seconds)
        {
            for (int i = 0, n = Mathf.CeilToInt(seconds / sim.TickSeconds); i < n; i++) sim.Tick();
        }

        // ------------------------------------------------------------ ledger

        [Test]
        public void Reserve_PaysAndReservesTogether_OrNotAtAll()
        {
            var e = new FactionEconomy { Money = 600 };
            e.Limit[(int)CapacityKind.Ground] = 3;
            Assert.AreEqual("", e.TryReserve(_tank));
            Assert.AreEqual(100, e.Money);
            Assert.AreEqual(2, e.Reserved[(int)CapacityKind.Ground]);

            Assert.AreEqual("not enough money", e.TryReserve(_tank));
            Assert.AreEqual(100, e.Money);
            Assert.AreEqual(2, e.Reserved[(int)CapacityKind.Ground], "a refused order reserves nothing");

            e.Money = 5000;
            Assert.AreEqual("ground capacity full", e.TryReserve(_tank));
            Assert.AreEqual(5000, e.Money, "a refused order costs nothing");

            e.Refund(_tank);
            Assert.AreEqual(5500, e.Money);
            Assert.AreEqual(0, e.Reserved[(int)CapacityKind.Ground]);
        }

        [Test]
        public void Production_TakesBuildTime_SpawnsAtExit_AndMovesReservationToUse()
        {
            var sim = FlatSim(out _);
            var factory = sim.PlaceBuilding(_factory, 0, new Footprint(new Vector2(1200, 1000), _factory.footprint, 0f));
            var e = sim.Economy[0];
            int money = e.Money;
            var r = sim.Execute(GameCommand.Produce(0, factory.Id, _tank));
            Assert.IsTrue(r.Ok, r.Reason);
            Assert.AreEqual(money - 500, e.Money);
            Assert.AreEqual(2, e.Reserved[1]);
            Assert.AreEqual(0, sim.Units.Count);

            Run(sim, 9.5f);
            Assert.AreEqual(0, sim.Units.Count, "not before the build time");
            Run(sim, 1f);
            Assert.AreEqual(1, sim.Units.Count);
            var tank = sim.Units[0];
            Assert.AreEqual(_tank, tank.Def);
            Assert.AreEqual(0, e.Reserved[1]);
            Assert.AreEqual(2, e.Used[1]);
            Assert.Less(factory.Area.DistanceTo(tank.Flat), 40f, "appears next to the factory");
            Assert.IsFalse(factory.Area.Contains(tank.Flat), "not inside it");
        }

        [Test]
        public void Production_CancelRefundsMoneyAndCapacity()
        {
            var sim = FlatSim(out _);
            var factory = sim.PlaceBuilding(_factory, 0, new Footprint(new Vector2(1200, 1000), _factory.footprint, 0f));
            var e = sim.Economy[0];
            int money = e.Money;
            sim.Execute(GameCommand.Produce(0, factory.Id, _tank));
            sim.Execute(GameCommand.Produce(0, factory.Id, _tank));
            Assert.AreEqual(4, e.Reserved[1]);
            Run(sim, 3f);
            Assert.IsTrue(sim.Execute(GameCommand.Cancel(0, factory.Id, 0)).Ok);
            Assert.IsTrue(sim.Execute(GameCommand.Cancel(0, factory.Id, 0)).Ok);
            Assert.AreEqual(money, e.Money);
            Assert.AreEqual(0, e.Reserved[1]);
            Run(sim, 20f);
            Assert.AreEqual(0, sim.Units.Count);
        }

        [Test]
        public void Capacity_IsCountedPerCategory()
        {
            var sim = FlatSim(out _); // HQ: air 4, ground 6
            var hangar = sim.PlaceBuilding(_hangar, 0, new Footprint(new Vector2(900, 1200), _hangar.footprint, 0f)); // air +6 = 10
            var factory = sim.PlaceBuilding(_factory, 0, new Footprint(new Vector2(1200, 1000), _factory.footprint, 0f));
            sim.Economy[0].Money = 100000;
            for (int i = 0; i < 5; i++) Assert.IsTrue(sim.Execute(GameCommand.Produce(0, hangar.Id, _jet)).Ok, "jet " + i);
            var r = sim.Execute(GameCommand.Produce(0, hangar.Id, _jet));
            Assert.AreEqual("queue full", r.Reason);
            hangar.Queue.RemoveAt(4); sim.Economy[0].Reserved[0] -= 2; // make room in the queue, keep air at 8/10
            sim.Spawn(_jet, 0, new Vector2(500, 500)); // air 10/10 used+reserved
            r = sim.Execute(GameCommand.Produce(0, hangar.Id, _jet));
            Assert.AreEqual("air capacity full", r.Reason);
            Assert.IsTrue(sim.Execute(GameCommand.Produce(0, factory.Id, _tank)).Ok, "ground capacity is separate");
        }

        [Test]
        public void LimitDrop_KeepsLivingUnits_ButBlocksNewProduction()
        {
            var sim = FlatSim(out _);
            var logistics = sim.PlaceBuilding(_logistics, 0, new Footprint(new Vector2(800, 1000), _logistics.footprint, 0f));
            var factory = sim.PlaceBuilding(_factory, 0, new Footprint(new Vector2(1200, 1000), _factory.footprint, 0f));
            Assert.AreEqual(16, sim.Economy[0].Limit[1]);
            for (int i = 0; i < 6; i++) sim.Spawn(_tank, 0, new Vector2(700 + i * 20, 700));
            Assert.AreEqual(12, sim.Economy[0].Used[1]);
            sim.RemoveBuilding(logistics);
            Assert.AreEqual(6, sim.Economy[0].Limit[1]);
            Assert.AreEqual(6, sim.UnitsOf(0).Count(), "no unit is removed when the limit falls");
            Assert.AreEqual("ground capacity full", sim.Execute(GameCommand.Produce(0, factory.Id, _tank)).Reason);
        }

        [Test]
        public void Commands_ForOtherFactionsBuildings_AreRejected()
        {
            var sim = FlatSim(out _);
            var factory = sim.PlaceBuilding(_factory, 0, new Footprint(new Vector2(1200, 1000), _factory.footprint, 0f));
            Assert.AreEqual("not your building", sim.Execute(GameCommand.Produce(1, factory.Id, _tank)).Reason);
            Assert.AreEqual("cannot produce that", sim.Execute(GameCommand.Produce(0, factory.Id, _jet)).Reason);
            var site = sim.PlaceBuilding(_factory, 0, new Footprint(new Vector2(1400, 1000), _factory.footprint, 0f), complete: false);
            Assert.AreEqual("under construction", sim.Execute(GameCommand.Produce(0, site.Id, _tank)).Reason);
        }

        // ------------------------------------------------------------ placement

        [Test]
        public void FreePlacement_RejectsOverlap_FarAway_AndAcceptsNearBuilders()
        {
            var sim = FlatSim(out var hq);
            Assert.AreEqual("", sim.CheckPlacement(0, _factory, new Vector2(1150, 1000), 0f, -1, out _));
            Assert.AreEqual("blocked", sim.CheckPlacement(0, _factory, new Vector2(1030, 1000), 0f, -1, out _), "overlaps the HQ");
            Assert.AreEqual("outside your build area", sim.CheckPlacement(0, _factory, new Vector2(3000, 3000), 0f, -1, out _));
            Assert.AreEqual("outside your build area", sim.CheckPlacement(1, _factory, new Vector2(1150, 1000), 0f, -1, out _), "B has no base here");
            sim.Spawn(_builder, 0, new Vector2(3000, 2800));
            Assert.AreEqual("", sim.CheckPlacement(0, _factory, new Vector2(3000, 3000), 0f, -1, out _), "near an own builder");
        }

        sealed class RampTerrain : ITerrainQuery
        {
            public float MapSize => 8000f;
            public float WaterLevel => 0f;
            public float GetHeight(float x, float z) => x > 2000f ? 10f + (x - 2000f) * 0.5f : 10f;
        }

        [Test]
        public void FreePlacement_RejectsSteepGround()
        {
            var sim = new Simulation(new RampTerrain(), null);
            sim.SetupEconomy(_rules, _catalog);
            sim.PlaceBuilding(_hq, 0, new Footprint(new Vector2(2000, 1000), _hq.footprint, 0f));
            Assert.AreEqual("", sim.CheckPlacement(0, _factory, new Vector2(1800, 1000), 0f, -1, out _));
            Assert.AreEqual("too steep", sim.CheckPlacement(0, _factory, new Vector2(2300, 1000), 0f, -1, out _));
        }

        [Test]
        public void MapPlacement_RejectsWater_RunwayAndAirfieldSpace()
        {
            var sim = MapSim(out var map);
            Assert.AreEqual(8, sim.Sockets.Count, "4 sockets per faction");
            Assert.AreEqual(6, sim.Buildings.Count, "HQ, runway and one hangar each");
            Assert.AreEqual("water", sim.CheckPlacement(0, _factory, map.Center, 0f, -1, out _));
            var runway = sim.BuildingsOf(0).First(b => b.Def == _runway);
            Assert.AreEqual("blocked", sim.CheckPlacement(0, _factory, runway.Area.Centre, 0f, -1, out _));
            var freeHangar = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "hangar" && s.IsFree);
            Assert.AreEqual("airfield space", sim.CheckPlacement(0, _logistics, freeHangar.Area.Centre, 0f, -1, out _));
        }

        [Test]
        public void SocketPlacement_ChecksOwnerKindAndOccupancy()
        {
            var sim = MapSim(out _);
            var ownFree = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "hangar" && s.IsFree);
            var ownTaken = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "hangar" && !s.IsFree);
            var enemy = sim.Sockets.First(s => s.Faction == 1 && s.Kind == "hangar" && s.IsFree);
            var hqSocket = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "hq");
            Assert.AreEqual("", sim.CheckPlacement(0, _hangar, Vector2.zero, 0f, ownFree.Index, out var area));
            Assert.AreEqual(ownFree.Area.Centre, area.Centre, "the socket decides the position");
            Assert.AreEqual("slot taken", sim.CheckPlacement(0, _hangar, Vector2.zero, 0f, ownTaken.Index, out _));
            Assert.AreEqual("not your airfield", sim.CheckPlacement(0, _hangar, Vector2.zero, 0f, enemy.Index, out _));
            Assert.AreEqual("wrong airfield slot", sim.CheckPlacement(0, _hangar, Vector2.zero, 0f, hqSocket.Index, out _));
            Assert.AreEqual("needs an airfield slot", sim.CheckPlacement(0, _hangar, Vector2.zero, 0f, -1, out _));
        }

        [Test]
        public void SocketsAndBases_ArePointMirrors()
        {
            var sim = MapSim(out var map);
            var a = sim.Sockets.Where(s => s.Faction == 0).ToList();
            var b = sim.Sockets.Where(s => s.Faction == 1).ToList();
            for (int i = 0; i < a.Count; i++)
            {
                var mirror = new Vector2(map.mapSizeMeters, map.mapSizeMeters) - a[i].Area.Centre;
                Assert.Less(Vector2.Distance(mirror, b[i].Area.Centre), 0.01f, a[i].Kind);
            }
        }

        // ------------------------------------------------------------ construction

        [Test]
        public void Construction_InBase_UsesBaseCrews_AndAddsCapacityWhenDone()
        {
            var sim = FlatSim(out _);
            int money = sim.Economy[0].Money;
            var r = sim.Execute(GameCommand.Build(0, _logistics, new Vector3(1150, 0, 1000), 0f, -1, null));
            Assert.IsTrue(r.Ok, r.Reason);
            Assert.AreEqual(money - 900, sim.Economy[0].Money);
            var site = sim.GetBuilding(r.Created);
            Assert.IsFalse(site.Complete);
            Assert.AreEqual(6, sim.Economy[0].Limit[1], "no capacity until finished");
            Run(sim, 10f);
            Assert.AreEqual(0.5f, site.Progress, 0.02f);
            Run(sim, 10.5f);
            Assert.IsTrue(site.Complete);
            Assert.AreEqual(16, sim.Economy[0].Limit[1]);
        }

        [Test]
        public void Construction_OutsideBase_ProgressesOnlyWithABuilderNextToIt()
        {
            var sim = FlatSim(out _);
            var builder = sim.Spawn(_builder, 0, new Vector2(3000, 2700));
            var r = sim.Execute(GameCommand.Build(0, _factory, new Vector3(3000, 0, 3000), 0f, -1, new UnitId[0]));
            Assert.IsTrue(r.Ok, r.Reason);
            var site = sim.GetBuilding(r.Created);
            Run(sim, 5f);
            Assert.AreEqual(0f, site.Progress, "builder 300 m away does not build");
            Assert.IsFalse(site.Working);

            // Send the builder through a build order of the same kind: it drives to the site.
            sim.MoveUnit(builder, new Vector2(3000, 2960));
            Run(sim, 30f);
            Assert.Greater(site.Progress, 0.1f);
            Assert.IsTrue(site.Working);
            Run(sim, 25f);
            Assert.IsTrue(site.Complete);
        }

        [Test]
        public void BuildOrder_SendsNamedBuildersToTheSite()
        {
            var sim = FlatSim(out _);
            var builder = sim.Spawn(_builder, 0, new Vector2(3000, 2700));
            var r = sim.Execute(GameCommand.Build(0, _factory, new Vector3(3000, 0, 3000), 0f, -1, new[] { builder.Id }));
            Assert.IsTrue(r.Ok, r.Reason);
            Assert.AreEqual(UnitOrder.Move, builder.Order);
            Run(sim, 40f);
            Assert.IsTrue(sim.GetBuilding(r.Created).Working);
        }

        [Test]
        public void CancellingASite_RefundsItsCost_AndFreesTheSocket()
        {
            var sim = MapSim(out _);
            var socket = sim.Sockets.First(s => s.Faction == 0 && s.Kind == "hangar" && s.IsFree);
            int money = sim.Economy[0].Money;
            var r = sim.Execute(GameCommand.Build(0, _hangar, Vector3.zero, 0f, socket.Index, null));
            Assert.IsTrue(r.Ok, r.Reason);
            Assert.IsFalse(socket.IsFree);
            Assert.AreEqual(money - 800, sim.Economy[0].Money);
            Assert.IsTrue(sim.Execute(GameCommand.Cancel(0, r.Created, -1)).Ok);
            Assert.AreEqual(money, sim.Economy[0].Money);
            Assert.IsTrue(socket.IsFree);
            Assert.IsNull(sim.GetBuilding(r.Created));
        }

        [Test]
        public void Build_WithoutMoney_IsRefused()
        {
            var sim = FlatSim(out _);
            sim.Economy[0].Money = 100;
            var r = sim.Execute(GameCommand.Build(0, _factory, new Vector3(1150, 0, 1000), 0f, -1, null));
            Assert.AreEqual("not enough money", r.Reason);
            Assert.AreEqual(1, sim.Buildings.Count);
        }

        // ------------------------------------------------------------ game data

        [Test]
        public void GameData_HasTheThirteenGddBuildings_AndEveryUnitHasAProducer()
        {
            GameDataBuilder.Build();
            var buildings = GameDataBuilder.Buildings;
            Assert.AreEqual(13, buildings.buildings.Count(b => !b.id.StartsWith("airbase_")));
            Assert.AreEqual(15, buildings.buildings.Count);
            Assert.AreEqual(2, buildings.Get("airbase_parking_spot").techLevel);
            Assert.AreEqual(3, buildings.Get("airbase_revetment").techLevel);
            foreach (var b in buildings.buildings) Assert.AreEqual("", b.Validate(), b.id);
            var units = UnityEditor.AssetDatabase.LoadAssetAtPath<UnitCatalog>(GameDataBuilder.CatalogPath);
            foreach (var u in units.units)
            {
                Assert.AreEqual("", u.Validate(), u.id);
                Assert.IsTrue(buildings.buildings.Any(b => b.CanProduce(u)), u.id + " has no producer");
            }
        }

        [Test]
        public void GameData_StartingForcesFitTheStartingCapacity()
        {
            GameDataBuilder.Build();
            var rules = GameDataBuilder.Rules;
            var buildings = GameDataBuilder.Buildings;
            int air = 0, ground = 0, usedAir = 0, usedGround = 0;
            foreach (var s in rules.baseSockets)
            {
                var b = buildings.Get(s.startingBuilding);
                if (b == null) continue;
                air += b.airCapacity; ground += b.groundCapacity;
            }
            foreach (var e in GameDataBuilder.Scenario.startingForces)
            {
                if (e.unit.category == UnitCategory.Air) usedAir += e.unit.capacityCost * e.count;
                else usedGround += e.unit.capacityCost * e.count;
            }
            Assert.Less(usedAir, air, "room left for air production");
            Assert.Less(usedGround, ground, "room left for ground production");
            Assert.Greater(rules.startingMoney, buildings.Get("ground_factory").cost, "a factory is affordable at start");
        }
    }
}
