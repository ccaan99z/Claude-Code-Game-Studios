using AirRTS.Data;
using AirRTS.World;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>
    /// Kinematic movement models (technical plan §5). No flight physics:
    /// ground units drive along waypoints and never enter deep water, helicopters
    /// can hover, fixed-wing aircraft keep at least their minimum speed and circle
    /// when they have no destination.
    /// </summary>
    public static class UnitMovement
    {
        /// <summary>Distance at which a waypoint counts as reached, metres.</summary>
        public const float ArriveDistance = 4f;

        /// <summary>Advances one unit by <paramref name="dt"/> seconds.</summary>
        public static void Step(UnitState u, ITerrainQuery terrain, float dt)
        {
            u.PreviousPosition = u.Position;
            switch (u.Def.movementKind)
            {
                case MovementKind.Ground: StepGround(u, terrain, dt); break;
                case MovementKind.Helicopter: StepHelicopter(u, terrain, dt); break;
                case MovementKind.FixedWing: StepFixedWing(u, terrain, dt); break;
            }
        }

        static void StepGround(UnitState u, ITerrainQuery terrain, float dt)
        {
            if (u.Path.Count == 0) { u.Speed = 0f; return; }
            Vector3 target = u.Path[0];
            Vector2 to = new Vector2(target.x - u.Position.x, target.z - u.Position.z);
            float dist = to.magnitude;
            if (dist < ArriveDistance) { NextWaypoint(u); return; }

            float wanted = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(u.Heading, wanted);
            u.Heading = Mathf.MoveTowardsAngle(u.Heading, wanted, u.Def.turnRateDegrees * dt);

            // Slow down for sharp turns and on the final approach.
            float limit = u.Def.maxSpeed * Mathf.Clamp01(1f - Mathf.Abs(delta) / 120f);
            if (u.Path.Count == 1) limit = Mathf.Min(limit, Mathf.Sqrt(2f * u.Def.acceleration * dist));
            u.Speed = Mathf.MoveTowards(u.Speed, limit, u.Def.acceleration * dt);

            Vector3 step = u.Forward * Mathf.Min(u.Speed * dt, dist);
            Vector3 next = u.Position + step;
            float ground = terrain.GetHeight(next.x, next.z);
            if (ground < terrain.WaterLevel)
            {
                // Deep water is impassable: stop at the bank instead of driving in.
                u.Speed = 0f;
                u.Path.Clear();
                u.Order = UnitOrder.Idle;
                u.Blocked = "water";
                return;
            }
            next.y = ground;
            u.Position = next;
        }

        static void StepHelicopter(UnitState u, ITerrainQuery terrain, float dt)
        {
            float wantedAlt = terrain.GetHeight(u.Position.x, u.Position.z) + u.Def.cruiseAltitude;
            if (u.Path.Count > 0)
            {
                Vector3 target = u.Path[0];
                Vector2 to = new Vector2(target.x - u.Position.x, target.z - u.Position.z);
                float dist = to.magnitude;
                if (dist < ArriveDistance && u.Speed < 2f) NextWaypoint(u);
                else
                {
                    float wanted = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
                    u.Heading = Mathf.MoveTowardsAngle(u.Heading, wanted, u.Def.turnRateDegrees * dt);
                    float limit = Mathf.Min(u.Def.maxSpeed, Mathf.Sqrt(2f * u.Def.acceleration * dist));
                    u.Speed = Mathf.MoveTowards(u.Speed, limit, u.Def.acceleration * dt);
                    // Helicopters can fly sideways, so move straight at the target.
                    Vector2 dir = dist > 0.001f ? to / dist : Vector2.zero;
                    float move = Mathf.Min(u.Speed * dt, dist);
                    u.Position.x += dir.x * move;
                    u.Position.z += dir.y * move;
                }
            }
            else u.Speed = Mathf.MoveTowards(u.Speed, 0f, u.Def.acceleration * dt); // hover in place

            u.Position.y = Mathf.MoveTowards(u.Position.y, wantedAlt, 25f * dt);
            u.Position.y = Mathf.Max(u.Position.y, terrain.GetHeight(u.Position.x, u.Position.z) + 5f);
        }

        static void StepFixedWing(UnitState u, ITerrainQuery terrain, float dt)
        {
            var d = u.Def;
            Vector3 aim = u.LoiterCentre;
            bool loiter = u.Path.Count == 0;
            if (!loiter)
            {
                aim = u.Path[0];
                float dist = Vector2.Distance(new Vector2(aim.x, aim.z), u.Flat);
                if (dist < TurnRadius(d, u.Speed) * 0.6f)
                {
                    // Reached: circle the destination instead of stopping.
                    u.LoiterCentre = aim;
                    NextWaypoint(u);
                    loiter = u.Path.Count == 0;
                    if (!loiter) aim = u.Path[0];
                }
            }

            float targetSpeed;
            if (loiter)
            {
                // Fly a circle of a little more than the turn radius around the loiter centre.
                float r = TurnRadius(d, d.minSpeed) * 1.5f;
                Vector2 c = new Vector2(u.LoiterCentre.x, u.LoiterCentre.z);
                Vector2 off = u.Flat - c;
                if (off.sqrMagnitude < 1f) off = new Vector2(r, 0f);
                Vector2 radial = off.normalized;
                Vector2 tangent = new Vector2(-radial.y, radial.x); // counter-clockwise
                Vector2 goal = c + radial * r + tangent * r;
                aim = new Vector3(goal.x, 0f, goal.y);
                targetSpeed = d.minSpeed;
            }
            else targetSpeed = d.maxSpeed;

            Vector2 to = new Vector2(aim.x - u.Position.x, aim.z - u.Position.z);
            float wanted = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            u.Heading = Mathf.MoveTowardsAngle(u.Heading, wanted, d.turnRateDegrees * dt);
            u.Speed = Mathf.Clamp(Mathf.MoveTowards(u.Speed, targetSpeed, d.acceleration * dt), d.minSpeed, d.maxSpeed);

            Vector3 next = u.Position + u.Forward * (u.Speed * dt);
            float wantedAlt = terrain.GetHeight(next.x, next.z) + d.cruiseAltitude;
            next.y = Mathf.MoveTowards(u.Position.y, wantedAlt, 40f * dt);
            next.y = Mathf.Max(next.y, terrain.GetHeight(next.x, next.z) + d.cruiseAltitude * 0.5f);
            // Stay over the map: bend back towards the centre near the edge.
            float size = terrain.MapSize;
            if (next.x < 0f || next.z < 0f || next.x > size || next.z > size)
            {
                u.LoiterCentre = new Vector3(Mathf.Clamp(next.x, 600f, size - 600f), 0f, Mathf.Clamp(next.z, 600f, size - 600f));
                if (u.Path.Count == 0 && u.Order == UnitOrder.Move) u.Order = UnitOrder.Idle;
            }
            u.Position = next;
        }

        /// <summary>Radius of the tightest turn at <paramref name="speed"/>.</summary>
        public static float TurnRadius(UnitDefinition d, float speed) =>
            Mathf.Max(speed, 1f) / (d.turnRateDegrees * Mathf.Deg2Rad);

        static void NextWaypoint(UnitState u)
        {
            u.Path.RemoveAt(0);
            if (u.Path.Count == 0 && u.Order == UnitOrder.Move) u.Order = UnitOrder.Idle;
        }
    }
}
