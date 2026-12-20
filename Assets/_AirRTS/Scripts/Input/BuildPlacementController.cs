using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AirRTS.InputControl
{
    /// <summary>
    /// Construction placement (technical plan §4: preview → validation → order). A ghost
    /// follows the cursor, green when the simulation would accept the site and red with
    /// the reason when not. Airfield structures snap to the nearest matching free slot.
    /// Left click places (Shift keeps placing), right click or Esc cancels, X turns free
    /// structures by 90°. Selected builders are sent to the site.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class BuildPlacementController : MonoBehaviour
    {
        [SerializeField] GameSession _session;
        [SerializeField] SelectionController _selection;
        [SerializeField] Material _ghostMaterial;

        GameObject _ghost;
        Material _ok, _bad, _locked;
        int _releaseFrame = -1;

        /// <summary>The structure being placed, or null.</summary>
        public BuildingDefinition Active { get; private set; }
        public float Yaw { get; private set; }
        /// <summary>Why the current spot is refused, or "" when it is valid.</summary>
        public string Reason { get; private set; } = "";
        /// <summary>The airfield slot the ghost snapped to, or -1.</summary>
        public int Socket { get; private set; } = -1;

        public void Configure(GameSession session, SelectionController selection, Material ghostMaterial)
        {
            _session = session; _selection = selection; _ghostMaterial = ghostMaterial;
        }

        /// <summary>Starts placing <paramref name="def"/>.</summary>
        public void Begin(BuildingDefinition def)
        {
            if (def == null) return;
            End();
            Active = def;
            Yaw = DefaultYaw();
            _ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(_ghost.GetComponent<Collider>());
            _ghost.name = "PlacementGhost";
            _locked ??= UnitVisuals.Tint(_ghostMaterial, "Locked", Color.gray);
            _ok ??= UnitVisuals.Tint(_ghostMaterial, "GhostOk", new Color(0.3f, 1f, 0.4f));
            _bad ??= UnitVisuals.Tint(_ghostMaterial, "GhostBad", new Color(1f, 0.3f, 0.25f));
            _selection.MouseCaptured = true;
        }

        /// <summary>Stops placing.</summary>
        public void End()
        {
            Active = null;
            Socket = -1;
            Reason = "";
            if (_ghost != null) Destroy(_ghost);
            _ghost = null;
            _releaseFrame = Time.frameCount + 1;
        }

        float DefaultYaw()
        {
            // Free structures face the map centre like the base does.
            var map = _session.Bootstrap.Map;
            Vector2 d = map.Center - map.GetStartArea(_selection.ControlledFaction);
            return Mathf.Round(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
        }

        void Update()
        {
            if (_selection == null) return;
            if (Active == null)
            {
                if (_releaseFrame >= 0 && Time.frameCount >= _releaseFrame) { _selection.MouseCaptured = false; _releaseFrame = -1; }
                return;
            }
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { End(); return; }
            if (kb != null && kb.xKey.wasPressedThisFrame) Yaw += 90f;
            if (mouse == null || !_selection.ReadDeviceInput) return;
            if (mouse.rightButton.wasPressedThisFrame) { End(); return; }
            Vector2 screen = mouse.position.ReadValue();
            if (!_selection.TryGroundPoint(screen, out Vector3 p)) return;
            Preview(p);
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                var r = Place(p);
                bool shift = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
                if (r.Ok && !shift) End();
            }
        }

        /// <summary>Updates the ghost and the validation for a world point.</summary>
        public string Preview(Vector3 world)
        {
            var sim = _session.Sim;
            var f = _selection.ControlledFaction;
            Vector2 p = new Vector2(world.x, world.z);
            Socket = Active.placement == PlacementKind.Socket ? NearestSocket(f, Active.socketKind, p) : -1;
            Reason = sim.CheckPlacement(f, Active, p, Yaw, Socket, out var area);
            if (Active.Buildable && sim.Economy[f].Money < Active.cost && Reason == "") Reason = "not enough money";
            if (_ghost != null)
            {
                float h = Mathf.Max(1f, Active.height);
                float ground = sim.Terrain.GetHeight(area.Centre.x, area.Centre.y);
                _ghost.transform.SetPositionAndRotation(new Vector3(area.Centre.x, ground + h * 0.5f, area.Centre.y), Quaternion.Euler(0f, area.Yaw, 0f));
                _ghost.transform.localScale = new Vector3(Active.footprint.x, h, Active.footprint.y);
                _ghost.GetComponent<MeshRenderer>().sharedMaterial = Reason == "" ? _ok : Reason == "slot locked" ? _locked : _bad;
            }
            return Reason;
        }

        /// <summary>Sends the build order for a world point (with the selected builders).</summary>
        public CommandResult Place(Vector3 world)
        {
            Preview(world);
            var builders = new List<UnitId>();
            foreach (var u in _selection.SelectedUnits) if (u.Def.canBuild) builders.Add(u.Id);
            Vector3 at = world;
            if (Socket >= 0) { var c = _session.Sim.Sockets[Socket].Area.Centre; at = new Vector3(c.x, 0f, c.y); }
            return _selection.Issue(GameCommand.Build(_selection.ControlledFaction, Active, at, Yaw, Socket, builders));
        }

        /// <summary>The nearest free own slot of a kind (or the nearest own slot of that kind when all are taken).</summary>
        int NearestSocket(int faction, string kind, Vector2 p)
        {
            int best = -1, bestTaken = -1;
            float bd = float.MaxValue, bdt = float.MaxValue;
            foreach (var s in _session.Sim.Sockets)
            {
                if (s.Faction != faction || s.Kind != kind) continue;
                float d = Vector2.Distance(s.Area.Centre, p);
                if (s.IsFree && d < bd) { bd = d; best = s.Index; }
                if (d < bdt) { bdt = d; bestTaken = s.Index; }
            }
            return best >= 0 ? best : bestTaken;
        }
    }
}
