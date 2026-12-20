using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AirRTS.Core
{
    /// <summary>Sector control points on the ground and strategic map, coloured by the owner the viewer knows; the selected carrier's route line.</summary>
    public sealed class SectorMarkers : MonoBehaviour
    {
        GameSession _session;
        Camera _camera;
        readonly List<(SectorState sector, LineRenderer ring, Renderer disk, Text label)> _markers =
            new List<(SectorState, LineRenderer, Renderer, Text)>();
        MaterialPropertyBlock _color; // created in Initialize: Unity forbids it in field initializers
        LineRenderer _route;
        long _labelTick = -1;
        int _labelViewer = -1;

        public void Initialize(GameSession session, Material material)
        {
            _session = session;
            _color = new MaterialPropertyBlock();
            _camera = session.Bootstrap.CameraController.GetComponent<Camera>();
            var terrain = session.Sim.Terrain;
            Vector3 Ground(Vector2 p, float lift) => new Vector3(p.x, terrain.GetHeight(p.x, p.y) + lift, p.y);
            LineRenderer Line(string name, int count)
            {
                var line = new GameObject(name).AddComponent<LineRenderer>();
                line.transform.SetParent(transform);
                line.sharedMaterial = material;
                line.widthMultiplier = 3;
                line.positionCount = count;
                return line;
            }
            _route = Line("Supply route", 33);
            _route.enabled = false;
            foreach (var s in session.Sim.Sectors)
            {
                var ring = Line(s.Def.id, 96);
                ring.loop = true;
                for (int i = 0; i < ring.positionCount; i++)
                {
                    float angle = 2 * Mathf.PI * i / ring.positionCount;
                    ring.SetPosition(i, Ground(s.Def.point + s.Def.radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 2));
                }
                var disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(disk.GetComponent<Collider>());
                disk.transform.SetParent(transform);
                disk.transform.position = Ground(s.Def.point, 28);
                disk.transform.localScale = new Vector3(135, 1, 135);
                var renderer = disk.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                var canvas = new GameObject("Sector", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.transform.SetParent(transform);
                canvas.transform.position = Ground(s.Def.point, 45);
                var label = new GameObject("Name", typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
                label.transform.SetParent(canvas.transform, false);
                label.rectTransform.sizeDelta = new Vector2(560, 80);
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.fontSize = 32;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                _markers.Add((s, ring, renderer, label));
            }
        }

        void LateUpdate()
        {
            if (_session == null || _color == null) return;
            var sim = _session.Sim;
            int viewer = _session.ViewerFaction;
            bool strategic = _session.Bootstrap.StrategicView.ShowingStrategic;
            bool refreshLabels = _labelTick != sim.TickCount || _labelViewer != viewer;
            _labelTick = sim.TickCount;
            _labelViewer = viewer;
            foreach (var (s, ring, disk, label) in _markers)
            {
                int owner = _session.RevealAll || s.Owner == viewer ? s.Owner : s.KnownOwner[viewer];
                _color.SetColor("_BaseColor", owner == 0 ? new Color(0.15f, 0.55f, 1) :
                    owner == 1 ? new Color(1, 0.2f, 0.15f) : Color.gray);
                ring.enabled = !strategic;
                disk.enabled = strategic;
                (strategic ? disk : ring).SetPropertyBlock(_color);
                bool capturing = s.Claimant == viewer;
                label.enabled = !strategic || capturing;
                label.transform.rotation = _camera.transform.rotation;
                label.transform.localScale = Vector3.one * (strategic ? 4 : 0.5f);
                if (refreshLabels) label.text = s.Def.displayName + (capturing ?
                    $"  %{100 * s.CaptureTicks * sim.TickSeconds / sim.Rules.captureSeconds:0}" : "");
            }

            _route.enabled = false;
            var selection = GetComponent<AirRTS.InputControl.SelectionController>();
            if (!selection) return;
            for (int i = 0; i < selection.Selected.Count; i++)
            {
                var u = sim.Get(selection.Selected[i]);
                if (u == null || u.Route == null || u.Faction != viewer) continue;
                var a = sim.GetBuilding(u.Route.Source);
                var b = sim.GetBuilding(u.Route.Destination);
                if (a == null || b == null) continue;
                _route.enabled = true;
                for (int k = 0; k < _route.positionCount; k++)
                {
                    var p = Vector2.Lerp(a.Area.Centre, b.Area.Centre, k / 32f);
                    _route.SetPosition(k, new Vector3(p.x, sim.Terrain.GetHeight(p.x, p.y) + 2, p.y));
                }
                break;
            }
        }
    }
}
