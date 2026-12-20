using AirRTS.World;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class StrategicTopographyTests
    {
        [Test]
        public void GridPixel_MarksKilometreLines()
        {
            const float mpp = 8000f / 2048f;
            Assert.IsTrue(StrategicTopography.IsGridPixel(256, mpp, 1000f), "x = 1000 m");
            Assert.IsTrue(StrategicTopography.IsGridPixel(0, mpp, 1000f), "x = 0 m");
            Assert.IsFalse(StrategicTopography.IsGridPixel(128, mpp, 1000f), "x = 500 m");
        }

        [Test]
        public void BuildMesh_SpansMapWithMatchingHeights()
        {
            var map = TestFixtures.SmallMap();
            HeightField field = HeightmapGenerator.Generate(map);
            Mesh mesh = StrategicTopography.BuildMesh(field, 33);
            Assert.AreEqual(33 * 33, mesh.vertexCount);
            Assert.AreEqual(0f, mesh.bounds.min.x, 1e-3f);
            Assert.AreEqual(map.mapSizeMeters, mesh.bounds.max.x, 1e-3f);
            Vector3 v = mesh.vertices[16 * 33 + 16];
            Assert.AreEqual(field.SampleMeters(v.x, v.z), v.y, 1e-3f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void BakeTexture_HasRequestedSize()
        {
            var map = TestFixtures.SmallMap();
            var style = new TopographyStyle { textureSize = 64 };
            Texture2D tex = StrategicTopography.BakeTexture(HeightmapGenerator.Generate(map), map.waterLevel, style);
            Assert.AreEqual(64, tex.width);
            Assert.AreEqual(64, tex.height);
            Object.DestroyImmediate(tex);
        }
    }
}
