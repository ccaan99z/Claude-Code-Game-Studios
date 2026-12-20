using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Buildings
{
    /// <summary>
    /// Shows one <see cref="BuildingState"/>: model (rising while under
    /// construction), strategic symbol and a footprint outline when selected.
    /// Reads state only.
    /// </summary>
    public sealed class BuildingView : MonoBehaviour
    {
        public BuildingState State { get; private set; }
        public GameObject Model { get; private set; }
        public GameObject Symbol { get; private set; }
        Transform _body, _antenna;
        Vector3 _modelScale;
        Renderer[] _bodyRenderers;
        Material _built, _site;
        LineRenderer _outline;
        bool _selected, _strategic, _hidden, _shownComplete;

        static readonly Color Concrete = new Color(0.55f, 0.55f, 0.53f);
        static readonly Color SiteColor = new Color(0.85f, 0.75f, 0.35f);

        public void Initialize(BuildingState state, Material baseMaterial, Material symbolMaterial, float symbolSize)
        {
            State = state;
            name = $"{state.Def.id}_{(state.Faction == 0 ? "A" : "B")}{state.Id.Value}";
            transform.SetPositionAndRotation(state.Position, Quaternion.Euler(0f, state.Area.Yaw, 0f));

            Color team = UnitVisuals.FactionColors[state.Faction];
            Vector2 size = state.Def.footprint;
            Model = BuildingVisuals.CreateModel(state, transform);
            if (Model != null)
            {
                _modelScale = Model.transform.localScale;
                if (state.Def.id == "radar_station") _antenna = Model.transform.Find("Antenna");
            }
            else
            {
                Model = new GameObject("Model");
                Model.transform.SetParent(transform, false);
                bool flat = state.Def.socketKind == "runway" || state.Def.socketKind == "helipad" || state.Def.id == "forward_airfield";
                _built = UnitVisuals.Tint(baseMaterial, flat ? "Concrete" : "Building " + state.Faction, flat ? Concrete : Color.Lerp(team, Color.gray, 0.35f));
                _site = UnitVisuals.Tint(baseMaterial, "Site", SiteColor);

                if (state.Def.socketKind == "runway")
                {
                    // Runway strip on the left, taxiway on the right of the footprint.
                    Part(Model.transform, "Strip", new Vector3(-size.x * 0.5f + 22f, 0.3f, 0f), new Vector3(45f, 0.6f, size.y - 20f), _built);
                    Part(Model.transform, "Taxiway", new Vector3(size.x * 0.5f - 12f, 0.25f, 0f), new Vector3(20f, 0.5f, size.y - 120f), _built);
                    _body = Model.transform;
                }
                else
                {
                    _body = Part(Model.transform, "Body", new Vector3(0f, state.Def.height * 0.5f, 0f),
                                 new Vector3(size.x, state.Def.height, size.y), _built).transform;
                    if (!flat)
                    {
                        // Team-coloured roof band so ownership reads from above.
                        var band = Part(_body, "Roof", new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 0.04f, 0.6f),
                                        UnitVisuals.Tint(baseMaterial, "Team " + state.Faction, team));
                        band.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                    }
                }
                _bodyRenderers = System.Array.FindAll(Model.GetComponentsInChildren<Renderer>(), r => r.name != "Roof");
            }

            Symbol = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(Symbol.GetComponent<Collider>());
            Symbol.name = "Symbol";
            Symbol.transform.SetParent(transform, false);
            float s = Mathf.Max(symbolSize * 0.8f, Mathf.Max(size.x, size.y) * 0.5f);
            if (state.Def.socketKind == "runway") s = symbolSize * 0.6f;
            Symbol.transform.localScale = new Vector3(s, s, 1f);
            Symbol.GetComponent<MeshRenderer>().sharedMaterial =
                UnitVisuals.Tint(symbolMaterial, "BuildingSymbol " + state.Faction, Color.Lerp(team, Color.white, 0.25f));

            var outlineGo = new GameObject("Outline");
            outlineGo.transform.SetParent(transform, false);
            _outline = outlineGo.AddComponent<LineRenderer>();
            _outline.loop = true;
            _outline.useWorldSpace = false;
            _outline.positionCount = 4;
            float hx = size.x * 0.5f + 3f, hz = size.y * 0.5f + 3f;
            _outline.SetPosition(0, new Vector3(-hx, 1f, -hz));
            _outline.SetPosition(1, new Vector3(-hx, 1f, hz));
            _outline.SetPosition(2, new Vector3(hx, 1f, hz));
            _outline.SetPosition(3, new Vector3(hx, 1f, -hz));
            _outline.widthMultiplier = 1.5f;
            _outline.sharedMaterial = UnitVisuals.Tint(symbolMaterial, "Ring", new Color(0.4f, 1f, 0.5f));
            _outline.enabled = false;

            _shownComplete = !state.Complete;
            Sync(false);
            ApplyVisibility();
        }

        static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            _outline.enabled = selected && !_hidden;
        }

        public void SetHidden(bool hidden)
        {
            if (_hidden == hidden) return;
            _hidden = hidden;
            ApplyVisibility();
        }

        public bool Hidden => _hidden;

        public void Sync(bool strategic)
        {
            var s = State;
            if (_bodyRenderers == null)
            {
                var scale = _modelScale;
                if (!s.Complete) scale.y *= Mathf.Lerp(0.08f, 1f, s.Progress);
                Model.transform.localScale = scale;
                if (_antenna && s.Complete) _antenna.Rotate(Vector3.up, 60f * Time.deltaTime, Space.Self);
            }
            else if (s.Complete != _shownComplete)
            {
                _shownComplete = s.Complete;
                foreach (var r in _bodyRenderers) r.sharedMaterial = s.Complete ? _built : _site;
            }
            if (s.Def.socketKind != "runway" && _body != null)
            {
                float k = s.Complete ? 1f : Mathf.Lerp(0.08f, 1f, s.Progress);
                _body.localScale = new Vector3(s.Def.footprint.x, s.Def.height * k, s.Def.footprint.y);
                _body.localPosition = new Vector3(0f, s.Def.height * k * 0.5f, 0f);
            }
            Symbol.transform.rotation = Quaternion.Euler(90f, 45f, 0f);
            Symbol.transform.position = s.Position + Vector3.up * 25f;
            if (strategic != _strategic) { _strategic = strategic; ApplyVisibility(); }
        }

        void ApplyVisibility()
        {
            Model.SetActive(!_hidden && !_strategic);
            Symbol.SetActive(!_hidden && _strategic);
            _outline.enabled = _selected && !_hidden;
        }
    }
}
