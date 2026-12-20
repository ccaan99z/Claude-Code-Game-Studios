using AirRTS.Core;
using AirRTS.InputControl;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AirRTS.UI
{
    // Inspect Escape before placement (-10) and route selection consume it.
    [DefaultExecutionOrder(-15)]
    public sealed class HudMenu : MonoBehaviour
    {
        GameSession _session;
        SelectionController _selection;
        BuildPlacementController _placement;
        GameObject _shade, _quit;
        Text _title, _resume;
        Button _continue;
        bool _pauseMenu, _input, _cameraInput;
        float _previous, _speed = 1;
        public string Title => _shade.activeSelf ? _title.text : "";
        public void PressContinue() => _continue.onClick.Invoke();

        public void Initialize(GameSession session, SelectionController selection,
            BuildPlacementController placement, Font font, Sprite sprite)
        {
            _session = session;
            _selection = selection;
            _placement = placement;
            var shade = Box(transform, "Modal", new Color(0, 0, 0, .55f));
            _shade = shade.gameObject;
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.sizeDelta = Vector2.zero;
            var panel = Box(shade, "Match", new Color(.045f, .09f, .12f));
            panel.sizeDelta = new Vector2(500, 370);
            if (sprite)
            {
                var image = panel.GetComponent<Image>();
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            _title = GameHud.Label(panel, font, 28, TextAnchor.MiddleCenter, Vector2.zero);
            _title.rectTransform.offsetMin = new Vector2(0, 235);

            Button Action(string label, int y, UnityEngine.Events.UnityAction click)
            {
                var box = Box(panel, label, new Color(.12f, .32f, .39f));
                box.sizeDelta = new Vector2(390, 54);
                box.anchoredPosition = new Vector2(0, y);
                GameHud.Label(box, font, 21, TextAnchor.MiddleCenter, Vector2.zero).text = label;
                var button = box.gameObject.AddComponent<Button>();
                button.targetGraphic = box.GetComponent<Image>();
                button.onClick.AddListener(click);
                return button;
            }
            _continue = Action("Devam", 15, Close);
            _resume = _continue.GetComponentInChildren<Text>();
            Action("Yeniden başlat", -55, () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
            _quit = Action("Çıkış", -125, () => Application.Quit()).gameObject;
            _shade.SetActive(false);
            session.Sim.MatchEnded += End;
        }

        static RectTransform Box(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        void OnDestroy()
        {
            if (_session && _session.Sim != null) _session.Sim.MatchEnded -= End;
        }

        void End(int winner, string reason)
        {
            if (_placement && _placement.Active) _placement.End();
            Open(false);
            _title.text = (winner == _selection.ControlledFaction ? "Zafer!" : "Yenilgi") +
                (reason == "hq destroyed" ? "\nAna komuta binası yıkıldı" : "\nZafer puanı hedefine ulaşıldı");
        }

        void Open(bool pause)
        {
            if (!_shade.activeSelf)
            {
                _input = _selection.ReadDeviceInput;
                _cameraInput = _session.Bootstrap.CameraController.ReadDeviceInput;
                _selection.ReadDeviceInput = _session.Bootstrap.CameraController.ReadDeviceInput = false;
            }
            _pauseMenu = pause;
            _shade.SetActive(true);
            _quit.SetActive(pause);
            _resume.text = pause ? "Devam" : "Devam et";
            if (!pause) return;
            _title.text = "Duraklatıldı";
            _previous = _session.TimeScale;
            _session.TimeScale = 0;
        }

        void Close()
        {
            if (_pauseMenu) _session.TimeScale = _previous;
            _selection.ReadDeviceInput = _input;
            _session.Bootstrap.CameraController.ReadDeviceInput = _cameraInput;
            _shade.SetActive(false);
        }

        public void TogglePause()
        {
            if (_session.TimeScale == 0) _session.TimeScale = _speed;
            else { _speed = _session.TimeScale; _session.TimeScale = 0; }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (_shade.activeSelf)
            {
                if (kb.escapeKey.wasPressedThisFrame) Close();
                return;
            }
            if (!_selection.ReadDeviceInput) return;
            if (kb.pKey.wasPressedThisFrame) TogglePause();
            if (kb.escapeKey.wasPressedThisFrame && (!_placement || !_placement.Active) && !_selection.ChoosingRoute)
                Open(true);
        }
    }
}
