using System.Collections.Generic;
using System.Linq;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class AirfieldAndTechTests
    {
        Simulation sim;
        UnitDefinition jet;
        BuildingState hq, hangar, runway;
        FactionEconomy Economy => sim.Economy[0];

        BuildingState Site(string id, int x = 0, int z = 0, int faction = 0)
        {
            var d = ScriptableObject.CreateInstance<BuildingDefinition>();
            d.id = id;
            d.stockCapacity = 100;
            d.footprint = id == "forward_airfield" ? new Vector2(80, 400) :
                id == "runway" ? new Vector2(110, 720) : new Vector2(50, 60);
            if (id == "command_center") { d.socketKind = "hq"; d.airCapacity = 20; }
            return sim.PlaceBuilding(d, faction, new Footprint(new Vector2(4000 + x, 4000 + z), d.footprint, 0));
        }

        [SetUp]
        public void Setup()
        {
            var rules = ScriptableObject.CreateInstance<GameRules>();
            rules.startingMoney = 12000;
            rules.baseSockets.Add(new GameRules.SocketDef { kind = "hangar", techLevel = 2 });
            sim = new Simulation(new TestFixtures.FlatTerrain(50), TestFixtures.SmallMap());
            sim.SetupEconomy(rules, ScriptableObject.CreateInstance<BuildingCatalog>());
            hq = Site("command_center", -200);
            runway = Site("runway");
            hangar = Site("hangar", 118, -230);
            hangar.Def.placement = PlacementKind.Socket;
            hangar.Def.socketKind = "hangar";
            jet = ScriptableObject.CreateInstance<UnitDefinition>();
            jet.id = "air_fighter";
            jet.category = UnitCategory.Air;
            jet.movementKind = MovementKind.FixedWing;
            jet.minSpeed = 70;
            jet.maxSpeed = 160;
            jet.cruiseAltitude = 450;
            jet.turnRateDegrees = 28;
            jet.ammoCapacity = 6;
            jet.buildTime = 0.1f;
            jet.price = 100;
            jet.techLevel = 1;
            hangar.Def.produces.Add(jet);
        }

        void Tick(int n)
        {
            for (int i = 0; i < n; i++) sim.Tick();
        }

        CommandResult Upgrade() => sim.Execute(GameCommand.UpgradeTech(0));
        CommandResult Produce() => sim.Execute(GameCommand.Produce(0, hangar.Id, jet));
        string Slot() => sim.CheckPlacement(0, hangar.Def, default, 0, 0, out _);

        [Test]
        public void UpgradeChecksPrerequisitesMoneyTimeAndLimits()
        {
            jet.techLevel = 2;
            Assert.AreEqual("tech level too low", Produce().Reason);
            var forward = ScriptableObject.CreateInstance<BuildingDefinition>();
            forward.techLevel = 2;
            Assert.AreEqual("tech level too low", sim.CheckPlacement(0, forward, default, 0, -1, out _));
            Assert.AreEqual("slot locked", Slot());
            Assert.AreEqual("missing prerequisites", Upgrade().Reason);
            Site("control_tower");
            var factory = Site("ground_factory");
            factory.Complete = false;
            Assert.AreEqual("missing prerequisites", Upgrade().Reason);
            factory.Complete = true;
            Economy.Money = 2999;
            Assert.AreEqual("not enough money", Upgrade().Reason);
            Economy.Money = 12000;
            Assert.IsTrue(Upgrade().Ok);
            Assert.AreEqual(9000, Economy.Money);
            Assert.AreEqual("upgrading", Upgrade().Reason);
            Assert.AreEqual("upgrading", sim.Execute(GameCommand.Produce(0, hq.Id, jet)).Reason);
            Tick(1199);
            Assert.AreEqual(1, Economy.TechLevel);
            Tick(1);
            Assert.AreEqual(2, Economy.TechLevel);
            Assert.AreEqual("", Slot());
            Assert.AreEqual(24, Economy.Limit[0]);
            Assert.AreEqual(8, Economy.Limit[1]);
            Assert.IsTrue(Produce().Ok);
            Site("radar_station");
            Site("logistics_center");
            Assert.AreEqual("missing prerequisites", Upgrade().Reason);
            Site("hangar", 118, -150);
            Assert.IsTrue(Upgrade().Ok);
            Assert.AreEqual(2900, Economy.Money);
            Tick(1799);
            Assert.AreEqual(2, Economy.TechLevel);
            Tick(1);
            Assert.AreEqual(3, Economy.TechLevel);
            Assert.AreEqual("max tech", Upgrade().Reason);
            sim.RemoveBuilding(hq);
            Assert.AreEqual("hq not ready", Upgrade().Reason);
        }

        [Test]
        public void HqProductionMustFinishBeforeUpgrade()
        {
            Site("control_tower");
            Site("ground_factory");
            hq.Def.produces.Add(jet);
            Assert.IsTrue(sim.Execute(GameCommand.Produce(0, hq.Id, jet)).Ok);
            Assert.AreEqual("hq busy", Upgrade().Reason);
            Tick(3);
            Assert.IsTrue(Upgrade().Ok);
        }

        [Test]
        public void HelipadAcceptsOneHelicopterAndReleasesItOnDeparture()
        {
            var pad = Site("helipad", -500);
            pad.Stock = 12;
            jet.movementKind = MovementKind.Helicopter;
            jet.minSpeed = 0;
            var first = Spawn();
            var next = Spawn();
            first.Ammo = 0;
            Assert.IsTrue(Land(first, pad).Ok);
            Assert.AreEqual("no parking", Land(next, pad).Reason);
            Tick(240);
            Assert.AreEqual(FlightState.Parked, first.Flight);
            Assert.AreEqual(6, first.Ammo);
            Assert.IsTrue(sim.Execute(GameCommand.TakeOff(0, new[] { first.Id })).Ok);
            Assert.IsTrue(Land(next, pad).Ok);
        }

        [Test]
        public void FullParkingKeepsPaidOrderUntilSpaceOpens()
        {
            for (int i = 0; i < 3; i++) Assert.IsTrue(Produce().Ok);
            Tick(12);
            Assert.AreEqual(2, sim.Units.Count);
            Assert.IsTrue(sim.Units.All(u => u.Flight == FlightState.Parked));
            Assert.AreEqual("no parking", hangar.Queue.Single().Reason);
            sim.Remove(sim.Units[0]);
            Tick(1);
            Assert.IsEmpty(hangar.Queue);
            Assert.AreEqual(2, sim.Units.Count);
        }

        [Test]
        public void ThreeDeparturesUseOneRunwayInRequestOrder()
        {
            Site("airbase_parking_spot", 118, 100);
            for (int i = 0; i < 3; i++) Assert.IsTrue(Produce().Ok);
            Tick(12);
            var ids = sim.Units.Reverse().Select(u => u.Id).ToArray();
            Assert.IsTrue(sim.Execute(GameCommand.TakeOff(0, ids)).Ok);
            var seen = new List<UnitId>();
            var phases = new HashSet<FlightState>();
            for (int i = 0; i < 4000; i++)
            {
                sim.Tick();
                phases.Add(sim.Get(ids[0]).Flight);
                var roll = sim.Units.Where(u => u.Flight == FlightState.Takeoff || u.Flight == FlightState.Landing).ToList();
                Assert.LessOrEqual(roll.Count, 1);
                if (roll.Count == 1 && !seen.Contains(roll[0].Id)) seen.Add(roll[0].Id);
                if (sim.Units.All(u => u.Flight == FlightState.Airborne)) break;
            }
            CollectionAssert.AreEqual(ids, seen);
            CollectionAssert.IsSubsetOf(new[] { FlightState.TaxiOut, FlightState.Holding, FlightState.Takeoff, FlightState.Airborne }, phases);
            Assert.IsTrue(sim.Units.All(u => u.Flight == FlightState.Airborne && u.Speed >= jet.minSpeed));
        }

        UnitState Spawn() => sim.Spawn(jet, 0, new Vector2(4000, 2800));
        CommandResult Land(UnitState u, BuildingState field) =>
            sim.Execute(GameCommand.Land(0, new[] { u.Id }, field.Id));

        [Test]
        public void LandingAndDepartureShareTheRunwayAndTaxiLane()
        {
            Assert.IsTrue(Produce().Ok);
            Tick(3);
            var outbound = sim.Units.Single();
            var inbound = Spawn();
            Assert.IsTrue(Land(inbound, runway).Ok);
            Assert.IsTrue(sim.Execute(GameCommand.TakeOff(0, new[] { outbound.Id })).Ok);
            bool touchedDown = false;
            for (int i = 0; i < 3000 && outbound.Flight != FlightState.Airborne; i++)
            {
                sim.Tick();
                if (inbound.Flight == FlightState.Landing) touchedDown = true;
                if (outbound.Flight == FlightState.Takeoff)
                    Assert.AreEqual(FlightState.Parked, inbound.Flight);
                if (inbound.Flight == FlightState.TaxiIn)
                    Assert.Greater(Vector2.Distance(inbound.Flat, outbound.Flat), 16);
            }
            Assert.IsTrue(touchedDown);
            Assert.AreEqual(FlightState.Airborne, outbound.Flight);
        }

        [Test]
        public void ApproachClaimsSpaceAndReleasesItOnLossOrStop()
        {
            var a = Spawn();
            var b = Spawn();
            var c = Spawn();
            Assert.AreEqual("not your airfield", Land(a, Site("runway", 900, 0, 1)).Reason);
            Assert.AreEqual("airfield not ready", Land(a, hq).Reason);
            Assert.IsTrue(Land(a, runway).Ok);
            Assert.IsTrue(Land(b, runway).Ok);
            Assert.AreEqual("no parking", Land(c, runway).Reason);
            a.Hp = 0;
            Tick(1);
            Assert.IsTrue(Land(c, runway).Ok);
            sim.Execute(GameCommand.Stop(0, new[] { b.Id }));
            Assert.IsTrue(Land(Spawn(), runway).Ok);
            Tick(2200);
            Assert.AreEqual(FlightState.Parked, c.Flight);
            sim.Execute(GameCommand.Move(0, new[] { c.Id }, Vector3.one));
            Assert.AreEqual(FlightState.TaxiOut, c.Flight);
            Assert.AreEqual(UnitOrder.Move, c.Order);
        }

        [Test]
        public void ForwardFieldHasFourBaysAndRefillsFromLocalStock()
        {
            var field = Site("forward_airfield", 600);
            field.Stock = 30;
            Assert.AreEqual("cannot produce that", sim.Execute(GameCommand.Produce(0, field.Id, jet)).Reason);
            var first = Spawn();
            first.Ammo = 0;
            Assert.IsTrue(Land(first, field).Ok);
            for (int i = 0; i < 3; i++) Assert.IsTrue(Land(Spawn(), field).Ok);
            Assert.AreEqual("no parking", Land(Spawn(), field).Reason);
            Tick(1600);
            Assert.AreEqual(FlightState.Parked, first.Flight);
            Assert.AreEqual(6, first.Ammo);
            Assert.AreEqual(24, field.Stock);
            Assert.IsTrue(sim.Execute(GameCommand.TakeOff(0, new[] { first.Id })).Ok);
        }
    }
}
