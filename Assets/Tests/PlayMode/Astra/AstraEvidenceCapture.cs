#if UNITY_EDITOR
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using AirRTS.Core;
using NUnit.Framework;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Astra.Tests
{
    /// <summary>
    /// Writes Astra evidence screenshots and indicative timings to production/qa/evidence/.
    /// Explicit: run it by name, it is not part of the normal suite.
    /// Timings come from an editor in batch mode, so they are indicative only, not a
    /// player benchmark. The IMGUI overlay never appears in render-texture captures.
    /// </summary>
    [Explicit, Category("Evidence")]
    public class AstraEvidenceCapture
    {
        const int W = 1600, H = 900;
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "../production/qa/evidence"));
        readonly StringBuilder _report = new StringBuilder();

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator CaptureAstraEvidence()
        {
            Directory.CreateDirectory(Dir);
            _report.AppendLine("Astra evidence, batch-mode editor, indicative only");
            _report.AppendLine($"GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {W}x{H}");

            // Astra's own demo scene.
            yield return AstraPlayModeTests.Load(AstraPlayModeTests.DemoScene);
            var demo = Object.FindAnyObjectByType<AstraDemo>();
            var cam = Camera.main;
            yield return Settle();
            Shot(cam, "astra_demo_near.png");
            yield return Measure("AstraDemo near", cam);

            SetField(demo, "strategic", true);
            yield return Settle();
            Shot(cam, "astra_demo_strategic.png");
            SetField(demo, "strategic", false);

            typeof(AstraDemo).GetMethod("Lighting", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(demo, new object[] { true });
            yield return Settle();
            Shot(cam, "astra_demo_dusk.png");

            // Our sandbox with the Astra aircraft.
            yield return AstraPlayModeTests.Load(AstraPlayModeTests.SandboxScene);
            var bootstrap = Object.FindAnyObjectByType<SandboxBootstrap>();
            var bridge = Object.FindAnyObjectByType<AstraSandboxBridge>();
            var rts = bootstrap.CameraController;
            var sandboxCam = rts.GetComponent<Camera>();
            rts.ReadDeviceInput = false;
            yield return Settle();
            yield return Measure("Sandbox normal view (both starting forces)", sandboxCam);

            rts.enabled = false;
            var session = Object.FindAnyObjectByType<GameSession>();
            Transform lead = null;
            foreach (var v in session.Views) if (v.State.Def.id == "air_fighter" && v.State.Faction == 0) { lead = v.transform; break; }
            var q = Quaternion.Euler(18f, lead.eulerAngles.y + 35f, 0f);
            sandboxCam.transform.SetPositionAndRotation(lead.position - q * Vector3.forward * 110f, q);
            Shot(sandboxCam, "astra_sandbox_close.png");
            // Same frame without Astra's grade, to tell the grade apart from the P0.1 terrain look.
            var camData = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(sandboxCam);
            camData.renderPostProcessing = false;
            Shot(sandboxCam, "astra_sandbox_close_nograde.png");
            camData.renderPostProcessing = true;

            // Effects use the Puff shader: show that it renders, not only that it spawns.
            bridge.PlayEffect(AstraEffect.Explosion);
            bridge.PlayEffect(AstraEffect.Flares);
            yield return new WaitForSeconds(0.4f);
            q = Quaternion.Euler(18f, lead.eulerAngles.y + 35f, 0f);
            sandboxCam.transform.SetPositionAndRotation(lead.position - q * Vector3.forward * 140f, q);
            Shot(sandboxCam, "astra_sandbox_effects.png");

            rts.enabled = true;
            rts.SetHeightImmediate(1400f);
            yield return Settle();
            Shot(sandboxCam, "astra_sandbox_tactical.png");

            rts.Step(new AirRTS.CameraSystem.CameraInput { ToggleStrategic = true }, 1f / 30f);
            for (int i = 0; i < 90; i++) { rts.Step(default, 1f / 30f); yield return null; }
            Shot(sandboxCam, "astra_sandbox_strategic.png");
            yield return Measure("Sandbox strategic view", sandboxCam);

            File.WriteAllText(Path.Combine(Dir, "astra_perf.txt"), _report.ToString());
            Debug.Log("[Astra] Evidence:\n" + _report);
        }

        static IEnumerator Settle() { for (int i = 0; i < 10; i++) yield return null; }

        static void SetField(object o, string name, object value) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value);

        static void Shot(Camera cam, string file)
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

        IEnumerator Measure(string label, Camera cam)
        {
            // Frame time over 120 player-loop frames, then 30 forced renders with GPU readback.
            float sum = 0f, worst = 0f;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                sum += Time.unscaledDeltaTime;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
            var rt = new RenderTexture(W, H, 24);
            var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 30; i++)
            {
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = null;
            }
            sw.Stop();
            cam.targetTexture = prevTarget;
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(tex);
            _report.AppendLine($"{label}: avg frame {sum / 120f * 1000f:F2} ms (worst {worst * 1000f:F2} ms), " +
                               $"render+readback {sw.Elapsed.TotalMilliseconds / 30.0:F2} ms/frame");
        }
    }
}
#endif
