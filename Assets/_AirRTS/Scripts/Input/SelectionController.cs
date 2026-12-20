using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Orders;
using AirRTS.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AirRTS.InputControl
{
    /// <summary>
    /// Mouse and keyboard selection and orders for the sandbox (GDD §6.1, §11: one tester
    /// may control both factions). Turns input into <see cref="GameCommand"/>s; the
    /// simulation decides whether they are valid.
    ///
    /// Left click / drag: select own units (Shift adds). Right click: move (or attack an
    /// enemy, from P0.4). H: stop. Ctrl+1..9: make group. 1..9: select group.
    /// F9: switch the controlled faction. Avoids every camera key.
    /// </summary>
    public sealed class SelectionController : MonoBehaviour
    {
        [SerializeField] GameSession _session;
        [SerializeField] Camera _camera;
        [Tooltip("Pixels a press may travel before it becomes a box selection.")]
        [SerializeField] float _dragThreshold = 6f;
        [Tooltip("Read the mouse and keyboard. Off in automated tests.")]
        [SerializeField] bool _readDeviceInput = true;

        readonly List<UnitId> _selected = new List<UnitId>();
        readonly Dictionary<int, int>[] _groupKeys = { new Dictionary<int, int>(), new Dictionary<int, int>() };
        Vector2 _pressPos;
        bool _pressing;

        /// <summary>Faction the player currently controls.</summary>
        public int ControlledFaction { get; private set; }
        /// <summary>Currently selected unit ids (alive or not; see <see cref="SelectedUnits"/>).</summary>
        public IReadOnlyList<UnitId> Selected => _selected;
        /// <summary>The selected own structure, or None (a structure is selected on its own, without units).</summary>
        public UnitId SelectedBuilding { get; private set; }
        /// <summary>The selected structure's state, or null.</summary>
        public BuildingState SelectedBuildingState => _session != null && _session.Sim != null ? _session.Sim.GetBuilding(SelectedBuilding) : null;
        /// <summary>While true (building placement), mouse clicks are left to another controller.</summary>
        public bool MouseCaptured { get; set; }
        /// <summary>The screen rectangle being dragged, if any.</summary>
        public Rect? DragRect { get; private set; }
        /// <summary>Last command outcome, for the HUD.</summary>
        public string LastMessage { get; private set; } = "";

        public bool ReadDeviceInput { get => _readDeviceInput; set => _readDeviceInput = value; }

        public event System.Action<int> FactionChanged;

        public void Configure(GameSession session, Camera cam) { _session = session; _camera = cam; }

        /// <summary>Living selected units.</summary>
        public IEnumerable<UnitState> SelectedUnits
        {
            get
            {
                foreach (var id in _selected)
                {
                    var u = _session.Sim.Get(id);
                    if (u != null) yield return u;
                }
            }
        }

        void Update()
        {
            if (_session == null || _session.Sim == null) return;
            _selected.RemoveAll(id => _session.Sim.Get(id) == null);
            if (SelectedBuilding.IsValid && _session.Sim.GetBuilding(SelectedBuilding) == null) SelectedBuilding = UnitId.None;
            if (_readDeviceInput) ReadInput();
            RefreshRings();
        }

        void ReadInput()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f9Key.wasPressedThisFrame) SetControlledFaction(1 - ControlledFaction, true);
                if (kb.f10Key.wasPressedThisFrame)
                {
                    _session.RevealAll = !_session.RevealAll;
                    LastMessage = _session.RevealAll ? "Savaş sisi kapalı (test)" : "Savaş sisi açık";
                }
                if (kb.hKey.wasPressedThisFrame) Issue(GameCommand.Stop(ControlledFaction, _selected));
                if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) _session.TimeScale = _session.TimeScale >= 1f ? _session.TimeScale * 2f : 1f;
                if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) _session.TimeScale = _session.TimeScale > 1f ? _session.TimeScale * 0.5f : 1f;
                bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                if (ctrl && kb.mKey.wasPressedThisFrame) AddSandboxMoney();
                for (int n = 1; n <= 9; n++)
                {
                    var key = kb[Key.Digit1 + (n - 1)];
                    if (!key.wasPressedThisFrame) continue;
                    if (ctrl) AssignGroup(n); else SelectGroup(n);
                }
            }
            if (ChoosingRoute && (kb?.escapeKey.wasPressedThisFrame == true || mouse?.rightButton.wasPressedThisFrame == true))
            {
                ChoosingRoute = false;
                LastMessage = "";
                return;
            }
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            if (MouseCaptured) { _pressing = false; DragRect = null; return; }
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUi && !_pressing) return;
            if (ChoosingRoute)
            {
                if (mouse.leftButton.wasPressedThisFrame) ClickSelect(pos, false);
                return;
            }
            bool shift = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

            if (mouse.leftButton.wasPressedThisFrame) { _pressing = true; _pressPos = pos; }
            if (_pressing)
            {
                if (Vector2.Distance(pos, _pressPos) > _dragThreshold)
                    DragRect = Rect.MinMaxRect(Mathf.Min(pos.x, _pressPos.x), Mathf.Min(pos.y, _pressPos.y),
                                               Mathf.Max(pos.x, _pressPos.x), Mathf.Max(pos.y, _pressPos.y));
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    if (DragRect.HasValue) SelectInRect(DragRect.Value, shift);
                    else ClickSelect(pos, shift);
                    _pressing = false;
                    DragRect = null;
                }
            }
            if (mouse.rightButton.wasPressedThisFrame) CommandAt(pos);
        }

        /// <summary>Changes the controlled faction and clears the selection.</summary>
        public void SetControlledFaction(int faction, bool moveCamera)
        {
            ChoosingRoute = false;
            ControlledFaction = Mathf.Clamp(faction, 0, Simulation.FactionCount - 1);
            _selected.Clear();
            SelectedBuilding = UnitId.None;
            if (moveCamera && _session.Bootstrap.CameraController != null)
                _session.Bootstrap.CameraController.JumpTo(_session.Bootstrap.Map.GetStartArea(ControlledFaction));
            LastMessage = ControlledFaction == 0 ? "Kontrol: A (mavi)" : "Kontrol: B (kırmızı)";
            _session.ViewerFaction = ControlledFaction;
            FactionChanged?.Invoke(ControlledFaction);
        }

        /// <summary>Selects own units whose screen position falls inside <paramref name="rect"/>.</summary>
        public void SelectInRect(Rect rect, bool add)
        {
            if (!add) _selected.Clear();
            SelectedBuilding = UnitId.None;
            foreach (var v in _session.Views)
            {
                var u = v.State;
                if (u.Faction != ControlledFaction || v.Hidden) continue;
                Vector3 sp = _camera.WorldToScreenPoint(v.transform.position);
                if (sp.z > 0f && rect.Contains(new Vector2(sp.x, sp.y)) && !_selected.Contains(u.Id)) _selected.Add(u.Id);
            }
        }

        /// <summary>Selects the own unit under the cursor (or clears the selection).</summary>
        public void ClickSelect(Vector2 screen, bool add)
        {
            if (ChoosingRoute)
            {
                var site = PickBuilding(screen, true);
                if (site == null) return;
                if (!_source.IsValid)
                {
                    _source = site.State.Id;
                    LastMessage = "Rota: hedef seç";
                }
                else
                {
                    ChoosingRoute = false;
                    Issue(GameCommand.SetRoute(ControlledFaction, Carriers(), _source, site.State.Id));
                }
                return;
            }
            var v = PickView(screen, ownOnly: true);
            if (!add) _selected.Clear();
            SelectedBuilding = UnitId.None;
            if (v == null)
            {
                var b = PickBuilding(screen, ownOnly: true);
                if (b != null && !add) { _selected.Clear(); SelectedBuilding = b.State.Id; }
                return;
            }
            if (add && _selected.Contains(v.State.Id)) _selected.Remove(v.State.Id);
            else _selected.Add(v.State.Id);
        }

        /// <summary>The visible unit view nearest to a screen point, within its on-screen size.</summary>
        public UnitView PickView(Vector2 screen, bool ownOnly)
        {
            UnitView best = null;
            float bestD = float.MaxValue;
            foreach (var v in _session.Views)
            {
                if (v.Hidden || (ownOnly && v.State.Faction != ControlledFaction)) continue;
                Vector3 sp = _camera.WorldToScreenPoint(v.transform.position);
                if (sp.z <= 0f) continue;
                float d = Vector2.Distance(screen, new Vector2(sp.x, sp.y));
                float pick = Mathf.Max(18f, ScreenRadius(v, sp.z));
                if (d < pick && d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        /// <summary>The visible structure whose footprint is under the cursor, or null.</summary>
        public BuildingView PickBuilding(Vector2 screen, bool ownOnly)
        {
            if (!TryGroundPoint(screen, out Vector3 p)) return null;
            var flat = new Vector2(p.x, p.z);
            bool strategic = _session.Bootstrap.StrategicView != null && _session.Bootstrap.StrategicView.ShowingStrategic;
            float margin = strategic ? 60f : 4f;
            foreach (var b in _session.BuildingViews)
            {
                if (b.Hidden || (ownOnly && b.State.Faction != ControlledFaction)) continue;
                if (b.State.Area.Contains(flat, margin)) return b;
            }
            return null;
        }

        /// <summary>Selects one own structure (tests and HUD).</summary>
        public void SelectBuilding(UnitId id)
        {
            _selected.Clear();
            var b = _session.Sim.GetBuilding(id);
            SelectedBuilding = b != null && b.Faction == ControlledFaction ? id : UnitId.None;
        }

        float ScreenRadius(UnitView v, float depth)
        {
            float worldR = v.State.Def.radius * (v.State.Def.movementKind == Data.MovementKind.FixedWing ? 2f : 1.5f);
            if (_session.Bootstrap.StrategicView != null && _session.Bootstrap.StrategicView.ShowingStrategic) worldR = 70f;
            float pxPerMetre = Screen.height / (2f * depth * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            return worldR * pxPerMetre;
        }

        /// <summary>Right-click command at a screen point: attack a visible enemy, otherwise move (tests call it too).</summary>
        public void CommandAt(Vector2 screen)
        {
            if (_selected.Count == 0) return;
            var enemy = PickView(screen, ownOnly: false);
            if (enemy != null && enemy.State.Faction != ControlledFaction)
            {
                Issue(GameCommand.Attack(ControlledFaction, _selected, enemy.State.Id));
                return;
            }
            var enemyBuilding = PickBuilding(screen, ownOnly: false);
            if (enemyBuilding != null && enemyBuilding.State.Faction != ControlledFaction)
            {
                Issue(GameCommand.Attack(ControlledFaction, _selected, enemyBuilding.State.Id));
                return;
            }
            if (TryGroundPoint(screen, out Vector3 p)) Issue(GameCommand.Move(ControlledFaction, _selected, p));
        }

        /// <summary>Raised after every command issued through the controller (audio feedback).</summary>
        public event System.Action<CommandResult> CommandIssued;

        /// <summary>Sends a command and remembers its outcome for the HUD.</summary>
        public CommandResult Issue(GameCommand cmd)
        {
            bool unitOrder = cmd.Type == CommandType.Move || cmd.Type == CommandType.Stop || cmd.Type == CommandType.Attack;
            if (unitOrder && cmd.Units.Count == 0) return default;
            var r = _session.Sim.Execute(cmd);
            if (unitOrder) LastMessage = r.Rejected > 0 ? $"{r.Accepted} birim emri aldı, {r.Rejected} reddedildi: {Translate(r.Reason)}" : "";
            else LastMessage = r.Ok ? "" : "Olmadı: " + Translate(r.Reason);
            CommandIssued?.Invoke(r);
            return r;
        }

        UnitId _source;
        public bool ChoosingRoute { get; private set; }
        public IEnumerable<UnitId> Carriers()
        {
            foreach (var u in SelectedUnits) if (u.Def.cargoCapacity > 0) yield return u.Id;
        }

        public void AddSandboxMoney()
        {
            var result = _session.Sim.Execute(new GameCommand { Type = CommandType.SandboxMoney, IssuerFaction = ControlledFaction });
            LastMessage = result.Ok ? "+5000 para (test)" : Translate(result.Reason);
        }

        public void BeginRoute()
        {
            ChoosingRoute = true;
            _source = UnitId.None;
            LastMessage = "Rota: kaynak seç";
        }

        public static string Translate(string reason) => reason switch
        {
            "tech level too low" => "teknoloji seviyesi yetersiz",
            "slot locked" => "yuva kilitli",
            "invalid faction" => "geçersiz taraf",
            "hq not ready" => "merkez hazır değil",
            "hq busy" => "merkezde üretim sürüyor",
            "max tech" => "en yüksek teknoloji seviyesi",
            "upgrading" => "teknoloji yükseltiliyor",
            "missing prerequisites" => "gerekli yapılar tamamlanmadı",
            "no building" => "yapı seçilmedi",
            "builder required" => "inşaat aracı gerekli",
            "not aircraft" => "hava aracı seç",
            "not parked" => "parkta değil",
            "not airborne" => "havada değil",
            "airfield not ready" => "uygun pist hazır değil",
            "no parking" => "boş park yeri yok",
            "no economy" => "ekonomi hazır değil",
            "stock full" => "stok alanı yetersiz",
            "no stock here" => "bu yapıda depo yok",
            "invalid amount" => "geçersiz miktar",
            "same building" => "farklı bir hedef seç",
            "not a carrier" => "taşıyıcı seç",
            "no route" => "rota yok",
            "paused" => "duraklatıldı",
            "source empty" => "kaynak boş",
            "destination full" => "hedef dolu",
            "route lost" => "rota kaybedildi",
            "not your group" => "grup senin değil",
            "reinforcing" => "takviye hazırlanıyor",
            "nothing missing" => "grup tam",
            "not connected" => "üs bağlantısı yok",
            "too far" => "çok uzak",
            "forward base cannot reinforce" => "ileri üste takviye yapılamaz",
            "not enough money" => "para yetmiyor",
            "air capacity full" => "hava kapasitesi dolu",
            "ground capacity full" => "kara kapasitesi dolu",
            "queue full" => "kuyruk dolu",
            "under construction" => "inşaat sürüyor",
            "cannot produce that" => "bu yapı onu üretemez",
            "water" => "zemin su",
            "too steep" => "zemin çok eğimli",
            "blocked" => "yer dolu",
            "airfield space" => "havaalanına ayrılmış alan",
            "outside your build area" => "inşaat alanının dışında (üsse, kontrol noktasına veya inşaat aracına yaklaş)",
            "outside the map" => "harita dışı",
            "needs an airfield slot" => "havaalanında boş bir yuva gerekli",
            "not your airfield" => "havaalanı senin değil",
            "wrong airfield slot" => "yuva bu yapıya uygun değil",
            "slot taken" => "yuva dolu",
            "not your building" => "yapı senin değil",
            "building not found" => "yapı yok",
            "already complete" => "inşaat zaten bitti",
            "no such order" => "sipariş yok",
            "cannot be built" => "bu yapı inşa edilemez",
            "target not visible" => "hedef görünmüyor (radar işaretine ateş edilemez)",
            "target not found" => "hedef yok",
            "cannot attack own units" => "kendi birimine saldıramazsın",
            "unarmed" => "silahsız",
            "cannot target that" => "bu hedefe silahı yok",
            "no ground route" => "kara yolu yok",
            "not your unit" => "birim senin değil",
            "cannot move" => "hareket edemez",
            "order not available yet" => "bu emir henüz yok",
            "unit not found" => "birim yok",
            _ => reason,
        };

        /// <summary>Ctrl+n: the selection becomes group n.</summary>
        public void AssignGroup(int n)
        {
            if (_selected.Count == 0) return;
            var g = _session.Sim.CreateGroup(ControlledFaction, _selected);
            _groupKeys[ControlledFaction][n] = g.GroupId;
            LastMessage = $"Grup {n}: {g.Members.Count} birim";
        }

        /// <summary>n: selects the living members of group n.</summary>
        public void SelectGroup(int n)
        {
            _selected.Clear();
            SelectedBuilding = UnitId.None;
            if (!_groupKeys[ControlledFaction].TryGetValue(n, out int gid)) return;
            foreach (var g in _session.Sim.Groups)
                if (g.GroupId == gid) _selected.AddRange(g.Members);
        }

        /// <summary>Replaces the selection (tests and tools).</summary>
        public void SetSelection(IEnumerable<UnitId> ids)
        {
            _selected.Clear();
            SelectedBuilding = UnitId.None;
            foreach (var id in ids)
            {
                var u = _session.Sim.Get(id);
                if (u != null && u.Faction == ControlledFaction) _selected.Add(id);
            }
        }

        /// <summary>Where a screen ray meets the terrain (ray-marched on the shared height data).</summary>
        public bool TryGroundPoint(Vector2 screen, out Vector3 point)
        {
            Ray ray = _camera.ScreenPointToRay(screen);
            var terrain = _session.Sim.Terrain;
            float step = 10f;
            Vector3 p = ray.origin;
            for (int i = 0; i < 4000; i++)
            {
                Vector3 next = p + ray.direction * step;
                if (next.y <= terrain.GetHeight(next.x, next.z))
                {
                    // Refine between p and next.
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 mid = (p + next) * 0.5f;
                        if (mid.y <= terrain.GetHeight(mid.x, mid.z)) next = mid; else p = mid;
                    }
                    point = next;
                    return next.x >= 0f && next.z >= 0f && next.x <= terrain.MapSize && next.z <= terrain.MapSize;
                }
                p = next;
                step = Mathf.Min(step * 1.02f, 60f);
            }
            point = default;
            return false;
        }

        void RefreshRings()
        {
            foreach (var v in _session.Views) v.SetSelected(_selected.Contains(v.State.Id));
            foreach (var b in _session.BuildingViews) b.SetSelected(b.State.Id == SelectedBuilding);
        }
    }
}
