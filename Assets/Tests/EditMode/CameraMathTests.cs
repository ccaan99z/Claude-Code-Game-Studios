using AirRTS.CameraSystem;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class CameraMathTests
    {
        [Test]
        public void Pitch_RisesWithHeight()
        {
            var s = TestFixtures.DefaultCamera();
            float prev = -1f;
            foreach (float h in new[] { 6f, 50f, 300f, 1200f, 2800f, 5000f, 10500f })
            {
                float p = CameraMath.PitchForHeight(s, h);
                Assert.GreaterOrEqual(p, prev, $"Pitch fell at height {h}");
                prev = p;
            }
            Assert.AreEqual(s.pitchAtMinHeight, CameraMath.PitchForHeight(s, s.minHeight), 1e-4f);
            Assert.AreEqual(s.pitchAtStrategicMax, CameraMath.PitchForHeight(s, s.strategicMaxHeight), 1e-4f);
        }

        [Test]
        public void PanSpeed_IncreasesWithHeight_AndHasFloor()
        {
            var s = TestFixtures.DefaultCamera();
            Assert.AreEqual(s.minPanSpeed, CameraMath.PanSpeedForHeight(s, s.minHeight));
            Assert.Greater(CameraMath.PanSpeedForHeight(s, 3000f), CameraMath.PanSpeedForHeight(s, 300f));
        }

        [Test]
        public void ZoomTarget_ClampsToModeLimits()
        {
            var s = TestFixtures.DefaultCamera();
            Assert.AreEqual(s.minHeight, CameraMath.ZoomTarget(s, 7f, 50f, false));
            Assert.AreEqual(s.maxNormalHeight, CameraMath.ZoomTarget(s, 2900f, -10f, false));
            Assert.AreEqual(s.strategicMaxHeight, CameraMath.ZoomTarget(s, 9000f, -10f, true));
        }

        [Test]
        public void ClampFocus_KeepsFocusInsideMap()
        {
            Assert.AreEqual(new Vector2(0f, 8000f), CameraMath.ClampFocus(new Vector2(-10f, 9000f), 8000f));
        }

        [Test]
        public void PanDirection_FollowsYaw()
        {
            Vector2 fwd0 = CameraMath.PanDirectionWorld(Vector2.up, 0f);
            Vector2 fwd90 = CameraMath.PanDirectionWorld(Vector2.up, 90f);
            Vector2 right0 = CameraMath.PanDirectionWorld(Vector2.right, 0f);
            Assert.That(Vector2.Distance(fwd0, Vector2.up), Is.LessThan(1e-5f));
            Assert.That(Vector2.Distance(fwd90, Vector2.right), Is.LessThan(1e-5f));
            Assert.That(Vector2.Distance(right0, Vector2.right), Is.LessThan(1e-5f));
        }

        [Test]
        public void ComputePose_LooksAtFocusFromRequestedHeight()
        {
            var s = TestFixtures.DefaultCamera();
            var ground = new TestFixtures.FlatTerrain(100f);
            Pose pose = CameraMath.ComputePose(ground, s, new Vector2(4000f, 4000f), 500f, 30f);
            Assert.AreEqual(600f, pose.position.y, 0.01f);
            Vector3 toFocus = (new Vector3(4000f, 100f, 4000f) - pose.position).normalized;
            Assert.Greater(Vector3.Dot(pose.rotation * Vector3.forward, toFocus), 0.9999f);
        }

        [Test]
        public void ComputePose_NeverGoesBelowGroundClearance()
        {
            var s = TestFixtures.DefaultCamera();
            // A 300 m block behind the focus, where a low camera would sit.
            var ground = new TestFixtures.BlockTerrain { Block = new Rect(3800f, 3000f, 400f, 990f), BlockHeight = 300f };
            Pose pose = CameraMath.ComputePose(ground, s, new Vector2(4000f, 4000f), 20f, 0f);
            float under = ground.GetHeight(pose.position.x, pose.position.z);
            Assert.GreaterOrEqual(pose.position.y, under + s.groundClearance - 1e-3f);
        }

        [Test]
        public void HeightToFitMap_ShowsWholeMapAtDefaultFov()
        {
            float h = CameraMath.HeightToFitMap(8000f, 45f, 16f / 9f);
            float halfV = h * Mathf.Tan(22.5f * Mathf.Deg2Rad);
            Assert.GreaterOrEqual(halfV, 4000f - 1e-2f);
            Assert.LessOrEqual(h, TestFixtures.DefaultCamera().strategicMaxHeight);
        }
    }
}
