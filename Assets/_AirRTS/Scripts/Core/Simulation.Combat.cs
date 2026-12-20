using System;
using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using AirRTS.World;
using UnityEngine;

namespace AirRTS.Core
{
    /// <summary>
    /// An anonymous radar ping (GDD §7, technical plan §4.3): where something was and
    /// until when the ping shows. It deliberately carries no id, type, heading or HP,
    /// so nothing can select or lock on to it.
    /// </summary>
    public readonly struct RadarContact
    {
        /// <summary>Faction whose radar made the ping (the only faction that sees it).</summary>
        public readonly int Viewer;
        public readonly Vector3 Position;
        /// <summary>Simulation time the ping disappears.</summary>
        public readonly float Expires;

        public RadarContact(int viewer, Vector3 position, float expires)
        {
            Viewer = viewer; Position = position; Expires = expires;
        }
    }

    /// <summary>
    /// P0.4 rules: normal sight with terrain line of sight, fog of war, radar pings,
    /// HP, ammunition and attacks (technical plan §4.3–4.4, GDD §7). Hits are resolved
    /// by the simulation at once; views only show effects.
    /// </summary>
    public sealed partial class Simulation
    {
        readonly HashSet<int>[] _visible = { new HashSet<int>(), new HashSet<int>() };
        readonly List<RadarContact> _contacts = new List<RadarContact>();
        float _visibilityTimer;

        /// <summary>An attacker fired at a target (attacker or target may be a unit or a structure).</summary>
        public event Action<UnitId, UnitId> Fired;

        /// <summary>Radar pings still on the map.</summary>
        public IReadOnlyList<RadarContact> RadarContacts => _contacts;

        float VisibilityInterval => Rules != null ? Rules.visibilityInterval : 0.25f;
        float RadarSweep => Rules != null ? Rules.radarSweepInterval : 4f;
        float PingDuration => Rules != null ? Rules.radarPingDuration : 6f;

        // ---------------------------------------------------------------- queries

        // Removal callbacks run after lookup entries are gone, before the next visibility scan.
        public bool WasVisibleOnRemoval(int viewer, UnitId id, int faction)
            => viewer == faction || _visible[viewer].Contains(id.Value);

        /// <summary>True when <paramref name="viewer"/> currently sees the entity (own entities always).</summary>
        public bool IsVisible(int viewer, UnitId id)
        {
            var u = Get(id);
            if (u != null) return u.Faction == viewer || _visible[viewer].Contains(id.Value);
            var b = GetBuilding(id);
            if (b != null) return b.Faction == viewer || _visible[viewer].Contains(id.Value);
            return false;
        }

        /// <summary>Recomputes sight at once (normally done every visibility interval).</summary>
        public void RefreshVisibility()
        {
            IndexCombatants();
            for (int f = 0; f < FactionCount; f++) ComputeVisibility(f);
            _visibilityTimer = VisibilityInterval;
        }

        /// <summary>Where an entity is and what it is, for targeting.</summary>
        public bool TryGetTarget(UnitId id, out Vector3 aim, out UnitCategory category, out int faction)
        {
            var u = Get(id);
            if (u != null) { aim = u.Position + Vector3.up * 2f; category = u.Def.category; faction = u.Faction; return true; }
            var b = GetBuilding(id);
            if (b != null) { aim = b.Position + Vector3.up * Mathf.Max(1f, b.Def.height * 0.5f); category = UnitCategory.Building; faction = b.Faction; return true; }
            aim = default; category = default; faction = -1;
            return false;
        }

