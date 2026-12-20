#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using AirRTS.Core;
using AirRTS.InputControl;
using AirRTS.Orders;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirRTS.Tests
{
    /// <summary>
    /// Evidence screenshots of the playable sandbox, written to production/qa/evidence/.
    /// Explicit: run by name (-testFilter AirRTS.Tests.GameEvidenceCapture).
    /// The uGUI HUD is a screen-space overlay and does not appear in camera renders.
    /// </summary>
    [Explicit, Category("Evidence")]
    public class GameEvidenceCapture
    {
        const int W = 1600, H = 900;
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../production/qa/evidence"));

        [UnityTest]
        public IEnumerator CaptureP02()
        {
            Directory.CreateDirectory(Dir);
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_AirRTS/Scenes/Sandbox_8km.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var rts = session.Bootstrap.CameraController;
            var cam = rts.GetComponent<Camera>();
            sel.ReadDeviceInput = false;
            rts.ReadDeviceInput = false;
            var map = session.Bootstrap.Map;

            // Base A with the starting forces, tanks selected.
            var tanks = session.Sim.UnitsOf(0).Where(u => u.Def.id == "ground_tank" || u.Def.id == "ground_apc").Select(u => u.Id).ToList();
            sel.SetSelection(tanks);
            rts.JumpTo(map.startAreaA + new Vector2(200, 150));
            rts.SetHeightImmediate(380f);
            for (int i = 0; i < 10; i++) yield return null;
            Shot(cam, "p02_base_selection.png");

            // Send the armour over the nearest ford and look at the crossing.
            sel.Issue(GameCommand.Move(0, tanks, new Vector3(map.StartAreaB.x - 900, 0, map.StartAreaB.y - 900)));
            var lead = session.Sim.Get(tanks[0]);
            Vector2 ford = new Vector2(lead.Path[1].x, lead.Path[1].z);
            session.TimeScale = 8f;
            float timeout = 120f;
            while (timeout > 0f && Vector2.Distance(lead.Flat, ford) > 60f) { timeout -= Time.deltaTime; yield return null; }
            session.TimeScale = 1f;
            rts.JumpTo(ford);
            rts.SetHeightImmediate(420f);
            for (int i = 0; i < 10; i++) yield return null;
            Shot(cam, "p02_ford_crossing.png");

            rts.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { rts.Step(default, 1f / 30f); yield return null; }
            Shot(cam, "p02_strategic.png");
        }

        internal static void Shot(Camera cam, string file)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = prevTarget;
            File.WriteAllBytes(Path.Combine(Dir, file), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
#endif
