using System.Collections.Generic;
using System.Text;
using AirRTS.Core;
using AirRTS.InputControl;
using AirRTS.Units;
using UnityEngine;
using UnityEngine.UI;

namespace AirRTS.UI
{
    /// <summary>
    /// Minimal sandbox HUD (GDD §10, full HUD is P0.7): top bar with the controlled
    /// faction, bottom panel with the selection, the drag box and a controls line.
    /// Read-only: it shows simulation state and never changes it.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] GameSession _session;
        [SerializeField] SelectionController _selection;

        Text _top, _bottom, _help, _message;
        RectTransform _dragBox;
        readonly StringBuilder _sb = new StringBuilder();

        public void Configure(GameSession session, SelectionController selection)
        {
            _session = session;
            _selection = selection;
        }

        /// <summary>The top bar text (tests).</summary>
        public string TopText => _top != null ? _top.text : "";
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
            scaler.matchWidthOrHeight = 0.5f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var topBar = Panel(canvasGo.transform, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -44), Vector2.zero);
            _top = Label(topBar, font, 22, TextAnchor.MiddleLeft, new Vector2(16, 0));

            var bottom = Panel(canvasGo.transform, "Selection", new Vector2(0, 0), new Vector2(0.55f, 0), Vector2.zero, new Vector2(0, 210));
            _bottom = Label(bottom, font, 18, TextAnchor.UpperLeft, new Vector2(14, -8));

            var help = Panel(canvasGo.transform, "Help", new Vector2(0.55f, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 210));
            _help = Label(help, font, 16, TextAnchor.UpperLeft, new Vector2(14, -8));
            _help.color = new Color(0.75f, 0.8f, 0.78f);
            _help.text =
                "Sol tık / sürükle: seç (Shift ekler)   Sağ tık: hareket\n" +
                "H: dur   Ctrl+1..9: grup kur   1..9: grubu seç\n" +
                "F9: tarafı değiştir (A/B)   +/-: oyun hızı\n" +
                "WASD/oklar: kaydır   Q/E, orta tuş: döndür   Tekerlek, R/F: yakınlaş\n" +
                "Tab/M: stratejik harita   F1–F6: Astra efektleri";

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
        }

        static RectTransform Panel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.08f, 0.82f);
            img.raycastTarget = false;
            return rt;
        }

        static Text Label(RectTransform parent, Font font, int size, TextAnchor anchor, Vector2 pad)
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

        void LateUpdate()
        {
            if (_session == null || _session.Sim == null || _selection == null) return;
            var sim = _session.Sim;
            int f = _selection.ControlledFaction;
            int own = 0, enemy = 0;
            foreach (var u in sim.Units) if (u.Faction == f) own++; else enemy++;
            string side = f == 0 ? "<color=#5b8cff>A (mavi)</color>" : "<color=#ff5b4d>B (kırmızı)</color>";
            float speed = _session.TimeScale;
            _top.supportRichText = true;
            _top.text = $"Kontrol: {side}    Birlik: {own}    Rakip: {enemy}    Süre: {FormatTime(sim.Time)}    Hız: x{speed:0.#}";

            _sb.Clear();
            var counts = new SortedDictionary<string, int>();
            int n = 0;
            foreach (var u in _selection.SelectedUnits)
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
                foreach (var u in _selection.SelectedUnits)
                {
                    if (shown++ >= 4) break;
                    _sb.Append($"{u.Def.displayName}: HP {u.Hp:0}/{u.Def.maxHp:0}  Mühimmat {u.Ammo}/{u.Def.ammoCapacity}  {Status(u)}\n");
                }
            }
            _bottom.text = _sb.ToString();
            _message.text = _selection.LastMessage;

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

        static string Status(UnitState u)
        {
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
