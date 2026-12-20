using System.Linq;
using System.Reflection;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    /// <summary>P0.4: sight with line of sight, fog of war, anonymous radar, HP, ammo and attacks.</summary>
    public class CombatAndVisibilityTests
    {
        UnitDefinition _tank, _aa, _jet, _helo, _builder;

        [SetUp]
        public void SetUp()
        {
            _tank = Unit("ground_tank", MovementKind.Ground, 300, 30, 900, 1000, 40, 4, TargetMask.Ground | TargetMask.Building);
            _aa = Unit("ground_aa", MovementKind.Ground, 150, 60, 1200, 1400, 18, 1, TargetMask.Air);
            _jet = Unit("air_fighter", MovementKind.FixedWing, 120, 6, 1500, 900, 45, 4, TargetMask.Air);
            _jet.maxSpeed = 160; _jet.minSpeed = 70; _jet.turnRateDegrees = 28; _jet.cruiseAltitude = 450; _jet.acceleration = 30;
            _helo = Unit("air_attack_helo", MovementKind.Helicopter, 160, 16, 1100, 700, 30, 3, TargetMask.Ground | TargetMask.Building);
            _helo.maxSpeed = 60; _helo.cruiseAltitude = 60; _helo.turnRateDegrees = 70; _helo.acceleration = 14;
            _builder = Unit("ground_builder", MovementKind.Ground, 120, 0, 600, 0, 0, 2, TargetMask.None);
        }

        static UnitDefinition Unit(string id, MovementKind kind, float hp, int ammo, float sight, float range, float damage, float cooldown, TargetMask targets)
        {
            var d = ScriptableObject.CreateInstance<UnitDefinition>();
            d.id = id; d.movementKind = kind;
            d.category = kind == MovementKind.Ground ? UnitCategory.Ground : UnitCategory.Air;
            d.maxHp = hp; d.ammoCapacity = ammo; d.sightRange = sight;
            d.attackRange = range; d.damage = damage; d.cooldown = cooldown; d.targets = targets;
            d.maxSpeed = 16; d.acceleration = 5; d.turnRateDegrees = 60;
            return d;
        }

        static BuildingDefinition Building(string id, float hp = 500, float radar = 0, float sight = 600)
        {
            var d = ScriptableObject.CreateInstance<BuildingDefinition>();
            d.id = id; d.maxHp = hp; d.radarRange = radar; d.sightRange = sight; d.height = 20; d.footprint = new Vector2(20, 20);
            return d;
        }

        static Simulation Flat() => new Simulation(new TestFixtures.FlatTerrain(50f), null);

        static void Run(Simulation sim, float seconds)
        {
            for (int i = 0, n = Mathf.CeilToInt(seconds / sim.TickSeconds); i < n; i++) sim.Tick();
        }

        // ------------------------------------------------------------ sight

        [Test]
        public void Sight_SeesEnemiesInRange_Only()
        {
            var sim = Flat();
            sim.Spawn(_builder, 0, new Vector2(1000, 1000)); // sight 600
            var near = sim.Spawn(_tank, 1, new Vector2(1500, 1000));
            var far = sim.Spawn(_tank, 1, new Vector2(1700, 1000));
            sim.RefreshVisibility();
            Assert.IsTrue(sim.IsVisible(0, near.Id));
            Assert.IsFalse(sim.IsVisible(0, far.Id));
            Assert.IsTrue(sim.IsVisible(1, near.Id), "own units are always visible");
        }

        [Test]
        public void Sight_IsBlockedByTerrain_ButAircraftAboveItAreSeen()
        {
            var terrain = new TestFixtures.BlockTerrain { Block = Rect.MinMaxRect(1150, 0, 1250, 8000), BlockHeight = 60f };
            var sim = new Simulation(terrain, null);
            sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            var hidden = sim.Spawn(_tank, 1, new Vector2(1500, 1000));
            var helo = sim.Spawn(_helo, 1, new Vector2(1500, 1100)); // only 60 m up
            var jet = sim.Spawn(_jet, 1, new Vector2(1600, 1000));
            sim.RefreshVisibility();
            Assert.IsFalse(sim.IsVisible(0, hidden.Id), "ridge hides the tank");
            Assert.IsTrue(sim.IsVisible(0, jet.Id), "the jet flies above the ridge");
            Assert.IsFalse(sim.IsVisible(0, helo.Id), "a low helicopter behind the ridge is hidden");
            Assert.IsTrue(Simulation.HasLineOfSight(terrain, new Vector3(1000, 3, 1000), jet.Position));
            Assert.IsFalse(Simulation.HasLineOfSight(terrain, new Vector3(1000, 3, 1000), new Vector3(1500, 2, 1000)));
        }

        [Test]
        public void Structures_OnceSeen_StayKnown()
        {
            var sim = Flat();
            var scout = sim.Spawn(_builder, 0, new Vector2(1000, 1000));
            var depot = sim.PlaceBuilding(Building("ammo_depot"), 1, new Footprint(new Vector2(1400, 1000), new Vector2(20, 20), 0f));
            sim.RefreshVisibility();
            Assert.IsTrue(sim.IsVisible(0, depot.Id));
            Assert.IsTrue(depot.SeenBy[0]);
            sim.Remove(scout);
            sim.RefreshVisibility();
            Assert.IsFalse(sim.IsVisible(0, depot.Id), "not in sight any more");
            Assert.IsTrue(depot.SeenBy[0], "but remembered on the map");
        }

        // ------------------------------------------------------------ radar

        [Test]
        public void Radar_ShowsOnlyAnonymousPings_ThatExpire()
        {
            var sim = Flat();
            sim.PlaceBuilding(Building("radar_station", radar: 4000, sight: 300), 0, new Footprint(new Vector2(1000, 1000), new Vector2(20, 20), 0f));
            var enemy = sim.Spawn(_tank, 1, new Vector2(3000, 1000));
            Run(sim, 0.1f);
            Assert.IsFalse(sim.IsVisible(0, enemy.Id), "radar is not sight");
            var pings = sim.RadarContacts.Where(c => c.Viewer == 0).ToList();
            Assert.AreEqual(1, pings.Count);
            Assert.Less(Vector3.Distance(pings[0].Position, enemy.Position), 5f);
            Assert.AreEqual(0, sim.RadarContacts.Count(c => c.Viewer == 1), "the other side's radar picture is separate");

            // A ping carries a position and an expiry time, nothing that identifies the unit.
            var fields = typeof(RadarContact).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Select(f => f.Name).OrderBy(n => n);
            CollectionAssert.AreEqual(new[] { "Expires", "Position", "Viewer" }, fields);

            sim.Remove(enemy);
            Run(sim, 6.5f);
            Assert.AreEqual(0, sim.RadarContacts.Count, "pings fade after their duration");
        }

        [Test]
        public void Radar_IsBlockedByTerrain()
        {
            var terrain = new TestFixtures.BlockTerrain { Block = Rect.MinMaxRect(2000, 0, 2200, 8000), BlockHeight = 200f };
            var sim = new Simulation(terrain, null);
            sim.PlaceBuilding(Building("radar_station", radar: 4000, sight: 300), 0, new Footprint(new Vector2(1000, 1000), new Vector2(20, 20), 0f));
            sim.Spawn(_tank, 1, new Vector2(3000, 1000));
            var jet = sim.Spawn(_jet, 1, new Vector2(3000, 2000)); // 450 m up
            Run(sim, 0.1f);
            var pings = sim.RadarContacts.ToList();
            Assert.AreEqual(1, pings.Count, "the ground unit behind the ridge is not detected, the aircraft is");
            Assert.Less(Vector3.Distance(pings[0].Position, jet.Position), 10f);
        }

        [Test]
        public void RadarPing_IsNotATarget()
        {
            var sim = Flat();
            sim.PlaceBuilding(Building("radar_station", radar: 4000, sight: 100), 0, new Footprint(new Vector2(800, 1000), new Vector2(20, 20), 0f));
            var blindAa = ScriptableObject.Instantiate(_aa);
            blindAa.sightRange = 100f;
            var aa = sim.Spawn(blindAa, 0, new Vector2(1000, 1000));
            var jet = sim.Spawn(_jet, 1, new Vector2(1000, 2200)); // 1200 m away, 450 m up: in gun range, out of sight
            sim.StopUnit(jet);
            Run(sim, 2f);
            Assert.Greater(sim.RadarContacts.Count, 0);
            Assert.AreEqual(blindAa.ammoCapacity, aa.Ammo, "no shot at a radar-only contact");
            Assert.AreEqual("target not visible", sim.Execute(GameCommand.Attack(0, new[] { aa.Id }, jet.Id)).Reason);
        }

        // ------------------------------------------------------------ combat

        [Test]
        public void Attack_UsesAmmo_RespectsCooldown_AndDamages()
        {
            var sim = Flat();
            var a = sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            var b = sim.Spawn(_builder, 1, new Vector2(1500, 1000)); // unarmed target, 120 HP
            sim.RefreshVisibility();
            var r = sim.Execute(GameCommand.Attack(0, new[] { a.Id }, b.Id));
            Assert.IsTrue(r.Ok, r.Reason);
            Run(sim, 0.1f);
            Assert.AreEqual(29, a.Ammo);
            Assert.AreEqual(80f, b.Hp, 0.01f);
            Run(sim, 3.7f);
            Assert.AreEqual(29, a.Ammo, "cooldown 4 s");
            Run(sim, 0.4f);
            Assert.AreEqual(28, a.Ammo);
            Assert.AreEqual(40f, b.Hp, 0.01f);
        }

        [Test]
        public void HpZero_RemovesTheUnit_AndEndsTheOrder()
        {
            var sim = Flat();
            var a = sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            var b = sim.Spawn(_builder, 1, new Vector2(1500, 1000));
            var g = sim.CreateGroup(1, new[] { b.Id });
            UnitState removed = null;
            sim.UnitRemoved += u => removed = u;
            sim.RefreshVisibility();
            sim.Execute(GameCommand.Attack(0, new[] { a.Id }, b.Id));
            Run(sim, 9f);
            Assert.AreSame(b, removed);
            Assert.IsNull(sim.Get(b.Id));
            Assert.IsTrue(g.IsEmpty);
            Run(sim, 0.5f);
            Assert.AreEqual(UnitOrder.Idle, a.Order);
            Assert.AreEqual(27, a.Ammo, "three shots, then nothing left to shoot");
        }

        [Test]
        public void NoAmmo_NoFire()
        {
            var sim = Flat();
            var a = sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            a.Ammo = 1;
            var b = sim.Spawn(_builder, 1, new Vector2(1500, 1000));
            sim.RefreshVisibility();
            sim.Execute(GameCommand.Attack(0, new[] { a.Id }, b.Id));
            Run(sim, 20f);
            Assert.AreEqual(0, a.Ammo);
            Assert.AreEqual(80f, b.Hp, 0.01f, "one shot only");
        }

        [Test]
        public void AttackOrder_ChecksTargetCategoryArmsAndOwner()
        {
            var sim = Flat();
            var tank = sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            var builder = sim.Spawn(_builder, 0, new Vector2(1020, 1000));
            var jet = sim.Spawn(_jet, 1, new Vector2(1000, 1300));
            var own = sim.Spawn(_tank, 0, new Vector2(1040, 1000));
            sim.RefreshVisibility();
            Assert.AreEqual("cannot target that", sim.Execute(GameCommand.Attack(0, new[] { tank.Id }, jet.Id)).Reason);
            Assert.AreEqual("unarmed", sim.Execute(GameCommand.Attack(0, new[] { builder.Id }, jet.Id)).Reason);
            Assert.AreEqual("cannot attack own units", sim.Execute(GameCommand.Attack(0, new[] { tank.Id }, own.Id)).Reason);
            var r = sim.Execute(GameCommand.Attack(1, new[] { tank.Id }, own.Id));
            Assert.AreEqual(0, r.Accepted);
            Assert.AreEqual("not your unit", r.Reason);
        }

        [Test]
        public void AttackOrder_OutOfRange_DrivesIntoRangeAndFires()
        {
            var sim = Flat();
            var tank = sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            var spotter = ScriptableObject.Instantiate(_builder);
            spotter.sightRange = 3000f;
            sim.Spawn(spotter, 0, new Vector2(1000, 1100));
            var target = sim.Spawn(_builder, 1, new Vector2(2500, 1000));
            sim.RefreshVisibility();
            Assert.IsTrue(sim.Execute(GameCommand.Attack(0, new[] { tank.Id }, target.Id)).Ok);
            Run(sim, 2f);
            Assert.AreEqual(30, tank.Ammo, "out of range: no shot yet");
            Assert.Greater(tank.Speed, 0f, "drives towards the target");
            Run(sim, 60f);
            Assert.Less(tank.Ammo, 30);
            Assert.IsNull(sim.Get(target.Id), "target destroyed");
        }

        [Test]
        public void AutoAttack_EngagesVisibleTargetsInRange()
        {
            var sim = Flat();
            var aa = sim.Spawn(_aa, 0, new Vector2(1000, 1000));
            var helo = sim.Spawn(_helo, 1, new Vector2(1000, 1800));
            Run(sim, 1.5f);
            Assert.Less(aa.Ammo, _aa.ammoCapacity, "AA fires without an order");
            Assert.Less(helo.Hp, _helo.maxHp);
        }

        [Test]
        public void Structures_TakeDamage_AndAreRemovedAtZero()
        {
            var sim = Flat();
            var tank = sim.Spawn(_tank, 0, new Vector2(1000, 1000));
            var depot = sim.PlaceBuilding(Building("ammo_depot", hp: 100), 1, new Footprint(new Vector2(1500, 1000), new Vector2(20, 20), 0f));
            sim.RefreshVisibility();
            Assert.IsTrue(sim.Execute(GameCommand.Attack(0, new[] { tank.Id }, depot.Id)).Ok);
            Run(sim, 9f);
            Assert.IsNull(sim.GetBuilding(depot.Id));
            Assert.AreEqual(27, tank.Ammo);
        }

        [Test]
        public void DefenceStructure_ShootsAircraft()
        {
            var sim = Flat();
            var site = Building("aa_site", sight: 1200);
            site.attackRange = 1600; site.damage = 20; site.cooldown = 1; site.targets = TargetMask.Air;
            sim.PlaceBuilding(site, 0, new Footprint(new Vector2(1000, 1000), new Vector2(25, 25), 0f));
            var helo = sim.Spawn(_helo, 1, new Vector2(1000, 1900));
            Run(sim, 2.3f);
            Assert.AreEqual(_helo.maxHp - 60f, helo.Hp, 0.01f, "three hits in about two seconds");
        }

        [Test]
        public void Fighter_HuntsAHelicopter()
        {
            var sim = Flat();
            var jet = sim.Spawn(_jet, 0, new Vector2(1000, 1000));
            var helo = sim.Spawn(_helo, 1, new Vector2(2200, 1000));
            sim.RefreshVisibility();
            Assert.IsTrue(sim.Execute(GameCommand.Attack(0, new[] { jet.Id }, helo.Id)).Ok);
            Run(sim, 30f);
            Assert.IsNull(sim.Get(helo.Id), "four hits destroy the helicopter");
            Assert.GreaterOrEqual(jet.Speed, _jet.minSpeed, "never hovers while attacking");
        }
    }
}
