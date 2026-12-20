using AirRTS.Core;
using UnityEngine;
using System.Collections.Generic;

namespace AirRTS.Units
{
    /// <summary>
    /// Draws the viewer's anonymous radar pings: a fading ring at a position and nothing
    /// else (no type, heading or selection). Pooled LineRenderers.
    /// </summary>
    public sealed class RadarPingLayer
    {
        readonly Material _material;
        readonly List<LineRenderer> _pool = new List<LineRenderer>();
        Transform _root;
        static readonly Color PingColor = new Color(1f, 0.6f, 0.15f);

        public RadarPingLayer(Material symbolMaterial) { _material = symbolMaterial; }

        /// <summary>Pings currently drawn (tests).</summary>
        public int ActiveCount { get; private set; }

        public void Sync(Simulation sim, int viewer, bool strategic)
        {
            if (_root == null) _root = new GameObject("RadarPings").transform;
            int n = 0;
            foreach (var c in sim.RadarContacts)
            {
                if (c.Viewer != viewer) continue;
                var lr = Get(n++);
                float life = Mathf.Clamp01((c.Expires - sim.Time) / 6f);
                float r = strategic ? 90f : 40f;
                float pulse = 1f + 0.25f * Mathf.Sin(Time.time * 6f);
                lr.transform.position = c.Position + Vector3.up * (strategic ? 40f : 5f);
                lr.transform.localScale = Vector3.one * r * pulse;
                lr.widthMultiplier = strategic ? 12f : 4f;
                var col = PingColor; col.a = life;
                lr.startColor = lr.endColor = col;
                lr.gameObject.SetActive(true);
            }
            for (int i = n; i < _pool.Count; i++) _pool[i].gameObject.SetActive(false);
            ActiveCount = n;
        }

        LineRenderer Get(int i)
        {
            while (_pool.Count <= i)
            {
                var go = new GameObject("Ping");
                go.transform.SetParent(_root, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.loop = true;
                lr.useWorldSpace = false;
                lr.positionCount = 24;
                for (int k = 0; k < 24; k++)
                {
                    float a = k / 24f * Mathf.PI * 2f;
                    lr.SetPosition(k, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                }
                lr.sharedMaterial = UnitVisuals.Tint(_material, "Ping", PingColor);
                _pool.Add(lr);
            }
            return _pool[i];
        }
    }
}
