using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class SectorsAndSupplyTests
    {
        readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        Simulation _sim;
        UnitDefinition _command, _tank;
        FactionEconomy Funds => _sim.Economy[0];
        static Vector2 P(int i) => new Vector2(500 + 1000 * i, 500);

        T Asset<T>() where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            _assets.Add(a);
            return a;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var a in _assets) Object.DestroyImmediate(a);
            _assets.Clear();
        }

        UnitDefinition Unit(string id, MovementKind kind = MovementKind.Ground)
        {
            var d = Asset<UnitDefinition>();
            d.id = id;
            d.movementKind = kind;
            d.category = d.IsAir ? UnitCategory.Air : UnitCategory.Ground;
            d.price = 100;
            d.buildTime = 4;
            d.ammoCapacity = 30;
            d.maxSpeed = 30;
            d.acceleration = 20;
            return d;
        }

        BuildingState Site(string id, int i, int capacity = 0)
        {
            var d = Asset<BuildingDefinition>();
            d.id = id;
            d.stockCapacity = capacity;
            d.groundCapacity = 10;
            return _sim.PlaceBuilding(d, 0, new Footprint(P(i), Vector2.one * 20, 0));
        }

        [SetUp]
        public void Setup()
        {
            _sim = new Simulation(new TestFixtures.FlatTerrain(50), null);
            _sim.SetupEconomy(Asset<GameRules>(), Asset<BuildingCatalog>());
            _sim.Rules.captureSeconds = 1;
            _command = Unit("ground_command");
            _command.canCapture = true;
            _tank = Unit("tank");
            var map = Asset<SectorMap>();
            for (int i = 0; i < 4; i++)
            {
                var d = new SectorDefinition { id = i.ToString(), point = P(i), home = i == 0 ? 0 : -1,
                    kind = new[] { SectorKind.Base, SectorKind.Logistics, SectorKind.Economy, SectorKind.Victory }[i],
                    perMinute = 61 };
                if (i > 0) d.neighbours.Add((i - 1).ToString());
                if (i < 3) d.neighbours.Add((i + 1).ToString());
                map.sectors.Add(d);
            }
            _sim.ConfigureSectors(map);
        }

        void Tick(int n)
        {
            for (int i = 0; i < n; i++) _sim.Tick();
        }

        void Take(int i, int f = 0)
        {
            var u = _sim.Spawn(_command, f, P(i));
            Tick(20);
            Assert.AreEqual(f, _sim.SectorAt(P(i)).Owner);
            _sim.Remove(u);
        }

        [Test]
        public void ContestedCapturePausesAndFiresOnce()
        {
            int events = 0;
            var s = _sim.SectorAt(P(1));
            _sim.SectorCaptured += (sector, owner) => { Assert.AreSame(s, sector); Assert.AreEqual(0, owner); events++; };
            _sim.Spawn(_command, 0, P(1));
            Tick(10);
            var enemy = _sim.Spawn(_tank, 1, P(1));
            Tick(40);
            _sim.Remove(enemy);
            Tick(9);
            Assert.AreEqual(-1, s.Owner);
            Tick(1);
            Assert.AreEqual(0, s.Owner);
            Tick(40);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void ChainCutHalvesIncomeAndControlBonusDoesNotStack()
        {
            Take(1);
            Take(2);
            Take(3);
            Assert.AreEqual(4, _sim.Connected[0].Count);
            int before = Funds.Money;
            Tick(1200);
            Assert.AreEqual(before + 61, Funds.Money);
            Assert.AreEqual(62, _sim.VictoryPoints[0]);
            Site("sector_control", 2);
            Site("sector_control", 2);
            Assert.AreEqual(91.5f, _sim.IncomePerMinute(0));
            Take(1, 1);
            Assert.AreEqual(1, _sim.Connected[0].Count);
            Assert.AreEqual(45.75f, _sim.IncomePerMinute(0));
        }

        [Test]
        public void PurchasesAreAtomic()
        {
            var depot = Site("ammo_depot", 0, 150);
            var buy = GameCommand.BuyAmmo(0, depot.Id, 100);
            Funds.Money = 199;
            Assert.AreEqual("not enough money", _sim.Execute(buy).Reason);
            Assert.AreEqual(0, depot.Stock);
            Assert.AreEqual(199, Funds.Money);
            Funds.Money = 400;
            Assert.IsTrue(_sim.Execute(buy).Ok);
            Assert.AreEqual("stock full", _sim.Execute(buy).Reason);
            Assert.AreEqual("not your building", _sim.Execute(GameCommand.BuyAmmo(1, depot.Id, 1)).Reason);
            Assert.AreEqual("no stock here", _sim.Execute(GameCommand.BuyAmmo(0, Site("hangar", 1).Id, 1)).Reason);
            Assert.AreEqual(100, depot.Stock);
            Assert.AreEqual(200, Funds.Money);
        }

        [Test]
        public void DepotOnlyRefillsGroundAtConfiguredRate()
        {
            var depot = Site("ammo_depot", 0, 100);
            depot.Stock = 100;
            var tank = _sim.Spawn(_tank, 0, P(0));
            var jet = _sim.Spawn(Unit("jet", MovementKind.FixedWing), 0, P(0));
            var helo = _sim.Spawn(Unit("helo", MovementKind.Helicopter), 0, P(0));
            tank.Ammo = jet.Ammo = helo.Ammo = 0;
            Tick(20);
            Assert.AreEqual(10, tank.Ammo);
            Assert.AreEqual(90, depot.Stock);
            Assert.AreEqual(0, jet.Ammo + helo.Ammo);
            Site("helipad", 0, 100).Stock = 100;
            Tick(20);
            Assert.AreEqual(10, helo.Ammo);
            Assert.AreEqual(0, jet.Ammo);
        }

        [Test]
        public void TwoCarriersCannotLoadTheSameRoundsAndLostEndpointPauses()
        {
            var a = Site("ammo_depot", 0, 300);
            var b = Site("ammo_depot", 1, 300);
            a.Stock = 100;
            var d = Unit("ground_supply");
            d.cargoCapacity = 300;
            var first = _sim.Spawn(d, 0, P(0));
            var second = _sim.Spawn(d, 0, P(0));
            var ids = new[] { first.Id, second.Id };
            Assert.IsTrue(_sim.Execute(GameCommand.SetRoute(0, ids, a.Id, b.Id)).Ok);
            Tick(1);
            Assert.AreEqual(0, a.Stock);
            Assert.AreEqual(100, first.Cargo);
            Assert.AreEqual(0, second.Cargo);
            Assert.AreEqual("source empty", second.Route.Reason);
            var toggle = GameCommand.PauseRoute(0, new[] { first.Id });
            Assert.IsTrue(_sim.Execute(toggle).Ok);
            Tick(20);
            Assert.AreEqual(P(0), first.Flat);
            Assert.IsTrue(_sim.Execute(toggle).Ok);
            Tick(20);
            Assert.AreNotEqual(P(0), first.Flat);
            _sim.RemoveBuilding(b);
            Tick(1);
            Assert.AreEqual("route lost", first.Route.Reason);
            Assert.AreEqual(100, first.Cargo);
        }

        [Test]
        public void FailedSecondReservationRollsBackFirst()
        {
            var factory = Site("ground_factory", 0);
            factory.Def.produces.Add(_tank);
            var a = _sim.Spawn(_tank, 0, P(0));
            var b = _sim.Spawn(_tank, 0, P(0));
            var group = _sim.CreateGroup(0, new[] { a.Id, b.Id });
            _sim.Remove(a);
            _sim.Remove(b);
            Funds.Money = 150;
            var order = GameCommand.Reinforce(0, group, factory.Id);
            Assert.AreEqual("not enough money", _sim.Execute(order).Reason);
            Assert.AreEqual(150, Funds.Money);
            Assert.AreEqual(0, Funds.Reserved[1]);
            Funds.Money = 200;
            Funds.Limit[1] = 1;
            Assert.AreEqual("ground capacity full", _sim.Execute(order).Reason);
            Assert.AreEqual(200, Funds.Money);
            Assert.AreEqual(0, Funds.Reserved[1]);
        }

        [TestCase(MovementKind.Ground)]
        [TestCase(MovementKind.Helicopter)]
        public void SeveralTripsConserveStockUntilLoss(MovementKind kind)
        {
            var a = Site("command_center", 0, 2000);
            var b = Site("ammo_depot", 1, 250);
            var d = Unit("carrier", kind);
            d.cargoCapacity = 200;
            var u = _sim.Spawn(d, 0, P(0));
            var ids = new[] { u.Id };
            Assert.IsTrue(_sim.Execute(GameCommand.SetRoute(0, ids, a.Id, b.Id, 100)).Ok);
            for (int i = 0; i < 6000 && !u.Route.Paused; i++)
            {
                Tick(1);
                Assert.AreEqual(600, a.Stock + b.Stock + u.Cargo);
            }
            Assert.AreEqual("destination full", u.Route.Reason);
            Assert.AreEqual(250, b.Stock);
            Assert.AreEqual(50, u.Cargo);
            Assert.IsTrue(_sim.Execute(GameCommand.ClearRoute(0, ids)).Ok);
            var tank = _sim.Spawn(_tank, 0, u.Flat);
            tank.Ammo = 0;
            _sim.RemoveBuilding(b);
            Tick(20);
            Assert.AreEqual(10, tank.Ammo);
            Assert.AreEqual(40, u.Cargo);
            _sim.Remove(u);
            Assert.AreEqual(0, u.Cargo);
            Assert.AreEqual(300, a.Stock);
        }

        [Test]
        public void ReinforceReservesOnlyMissingAndWaitsForReconnection()
        {
            var factory = Site("ground_factory", 2);
            factory.Def.produces.Add(_tank);
            var survivor = _sim.Spawn(_tank, 0, P(2));
            var lost = _sim.Spawn(_tank, 0, P(2));
            var g = _sim.CreateGroup(0, new[] { survivor.Id, lost.Id });
            var order = GameCommand.Reinforce(0, g, factory.Id);
            _sim.Remove(lost);
            Take(2);
            Assert.AreEqual("not connected", _sim.Execute(order).Reason);
            Take(1);
            Assert.AreEqual("too far", _sim.Execute(GameCommand.Reinforce(0, g, Site("factory", 0).Id)).Reason);
            Assert.AreEqual("forward base cannot reinforce",
                _sim.Execute(GameCommand.Reinforce(0, g, Site("forward_airfield", 2).Id)).Reason);
            int before = Funds.Money;
            Assert.IsTrue(_sim.Execute(order).Ok);
            Assert.AreEqual(before - 100, Funds.Money);
            Assert.AreEqual(1, Funds.Reserved[1]);
            Take(1, 1); // 19 connected ticks before the cut
            Tick(100);
            Assert.AreEqual(1, g.Members.Count);
            Assert.AreEqual(1, Funds.Reserved[1]);
            Take(1); // tick 20
            Tick(19);
            Assert.AreEqual(1, g.Members.Count);
            Tick(1);
            Assert.AreEqual(2, g.Members.Count);
            Assert.AreSame(survivor, _sim.Get(g.Members[0]));
            Assert.AreSame(_tank, _sim.Get(g.Members[1]).Def);
            Assert.AreEqual(0, Funds.Reserved[1]);
            Assert.AreEqual("nothing missing", _sim.Execute(order).Reason);
        }
    }
}