        /// <summary>
        /// Terrain line of sight between two points (technical plan §4.3: sight and radar use
        /// the shared TerrainQuery). Samples every 25 m; blocked where the ground rises above the line.
        /// </summary>
        public static bool HasLineOfSight(ITerrainQuery terrain, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = new Vector2(d.x, d.z).magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 25f));
            for (int i = 1; i < steps; i++)
            {
                Vector3 p = from + d * (i / (float)steps);
                if (terrain.GetHeight(p.x, p.z) > p.y + 0.5f) return false;
            }
            return true;
        }

        static Vector3 Eye(UnitState u) => u.Position + Vector3.up * (u.Def.IsAir ? 0f : 3f);
        static Vector3 Eye(BuildingState b) => b.Position + Vector3.up * (Mathf.Max(2f, b.Def.height) + 2f);

        // ---------------------------------------------------------------- tick

        void TickCombat(float dt)
        {
            _visibilityTimer -= dt;
            if (_visibilityTimer <= 0f) RefreshVisibility();
            else IndexCombatants(); // Movement between sight updates affects weapon range.
            TickRadar(dt);

            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u.Cooldown > 0f) u.Cooldown -= dt;
                if (!u.Def.IsArmed || u.Flight != FlightState.Airborne) continue;
                UnitTick(u, dt);
            }
            for (int i = 0; i < _buildings.Count; i++)
            {
                var b = _buildings[i];
                if (!b.Complete || !b.Def.IsArmed) continue;
                b.Cooldown -= dt;
                if (b.Cooldown > 0f) continue;
                var target = NearestTarget(b.Faction, b.Position, b.Def.attackRange, b.Def.targets);
                if (target.IsValid) { b.Cooldown = b.Def.cooldown; Hit(b.Id, target, b.Def.damage); }
            }
            Reap();
        }

        void UnitTick(UnitState u, float dt)
        {
            UnitId target = UnitId.None;
            if (u.Order == UnitOrder.Attack)
            {
                if (!TryGetTarget(u.AttackTarget, out Vector3 aim, out _, out _) || !IsVisible(u.Faction, u.AttackTarget))
                {
                    // Target destroyed or out of sight: the order ends (no firing at radar pings).
                    StopUnit(u);
                }
                else
                {
                    target = u.AttackTarget;
                    float dist = Range(u, aim);
                    if (u.Def.movementKind == MovementKind.FixedWing)
                    {
                        u.Path.Clear();
                        u.LoiterCentre = aim;
                    }
                    else if (dist > u.Def.attackRange * 0.95f)
                    {
                        u.RepathTimer -= dt;
                        if (u.Path.Count == 0 || u.RepathTimer <= 0f)
                        {
                            u.RepathTimer = 1f;
                            ApproachTarget(u, new Vector2(aim.x, aim.z));
                        }
                    }
                    else u.Path.Clear(); // in range: stop and fire
                }
            }
            if (!target.IsValid) target = NearestTarget(u.Faction, u.Position, u.Def.attackRange, u.Def.targets);
            if (!target.IsValid || u.Cooldown > 0f || u.Ammo <= 0) return;
            if (!TryGetTarget(target, out Vector3 at, out _, out _) || Range(u, at) > u.Def.attackRange) return;
            u.Ammo--;
            u.Cooldown = u.Def.cooldown;
            Hit(u.Id, target, u.Def.damage);
        }

        void ApproachTarget(UnitState u, Vector2 target)
        {
            if (u.Def.movementKind == MovementKind.Ground)
            {
                if (!GroundPathing.Plan(Terrain, Fords, u.Flat, target, u.Path)) u.Path.Clear();
            }
            else
            {
                u.Path.Clear();
                u.Path.Add(new Vector3(target.x, Terrain.GetHeight(target.x, target.y), target.y));
            }
        }

        /// <summary>Weapon distance: horizontal for ground-to-ground, full 3D when air is involved.</summary>
        static float Range(UnitState u, Vector3 aim) =>
            u.Def.IsAir || aim.y - u.Position.y > 30f ? Vector3.Distance(u.Position, aim) : Vector2.Distance(u.Flat, new Vector2(aim.x, aim.z));

        /// <summary>The nearest enemy the faction sees, in range, of a category the weapon may engage.</summary>
        UnitId NearestTarget(int faction, Vector3 from, float range, TargetMask mask)
        {
            UnitId best = UnitId.None;
            float bestD = float.MaxValue;
            int enemy = 1 - faction, bestIndex = int.MaxValue;
            if ((mask & (TargetMask.Ground | TargetMask.Air)) != 0)
                foreach (int i in _mobile[enemy].Near(from, range))
                {
                    var e = _units[i];
                    if (e.Faction == faction || (mask & UnitDefinition.Mask(e.Def.category)) == 0) continue;
                    if (!_visible[faction].Contains(e.Id.Value)) continue;
                    float d = Vector3.Distance(from, e.Position);
                    if (d <= range && (d < bestD || (d == bestD && i < bestIndex))) { bestIndex = i; bestD = d; best = e.Id; }
                }
            if ((mask & TargetMask.Building) != 0 && !best.IsValid)
                foreach (int i in _fixed[enemy].Near(from, range + _fixed[enemy].Padding))
                {
                    var b = _buildings[i];
                    if (b.Faction == faction || !_visible[faction].Contains(b.Id.Value)) continue;
                    float d = Mathf.Max(0f, b.Area.DistanceTo(new Vector2(from.x, from.z)));
                    if (d <= range && (d < bestD || (d == bestD && i < bestIndex))) { bestIndex = i; bestD = d; best = b.Id; }
                }
            return best;
        }

        void Hit(UnitId attacker, UnitId target, float damage)
        {
            var u = Get(target);
            if (u != null) u.Hp -= damage;
            else
            {
                var b = GetBuilding(target);
                if (b == null) return;
                b.Hp -= damage;
            }
            Fired?.Invoke(attacker, target);
        }

        void Reap()
        {
            for (int i = _units.Count - 1; i >= 0; i--)
                if (_units[i].Hp <= 0f) Remove(_units[i]);
            for (int i = _buildings.Count - 1; i >= 0; i--)
                if (_buildings[i].Hp <= 0f) RemoveBuilding(_buildings[i]);
        }

        // ---------------------------------------------------------------- sight

        void ComputeVisibility(int f)
        {
            var set = _visible[f];
            set.Clear();
            foreach (var s in Sectors)
            {
                var p = s.Def.point;
                if (Seen(f, new Vector3(p.x, Terrain.GetHeight(p.x, p.y) + 2, p.y))) s.KnownOwner[f] = s.Owner;
            }
            foreach (var e in _units)
            {
                if (e.Faction == f) continue;
                if (Seen(f, e.Position + Vector3.up * 2f)) set.Add(e.Id.Value);
            }
            foreach (var b in _buildings)
            {
                if (b.Faction == f) continue;
                // Any corner or the top of the structure in sight counts.
                if (Seen(f, b.Position + Vector3.up * Mathf.Max(1f, b.Def.height)) ||
                    Seen(f, new Vector3(b.Area.ToWorld(b.Area.Half).x, b.GroundHeight + 1f, b.Area.ToWorld(b.Area.Half).y)) ||
                    Seen(f, new Vector3(b.Area.ToWorld(-b.Area.Half).x, b.GroundHeight + 1f, b.Area.ToWorld(-b.Area.Half).y)))
                {
                    set.Add(b.Id.Value);
                    b.SeenBy[f] = true;
                }
            }
        }

        bool Seen(int f, Vector3 point)
        {
            foreach (int i in _mobile[f].Near(point, _mobile[f].Sight))
            {
                var o = _units[i];
                if (o.Faction != f) continue;
                float r = o.Def.sightRange;
                if ((o.Position - point).sqrMagnitude > r * r) continue;
                if (HasLineOfSight(Terrain, Eye(o), point)) return true;
            }
            foreach (int i in _fixed[f].Near(point, _fixed[f].Sight))
            {
                var o = _buildings[i];
                if (o.Faction != f || !o.Complete) continue;
                float r = o.Def.sightRange;
                if ((o.Position - point).sqrMagnitude > r * r) continue;
                if (HasLineOfSight(Terrain, Eye(o), point)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- radar

        void TickRadar(float dt)
        {
            for (int i = _contacts.Count - 1; i >= 0; i--)
                if (_contacts[i].Expires <= Time) _contacts.RemoveAt(i);
            foreach (var b in _buildings)
            {
                if (!b.Complete || b.Def.radarRange <= 0f) continue;
                b.RadarTimer -= dt;
                if (b.RadarTimer > 0f) continue;
                b.RadarTimer = RadarSweep;
                Sweep(b);
            }
        }

        /// <summary>One radar sweep: enemies in coverage and not in normal sight become anonymous pings.</summary>
        void Sweep(BuildingState radar)
        {
            Vector3 antenna = Eye(radar) + Vector3.up * 8f;
            float r = radar.Def.radarRange;
            foreach (var e in _units)
            {
                if (e.Faction == radar.Faction || _visible[radar.Faction].Contains(e.Id.Value)) continue;
                Vector3 p = e.Position + Vector3.up * 2f;
                if ((p - antenna).sqrMagnitude > r * r) continue;
                if (!HasLineOfSight(Terrain, antenna, p)) continue;
                _contacts.Add(new RadarContact(radar.Faction, p, Time + PingDuration));
            }
        }

        // ---------------------------------------------------------------- orders

        CommandResult ExecuteAttack(GameCommand cmd, List<UnitState> units, ref int rejected, ref string reason)
        {
            if (!TryGetTarget(cmd.TargetEntity, out _, out UnitCategory cat, out int targetFaction))
                return new CommandResult(0, rejected + units.Count, "target not found");
            if (targetFaction == cmd.IssuerFaction)
                return new CommandResult(0, rejected + units.Count, "cannot attack own units");
            if (!IsVisible(cmd.IssuerFaction, cmd.TargetEntity))
                return new CommandResult(0, rejected + units.Count, "target not visible");
            int accepted = 0;
            foreach (var u in units)
            {
                if (!u.Def.IsArmed) { rejected++; reason = "unarmed"; continue; }
                if (!u.Def.CanTarget(cat)) { rejected++; reason = "cannot target that"; continue; }
                Depart(u);
                u.Order = UnitOrder.Attack;
                u.Route = null;
                u.AttackTarget = cmd.TargetEntity;
                u.Blocked = "";
                u.RepathTimer = 0f;
                accepted++;
            }
            return new CommandResult(accepted, rejected, reason);
        }
    }
}
