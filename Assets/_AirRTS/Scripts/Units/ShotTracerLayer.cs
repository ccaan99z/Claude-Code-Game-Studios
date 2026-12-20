using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>Short-lived shot lines in the shooter's team colour (pooled LineRenderers). Display only.</summary>
    public sealed class ShotTracerLayer
    {
        const float Life = 0.25f;
        readonly Material _material;
        readonly List<LineRenderer> _lines = new List<LineRenderer>();
        readonly List<float> _age = new List<float>();
        Transform _root;

        public ShotTracerLayer(Material material) { _material = material; }

        public int ActiveCount { get; private set; }

        public void Add(Vector3 from, Vector3 to, int faction)
        {
            if (_root == null) _root = new GameObject("ShotTracers").transform;
            int i = _age.FindIndex(a => a >= Life);
            if (i < 0)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(_root, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.widthMultiplier = 1.5f;
                _lines.Add(lr);
                _age.Add(0f);
                i = _lines.Count - 1;
            }
            var l = _lines[i];
            l.sharedMaterial = UnitVisuals.Tint(_material, "Tracer " + faction, faction == 0 ? new Color(0.55f, 0.75f, 1f) : new Color(1f, 0.55f, 0.4f));
            l.SetPosition(0, from);
            l.SetPosition(1, to);
            l.gameObject.SetActive(true);
            _age[i] = 0f;
        }

        public void Tick(float dt)
        {
            int n = 0;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_age[i] >= Life) continue;
                _age[i] += dt;
                if (_age[i] >= Life) _lines[i].gameObject.SetActive(false);
                else n++;
            }
            ActiveCount = n;
        }
    }
}
