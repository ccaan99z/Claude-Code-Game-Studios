using System.Collections.Generic;
using System.Text;
using System.Linq;
using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.InputControl;
using AirRTS.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AirRTS.UI
{
    /// <summary>
    /// Sandbox HUD (GDD §10): top bar with the controlled
    /// faction, bottom panel with the selection, the drag box and a controls line.
    /// Read-only: it shows simulation state and never changes it.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] GameSession _session;
        [SerializeField] SelectionController _selection;

        BuildPlacementController _placement;
        [SerializeField] Sprite _panel, _frame;
        public void ConfigureTheme(Sprite panel, Sprite frame) { _panel = panel; _frame = frame; }
        readonly Dictionary<string, int> _counts = new();
        string _guide;
        const string Hint = "Sol tık seç   •   Sağ tık emir   •   F11 yardım\nP duraklat   •   Esc menü   •   Tab harita";
        Text _top, _bottom, _help, _message, _commandText;
        public event System.Action ButtonPressed;
        [SerializeField] List<Sprite> _cards = new();
        public void ConfigureCards(IEnumerable<Sprite> cards) => _cards = new List<Sprite>(cards);

        public Sprite ButtonIcon(string prefix)
        {
            foreach (var button in _buttons)
                if (button && button.GetComponentInChildren<Text>().text.StartsWith(prefix))
                    return button.transform.Find("Card")?.GetComponent<Image>().sprite;
            return null;
        }

        RectTransform _commandButtons;
        Font _font;
        string _commandKey = "";
        readonly List<(Text label, int index)> _queueLabels = new List<(Text, int)>();
        readonly List<Button> _buttons = new List<Button>();
        RectTransform _dragBox;
        readonly StringBuilder _sb = new StringBuilder();

        public void Configure(GameSession session, SelectionController selection)
        {
            _session = session;
            _selection = selection;
        }

        /// <summary>The top bar text (tests).</summary>
        public string TopText => _top != null ? _top.text : "";
        /// <summary>The command panel text (tests).</summary>
        public string CommandText => _commandText != null ? _commandText.text : "";
        /// <summary>Labels of the command panel's buttons (tests).</summary>
        public IEnumerable<string> ButtonLabels { get { foreach (var b in _buttons) if (b != null) yield return b.GetComponentInChildren<Text>().text; } }
        /// <summary>Presses the command button whose label starts with <paramref name="prefix"/> (tests).</summary>
        public bool Press(string prefix)
        {
            foreach (var b in _buttons)
                if (b != null && b.GetComponentInChildren<Text>().text.StartsWith(prefix)) { b.onClick.Invoke(); return true; }
            return false;
        }
        /// <summary>The selection panel text (tests).</summary>
        public string SelectionText => _bottom != null ? _bottom.text : "";

        void Awake()
        {
            var canvasGo = new GameObject("HUD Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = Screen.width < Screen.height * (16f / 9f) ? 0f : 1f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _font = font;
            _placement = GetComponent<BuildPlacementController>();
            canvasGo.AddComponent<GraphicRaycaster>();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>();
            }

            var command = Panel(canvasGo.transform, "Commands", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 220), new Vector2(330, 760));
            command.GetComponent<Image>().raycastTarget = true;
            _commandText = Label(command, font, 17, TextAnchor.UpperLeft, new Vector2(12, -8));
            ((RectTransform)_commandText.transform).offsetMin = new Vector2(12, 360);
            var viewport = Panel(command, "Orders", Vector2.zero, Vector2.right, new Vector2(10, 8), new Vector2(-10, 360));
            viewport.GetComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.viewport = viewport;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var buttonsGo = new GameObject("Buttons", typeof(RectTransform));
            buttonsGo.transform.SetParent(viewport, false);
            _commandButtons = (RectTransform)buttonsGo.transform;
            _commandButtons.anchorMin = Vector2.up;
            _commandButtons.anchorMax = Vector2.one;
            _commandButtons.pivot = new Vector2(0.5f, 1);
            _commandButtons.sizeDelta = Vector2.zero;
            scroll.content = _commandButtons;
            buttonsGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = buttonsGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 3; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childAlignment = TextAnchor.LowerCenter;

            var topBar = Panel(canvasGo.transform, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -54), Vector2.zero);
            _top = Label(topBar, font, 16, TextAnchor.MiddleLeft, new Vector2(16, 0));

            var bottom = Panel(canvasGo.transform, "Selection", new Vector2(0, 0), new Vector2(0.55f, 0), Vector2.zero, new Vector2(0, 210));
            _bottom = Label(bottom, font, 18, TextAnchor.UpperLeft, new Vector2(14, -8));

            var help = Panel(canvasGo.transform, "Help", new Vector2(0.55f, 0), new Vector2(1, 0), Vector2.zero, new Vector2(-220, 210));
            _help = Label(help, font, 16, TextAnchor.UpperLeft, new Vector2(14, -8));
            _help.resizeTextForBestFit = true;
            _help.resizeTextMinSize = 12;
            _help.resizeTextMaxSize = 16;
            _help.color = new Color(0.75f, 0.8f, 0.78f);
            _help.text = Hint;
            _guide = "F11: kapat   P: duraklat   Ctrl+M: +5000 para (test)   Esc: menü\n" +
                "Sol tık / sürükle: seç (Shift ekler)   Sağ tık: hareket\n" +
                "H: dur   Ctrl+1..9: grup kur   1..9: grubu seç\n" +
                "F9: tarafı değiştir (A/B)   F10: savaş sisi aç/kapa   +/-: oyun hızı\n" +
                "Sağ tık düşmana: saldır (yalnız görünen hedef; turuncu halka = radar işareti)\n" +
                "WASD/oklar: kaydır   Q/E, orta tuş: döndür   Tekerlek, R/F: yakınlaş\n" +
                "Tab/M: stratejik harita   F1–F6: Astra efektleri\n" +
                "Yapı/inşaat aracı seç: soldaki düğmelerle üret / inşa et. Yerleştirme: sol tık, Shift tekrar, X döndür, sağ tık/Esc iptal";

            var msgGo = new GameObject("Message", typeof(RectTransform));
            msgGo.transform.SetParent(canvasGo.transform, false);
            var mrt = (RectTransform)msgGo.transform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 1f);
            mrt.pivot = new Vector2(0.5f, 1f);
            mrt.anchoredPosition = new Vector2(0, -56);
            mrt.sizeDelta = new Vector2(1200, 40);
            _message = msgGo.AddComponent<Text>();
            _message.font = font;
            _message.fontSize = 22;
            _message.alignment = TextAnchor.MiddleCenter;
            _message.color = new Color(1f, 0.85f, 0.4f);

            var box = new GameObject("DragBox", typeof(RectTransform));
            box.transform.SetParent(canvasGo.transform, false);
            _dragBox = (RectTransform)box.transform;
            _dragBox.anchorMin = _dragBox.anchorMax = Vector2.zero;
            _dragBox.pivot = Vector2.zero;
            var img = box.AddComponent<Image>();
            img.color = new Color(0.4f, 1f, 0.5f, 0.18f);
            img.raycastTarget = false;
            box.SetActive(false);
            var frame = Panel(canvasGo.transform, "Map frame", Vector2.right, Vector2.right, new Vector2(-220, 0), new Vector2(0, 220));
            HudMinimap.Create(frame, _session);
            canvasGo.AddComponent<HudMenu>().Initialize(_session, _selection, _placement, _font, _panel);
        }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (_selection.ReadDeviceInput && kb != null && kb.f11Key.wasPressedThisFrame)
                _help.text = _help.text == Hint ? _guide : Hint;
        }

        RectTransform Panel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.08f, 0.82f);
            var sprite = name == "Map frame" ? _frame : _panel;
            if (sprite && name != "Orders")
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            img.raycastTarget = true;
            return rt;
        }

        internal static Text Label(RectTransform parent, Font font, int size, TextAnchor anchor, Vector2 pad)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad.x, 4); rt.offsetMax = new Vector2(-pad.x, pad.y);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = new Color(0.9f, 0.95f, 0.92f);
            t.raycastTarget = false;
            return t;
        }

        readonly List<UnitState> _live = new();
        (int, int, int, int, bool, int, float, int, int, float,
            int, int, int, int, int, int, int, int, int) _topState;
        int? _detailState;
        float _nextDetail;
        GameRules.Upgrade _requirements;
        string _requirementText;

        void LateUpdate()
        {
            if (_session == null || _session.Sim == null || _selection == null) return;
            var sim = _session.Sim;
            int f = _selection.ControlledFaction;
            int own = 0, enemy = 0;
            // Only enemies in sight count (fog of war); radar pings are counted separately.
            for (int i = 0; i < sim.Units.Count; i++)
            {
                var unit = sim.Units[i];
                if (unit.Faction == f) own++;
                else if (sim.IsVisible(f, unit.Id)) enemy++;
            }
            int pings = 0;
            for (int i = 0; i < sim.RadarContacts.Count; i++)
                if (sim.RadarContacts[i].Viewer == f) pings++;
            var economy = sim.Economy[f];
            var state = (f, own, enemy, pings, _session.RevealAll, (int)sim.Time, _session.TimeScale,
                economy.Money, economy.TechLevel, sim.IncomePerMinute(f), sim.VictoryPoints[0], sim.VictoryPoints[1],
                sim.VictoryTarget, economy.Used[0], economy.Used[1], economy.Limit[0], economy.Limit[1],
                economy.Reserved[0], economy.Reserved[1]);
            if (!_topState.Equals(state))
            {
                _topState = state;
                RefreshTop(sim, f, own, enemy, pings);
            }
            _message.text = _selection.LastMessage;
            UpdateDrag();
            _live.Clear();
            for (int i = 0; i < _selection.Selected.Count; i++)
            {
                var unit = sim.Get(_selection.Selected[i]);
                if (unit != null) _live.Add(unit);
            }
            var building = _selection.SelectedBuildingState;
            int detail = (f, building, building?.Queue.Count, _placement?.Active, _placement?.Reason,
                economy.Money, economy.TechLevel, _selection.LastMessage).GetHashCode();
            foreach (var unit in _live) detail = unchecked(detail * 31 + (unit.Id.Value, (int)unit.Flight).GetHashCode());
            if (detail == _detailState && (_live.Count == 0 && building == null && (!_placement || !_placement.Active)
                || Time.unscaledTime < _nextDetail)) return;
            _detailState = detail;
            _nextDetail = Time.unscaledTime + .1f;
            UpdateCommands(sim, f);
            RefreshSelection();
        }

        void RefreshTop(Simulation sim, int f, int own, int enemy, int pings)
        {
            string side = f == 0 ? "<color=#5b8cff>A (mavi)</color>" : "<color=#ff5b4d>B (kırmızı)</color>";
            float speed = _session.TimeScale;
            _top.supportRichText = true;
            var e = sim.Economy[f];
            _top.text = $"Kontrol: {side}    Para: {e.Money}    Teknoloji: {e.TechLevel}    Gelir: {sim.IncomePerMinute(f):0.##}/dk    ZP: A {sim.VictoryPoints[0]} / B {sim.VictoryPoints[1]} (hedef {sim.VictoryTarget})    Hava: {Cap(e, CapacityKind.Air)}    Kara: {Cap(e, CapacityKind.Ground)}\nBirlik: {own}    Görülen düşman: {enemy}    Radar: {pings}{(_session.RevealAll ? "    <color=#ffcc44>SİS KAPALI</color>" : "")}    Süre: {FormatTime(sim.Time)}    Hız: x{speed:0.#}";
        }

        void RefreshSelection()
        {
            _sb.Clear();
            var counts = _counts;
            counts.Clear();
            int n = 0;
            foreach (var u in _live)
            {
                n++;
                counts.TryGetValue(u.Def.displayName, out int c);
                counts[u.Def.displayName] = c + 1;
            }
            if (n == 0) _sb.Append("Seçili birim yok.");
            else
            {
                _sb.Append($"Seçili: {n} birim\n");
                foreach (var kv in counts) _sb.Append($"  {kv.Value} × {kv.Key}\n");
                int shown = 0;
                foreach (var u in _live)
                {
                    if (shown++ >= 4) break;
                    _sb.Append($"{u.Def.displayName}: HP {u.Hp:0}/{u.Def.maxHp:0}  Mühimmat {u.Ammo}/{u.Def.ammoCapacity}  {Status(u)}\n");
                }
            }
            _bottom.text = _sb.ToString();
        }

        void UpdateDrag()
        {
            var drag = _selection.DragRect;
            _dragBox.gameObject.SetActive(drag.HasValue);
            if (drag.HasValue)
            {
                var canvasRt = (RectTransform)_dragBox.parent;
                float sx = canvasRt.rect.width / Screen.width, sy = canvasRt.rect.height / Screen.height;
                _dragBox.anchoredPosition = new Vector2(drag.Value.xMin * sx, drag.Value.yMin * sy);
                _dragBox.sizeDelta = new Vector2(drag.Value.width * sx, drag.Value.height * sy);
            }
        }

        static string Cap(FactionEconomy e, CapacityKind k)
        {
            int i = (int)k;
            string res = e.Reserved[i] > 0 ? $" (+{e.Reserved[i]})" : "";
            string col = e.Free(k) <= 0 ? "#ff8a70" : "#d8f0e0";
            return $"<color={col}>{e.Used[i]}{res}/{e.Limit[i]}</color>";
        }

        // ------------------------------------------------------------ command panel

        UnitGroup _group;
        BuildingState _reinforcementSite;
        int _cost;
        bool _carriers;

        bool Matches(UnitGroup group)
        {
            foreach (var unit in _live) if (!group.Members.Contains(unit.Id)) return false;
            return true;
        }

        void UpdateCommands(Simulation sim, int faction)
        {
            var b = _selection.SelectedBuildingState;
            bool builder = false;
            foreach (var u in _live) if (u.Def.canBuild) { builder = true; break; }
            _carriers = false;
            foreach (var u in _live) if (u.Def.cargoCapacity > 0) { _carriers = true; break; }
            _group = null;
            _reinforcementSite = null;
            _cost = 0;
            if (b == null && _selection.Selected.Count > 0)
            {
                int alive = _live.Count;
                foreach (var g in sim.Groups)
                {
                    if (g.Faction != faction || g.IsEmpty || g.Members.Count != alive ||
                        !Matches(g)) continue;
                    _group = g;
                    foreach (var site in sim.BuildingsOf(faction))
                        if (sim.CheckReinforcement(faction, g, site, out int price) == "")
                        {
                            _reinforcementSite = site;
                            _cost = price;
                            break;
                        }
                    break;
                }
            }
            string key = _placement != null && _placement.Active != null ? "place" :
                         b != null ? $"b{b.Id.Value}:{b.Complete}:{b.Queue.Count}" :
                         builder ? "builder" : "none";
            key += $":{faction}:{_carriers}:{_group?.GroupId}:{_reinforcementSite?.Id.Value}:{_cost}";
            key += $":{sim.Economy[faction].TechLevel}:{b?.UpgradeRemaining > 0}";
            bool hasAir = false;
            foreach (var aircraft in _live)
            {
                if (!aircraft.Def.IsAir) continue;
                hasAir = true;
                key += $":{aircraft.Id}/{aircraft.Flight}";
            }
            if (hasAir)
                foreach (var field in sim.BuildingsOf(faction)) if (field.Complete) key += $":{field.Id}";
            if (key != _commandKey) { _commandKey = key; RebuildButtons(sim, faction, b, builder); }

            _sb.Clear();
            if (_placement != null && _placement.Active != null)
            {
                var a = _placement.Active;
                _sb.Append($"<b>Yerleştiriliyor: {a.displayName}</b>\nBedel: {a.cost}   Süre: {a.buildTime:0} sn\n");
                _sb.Append(_placement.Reason == "" ? "<color=#7dff8a>Buraya kurulabilir.</color>" : $"<color=#ff8a70>{SelectionController.Translate(_placement.Reason)}</color>");
                foreach (var socket in sim.Sockets)
                    if (socket.Faction == faction && socket.Kind == a.socketKind && socket.IsFree &&
                        socket.TechLevel > sim.Economy[faction].TechLevel)
                        _sb.Append($"\n<color=#999999>Yuva {socket.Index} • Teknoloji {socket.TechLevel}</color>");
                _sb.Append("\n\nSol tık: yerleştir   Shift: devam\nX: döndür   Sağ tık / Esc: iptal");
            }
            else if (b != null)
            {
                _sb.Append($"<b>{b.Def.displayName}</b>\nHP {b.Hp:0}/{b.Def.maxHp:0}\n");
                if (!b.Complete)
                {
                    _sb.Append($"İnşaat: %{b.Progress * 100f:0}  ");
                    _sb.Append(b.Working ? "(çalışılıyor)" : "<color=#ffcf60>(inşaat aracı bekleniyor)</color>");
                }
                else
                {
                    if (b == sim.Headquarters(faction) && sim.NextUpgrade(faction) is GameRules.Upgrade row)
                    {
                        if (b.UpgradeRemaining > 0)
                            _sb.Append($"Teknoloji: %{100 * (1 - b.UpgradeRemaining / row.seconds):0} • {b.UpgradeRemaining:0} sn\n");
                        else
                        {
                            if (_requirements != row)
                            {
                                _requirements = row;
                                _requirementText = string.Join(", ", row.requires.GroupBy(id => id).Select(g =>
                                    (g.Count() > 1 ? g.Count() + " × " : "") + (sim.BuildingCatalog.Get(g.Key)?.displayName ?? g.Key)));
                            }
                            _sb.Append("Gerekli: ").AppendLine(_requirementText);
                        }
                    }
                    if (b.Queue.Count > 0 && b.Queue[0].Reason != "") _sb.Append(SelectionController.Translate(b.Queue[0].Reason) + "\n");
                    if (b.StockCapacity > 0) _sb.Append($"Stok: {b.Stock}/{b.StockCapacity}\n");
                    if (b.Def.airCapacity > 0) _sb.Append($"Hava kapasitesi +{b.Def.airCapacity + (b.Def.socketKind == "hq" ? (sim.Economy[faction].TechLevel - 1) * sim.Rules.airBonus : 0)}\n");
                    if (b.Def.groundCapacity > 0) _sb.Append($"Kara kapasitesi +{b.Def.groundCapacity + (b.Def.socketKind == "hq" ? (sim.Economy[faction].TechLevel - 1) * sim.Rules.groundBonus : 0)}\n");
                    if (b.Def.produces.Count > 0) _sb.Append(b.Queue.Count == 0 ? "Üretim kuyruğu boş." : $"Kuyruk: {b.Queue.Count}/{sim.Rules?.maxQueue ?? 5}");
                }
                foreach (var (label, index) in _queueLabels)
                    if (label != null && index < b.Queue.Count)
                        label.text = $"İptal: {b.Queue[index].Unit.displayName}" + (index == 0 ? $"  %{b.Queue[0].Progress * 100f:0}" : "");
            }
            else if (_carriers)
            {
                foreach (var u in _live)
                {
                    if (u.Def.cargoCapacity <= 0) continue;
                    string status = u.Route == null ? "yok" : u.Route.Paused ? SelectionController.Translate(u.Route.Reason) : "etkin";
                    _sb.Append($"Yük: {u.Cargo}/{u.Def.cargoCapacity}  Rota: {status}\n");
                }
            }
            else if (_group != null && sim.ReinforcementStatus(_group) != "")
                _sb.Append("Takviye: " + SelectionController.Translate(sim.ReinforcementStatus(_group)));
            else if (_reinforcementSite != null) _sb.Append("Takviye: " + _reinforcementSite.Def.displayName);
            else if (hasAir)
                _sb.Append("İniş emri park yeri ayırır.\nParktaki uçak hareket emriyle kalkar.");
            else if (builder) _sb.Append("<b>İnşaat</b>\nÜs içinde ana binanın ekipleri inşa eder.\nÜs dışında seçili inşaat aracı sahaya gider.");
            else _sb.Append("Bir yapı ya da inşaat aracı seç.\n\nYapıya tıklayınca üretim, inşaat aracını seçince inşaat düğmeleri çıkar.");
            _commandText.supportRichText = true;
            _commandText.text = _sb.ToString();
        }

        void RebuildButtons(Simulation sim, int faction, BuildingState b, bool builder)
        {
            foreach (Transform c in _commandButtons) Destroy(c.gameObject);
            _commandButtons.anchoredPosition = Vector2.zero;
            _buttons.Clear();
            _queueLabels.Clear();
            if (_placement != null && _placement.Active != null)
            {
                AddButton("İptal", () => _placement.End());
                return;
            }
            if (b != null)
            {
                if (!b.Complete)
                {
                    AddButton("İnşaatı iptal et (para iade)", () => _selection.Issue(GameCommand.Cancel(faction, b.Id, -1)));
                    return;
                }
                if (b == sim.Headquarters(faction) && b.UpgradeRemaining <= 0 && sim.NextUpgrade(faction) is GameRules.Upgrade row)
                    AddButton($"Teknolojiyi yükselt ({sim.Economy[faction].TechLevel + 1}): {row.cost}", () => _selection.Issue(GameCommand.UpgradeTech(faction)));
                if (b.StockCapacity > 0)
                    AddButton("Mühimmat al (+100)", () => _selection.Issue(GameCommand.BuyAmmo(faction, b.Id, 100)));
                foreach (var u in b.Def.produces)
                {
                    var unit = u;
                    AddButton($"{unit.displayName}  {unit.price}₺  kap {unit.capacityCost}  {unit.buildTime:0}sn",
                        () => _selection.Issue(GameCommand.Produce(faction, b.Id, unit)), unit.id);
                }
                for (int i = 0; i < b.Queue.Count; i++)
                {
                    int index = i;
                    var btn = AddButton($"İptal: {b.Queue[i].Unit.displayName}", () => _selection.Issue(GameCommand.Cancel(faction, b.Id, index)));
                    _queueLabels.Add((btn.GetComponentInChildren<Text>(), index));
                }
                if (b.Def.socketKind == "hq") AddBuildButtons(sim);
                return;
            }
            var air = _selection.SelectedUnits.Where(x => x.Def.IsAir).ToArray();
            var parked = air.Where(x => x.Flight == FlightState.Parked).Select(x => x.Id).ToArray();
            if (parked.Length > 0) AddButton("Kalkış", () => _selection.Issue(GameCommand.TakeOff(faction, parked)));
            if (air.Length > 0)
                foreach (var field in sim.BuildingsOf(faction))
                {
                    bool pad = field.Def.id == "helipad";
                    if (!field.Complete || (!pad && field.Def.id != "runway" && field.Def.id != "forward_airfield")) continue;
                    var ids = air.Where(x => x.Flight == FlightState.Airborne &&
                        (x.Def.movementKind == MovementKind.Helicopter) == pad).Select(x => x.Id).ToArray();
                    if (ids.Length > 0) AddButton($"İniş: {field.Def.displayName} {field.Id}",
                        () => _selection.Issue(GameCommand.Land(faction, ids, field.Id)));
                }
            if (_carriers)
            {
                AddButton("Rota kur", _selection.BeginRoute);
                AddButton("Rotayı durdur/sürdür", () => _selection.Issue(GameCommand.PauseRoute(faction, _selection.Carriers())));
                AddButton("Rotayı sil", () => _selection.Issue(GameCommand.ClearRoute(faction, _selection.Carriers())));
            }
            if (_reinforcementSite != null)
            {
                var command = GameCommand.Reinforce(faction, _group, _reinforcementSite.Id);
                AddButton($"Takviye: {_cost}₺", () => _selection.Issue(command));
            }
            if (builder) AddBuildButtons(sim);
        }

        void AddBuildButtons(Simulation sim)
        {
            if (sim.BuildingCatalog == null || _placement == null) return;
            foreach (var d in sim.BuildingCatalog.buildings)
            {
                if (d == null || !d.Buildable) continue;
                var def = d;
                AddButton($"İnşa: {def.displayName}  {def.cost}₺", () => _placement.Begin(def), def.id);
            }
        }

        Button AddButton(string label, UnityEngine.Events.UnityAction onClick, string cardId = null)
        {
            var go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(_commandButtons, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.16f, 0.22f, 0.24f, 0.95f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => ButtonPressed?.Invoke());
            btn.onClick.AddListener(onClick);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 22;
            var t = Label((RectTransform)go.transform, _font, 14, TextAnchor.MiddleLeft, new Vector2(8, 0));
            var card = cardId == null ? null : _cards.Find(sprite => sprite && sprite.name == cardId);
            if (card)
            {
                var icon = new GameObject("Card", typeof(RectTransform)).AddComponent<Image>();
                var rect = icon.rectTransform;
                rect.SetParent(go.transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
                rect.anchoredPosition = new Vector2(14, 0);
                rect.sizeDelta = new Vector2(20, 20);
                icon.sprite = card;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
            t.rectTransform.offsetMin = new Vector2(card ? 28 : 8, 0);
            t.text = label;
            _buttons.Add(btn);
            return btn;
        }

        static string Status(UnitState u)
        {
            if (u.Def.IsAir) return u.Flight switch
            {
                FlightState.Parked => "Parkta",
                FlightState.TaxiIn or FlightState.TaxiOut => "Taksi",
                FlightState.Holding => "Sırada",
                FlightState.Takeoff => "Kalkışta",
                FlightState.Approach => "Yaklaşmada",
                FlightState.Landing => "İnişte",
                _ => "Havada"
            };
            if (!string.IsNullOrEmpty(u.Blocked)) return "(engel: " + (u.Blocked == "water" ? "su" : "yol yok") + ")";
            switch (u.Order)
            {
                case UnitOrder.Move: return "(hareket)";
                case UnitOrder.Attack: return "(saldırı)";
                default: return u.Def.movementKind == Data.MovementKind.FixedWing ? "(tur atıyor)" : "(bekliyor)";
            }
        }

        static string FormatTime(float s) => $"{(int)(s / 60f):00}:{(int)(s % 60f):00}";
    }
}
