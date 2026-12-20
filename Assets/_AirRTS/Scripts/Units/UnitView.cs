using AirRTS.Data;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>
    /// Shows one <see cref="UnitState"/>: model in the normal view, flat symbol in the
    /// strategic view, selection ring. Reads state only; never changes it.
    /// </summary>
    public sealed class UnitView : MonoBehaviour
    {
        public UnitState State { get; private set; }
        public GameObject Model { get; private set; }
        public GameObject Symbol { get; private set; }
        LineRenderer _ring;
        Transform _rotor, _tailRotor;

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }
        bool _selected, _strategic, _hidden;

        /// <summary>Builds the view's parts.</summary>
        public void Initialize(UnitState state, Material baseMaterial, Material symbolMaterial, float symbolSize)
        {
            State = state;
            name = $"{state.Def.id}_{(state.Faction == 0 ? "A" : "B")}{state.Id.Value}";
            Model = UnitVisuals.CreateModel(state.Def, state.Faction, transform, baseMaterial);
            _rotor = FindDeep(Model.transform, "Rotor") ?? FindDeep(Model.transform, "MainRotor");
            _tailRotor = FindDeep(Model.transform, "TailRotor");

            Symbol = GameObject.CreatePrimitive(state.Def.IsAir ? PrimitiveType.Quad : PrimitiveType.Quad);
            Destroy(Symbol.GetComponent<Collider>());
            Symbol.name = "Symbol";
            Symbol.transform.SetParent(transform, false);
            float s = symbolSize * (state.Def.category == UnitCategory.Building ? 1.6f : 1f);
            Symbol.transform.localScale = new Vector3(s, s, 1f);
            Symbol.GetComponent<MeshRenderer>().sharedMaterial =
                UnitVisuals.Tint(symbolMaterial, "Symbol " + state.Faction, UnitVisuals.FactionColors[state.Faction]);

            var ringGo = new GameObject("SelectionRing");
            ringGo.transform.SetParent(transform, false);
            _ring = ringGo.AddComponent<LineRenderer>();
            _ring.loop = true;
            _ring.useWorldSpace = false;
            _ring.positionCount = 32;
            float r = state.Def.radius * (state.Def.movementKind == MovementKind.FixedWing ? 2.2f : 1.6f);
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                _ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r));
            }
            _ring.widthMultiplier = Mathf.Max(0.6f, state.Def.radius * 0.15f);
            _ring.sharedMaterial = UnitVisuals.Tint(symbolMaterial, "Ring", new Color(0.4f, 1f, 0.5f));
            _ring.enabled = false;
            Sync(1f, false);
            ApplyVisibility();
        }

        /// <summary>Shows or hides the selection ring.</summary>
        public void SetSelected(bool selected)
        {
            _selected = selected;
            if (_ring != null) _ring.enabled = selected && !_hidden;
        }

        /// <summary>Hides the unit entirely (enemy outside the viewer's sight, P0.4).</summary>
        public void SetHidden(bool hidden)
        {
            if (_hidden == hidden) return;
            _hidden = hidden;
            ApplyVisibility();
        }

        public bool Hidden => _hidden;

        /// <summary>Moves the view to the state, interpolated between the last two ticks.</summary>
        public void Sync(float alpha, bool strategic)
        {
            var s = State;
            Vector3 pos = Vector3.Lerp(s.PreviousPosition, s.Position, alpha);
            float bank = 0f;
            if (s.Def.movementKind == MovementKind.FixedWing && s.Flight == FlightState.Airborne) bank = s.Path.Count == 0 ? 25f : 10f;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, s.Heading, 0f));
            Model.transform.localRotation = Quaternion.Euler(0f, 0f, bank);
            if (_rotor != null) _rotor.Rotate(0f, 1440f * Time.deltaTime, 0f, Space.Self);
            if (_tailRotor != null) _tailRotor.Rotate(2400f * Time.deltaTime, 0f, 0f, Space.Self);

            // Symbol lies flat above the ground, facing up, in the strategic layer.
            Symbol.transform.rotation = Quaternion.Euler(90f, 45f, 0f);
            Symbol.transform.position = new Vector3(pos.x, (s.Def.IsAir ? pos.y : pos.y + 30f), pos.z);
            if (_ring != null && s.Def.IsAir)
                _ring.transform.localPosition = Vector3.zero;

            if (strategic != _strategic) { _strategic = strategic; ApplyVisibility(); }
        }

        void ApplyVisibility()
        {
            Model.SetActive(!_hidden && !_strategic);
            Symbol.SetActive(!_hidden && _strategic);
            if (_ring != null) _ring.enabled = _selected && !_hidden;
        }
    }
}
