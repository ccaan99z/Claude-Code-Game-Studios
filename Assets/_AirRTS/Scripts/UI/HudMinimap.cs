using AirRTS.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AirRTS.UI
{
    public sealed class HudMinimap : MonoBehaviour, IPointerClickHandler
    {
        const int N = 192;
        GameSession _session;
        RectTransform _rect;
        Camera _camera;
        Texture2D _texture;
        readonly Color32[] _land = new Color32[N * N], _pixels = new Color32[N * N];
        float _size, _next;
        int _viewer = -1;
        bool _reveal;

        internal static void Create(RectTransform parent, GameSession session)
        {
            var go = new GameObject("Minimap", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(192, 192);
            var map = go.AddComponent<HudMinimap>();
            map._rect = rect;
            map._session = session;
            map._camera = session.Bootstrap.CameraController.GetComponent<Camera>();
            map._size = session.Bootstrap.Map.mapSizeMeters;
            map._texture = new Texture2D(N, N, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            go.AddComponent<RawImage>().texture = map._texture;
            for (int i = 0; i < map._land.Length; i++)
            {
                float h = session.Sim.Terrain.GetHeight((i % N + .5f) * map._size / N, (i / N + .5f) * map._size / N);
                map._land[i] = Color.Lerp(new Color(.06f,.16f,.18f), new Color(.55f,.54f,.39f), h / 400f);
            }
        }

        void OnDestroy() => Destroy(_texture);

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) Click(data.position);
        }

        public void Click(Vector2 screen)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, null, out var local)
                && _rect.rect.Contains(local))
                _session.Bootstrap.CameraController.JumpTo(Rect.PointToNormalized(_rect.rect, local) * _size);
        }

        static Color Team(int f) => f == 0 ? new Color(.2f,.7f,1) : f == 1 ? new Color(1,.28f,.2f) : Color.gray;
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        void Pixel(int x, int y, Color32 color)
        {
            if ((uint)x < N && (uint)y < N) _pixels[y * N + x] = color;
        }

        void Mark(Vector2 p, Color32 color, int radius, bool hollow = false)
        {
            var c = Vector2Int.RoundToInt(p * ((N - 1) / _size));
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                    if (!hollow || Mathf.Abs(x) == radius || Mathf.Abs(y) == radius)
                        Pixel(c.x + x, c.y + y, color);
        }

        Vector2 Corner(float x, float y, Plane ground)
        {
            var ray = _camera.ViewportPointToRay(new Vector3(x, y, 0));
            float distance = ground.Raycast(ray, out float t) ? Mathf.Min(t, 5 * _size) : 5 * _size;
            return Flat(ray.GetPoint(distance)) * ((N - 1) / _size);
        }

        void Line(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b)));
            for (int i = 0; i <= steps; i++)
            {
                var point = Vector2Int.RoundToInt(Vector2.Lerp(a, b, (float)i / steps));
                Pixel(point.x, point.y, Color.white);
            }
        }

        void LateUpdate()
        {
            int f = _session.ViewerFaction;
            if (Time.unscaledTime < _next && f == _viewer && _reveal == _session.RevealAll) return;
            _viewer = f;
            _reveal = _session.RevealAll;
            _next = Time.unscaledTime + .25f;
            System.Array.Copy(_land, _pixels, _land.Length);
            var sim = _session.Sim;
            for (int i = 0; i < sim.Sectors.Count; i++)
            {
                var s = sim.Sectors[i];
                Mark(s.Def.point, Team(_reveal || s.Owner == f ? s.Owner : s.KnownOwner[f]), 5, true);
            }
            for (int i = 0; i < sim.Buildings.Count; i++)
            {
                var b = sim.Buildings[i];
                if (_reveal || b.Faction == f || b.SeenBy[f]) Mark(Flat(b.Position), Team(b.Faction), 2);
            }
            for (int i = 0; i < sim.Units.Count; i++)
            {
                var u = sim.Units[i];
                if (_reveal || u.Faction == f || sim.IsVisible(f, u.Id)) Mark(Flat(u.Position), Team(u.Faction), 1);
            }
            for (int i = 0; i < sim.RadarContacts.Count; i++)
            {
                var ping = sim.RadarContacts[i];
                if (ping.Viewer == f) Mark(Flat(ping.Position), new Color(1,.68f,.08f), 3, true);
            }
            var focus = _session.Bootstrap.CameraController.Focus;
            var plane = new Plane(Vector3.up, -sim.Terrain.GetHeight(focus.x, focus.y));
            var a = Corner(0,0,plane);
            var b1 = Corner(1,0,plane);
            var c = Corner(1,1,plane);
            var d = Corner(0,1,plane);
            Line(a,b1); Line(b1,c); Line(c,d); Line(d,a);
            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }
    }
}
