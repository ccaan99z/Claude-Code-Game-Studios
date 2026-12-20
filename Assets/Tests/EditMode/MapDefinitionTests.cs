using AirRTS.World;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class MapDefinitionTests
    {
        [Test]
        public void Defaults_DescribeEightKilometreMapInFourTiles()
        {
            var map = ScriptableObject.CreateInstance<MapDefinition>();
            Assert.AreEqual(8000f, map.mapSizeMeters);
            Assert.AreEqual(2, map.tilesPerSide);
            Assert.AreEqual(4000f, map.TileSizeMeters);
            Assert.AreEqual(2049, map.GridResolution);
            Assert.AreEqual(3.90625f, map.SampleSpacing, 1e-5f);
            Assert.IsTrue(map.HasValidResolution());
        }

        [Test]
        public void StartAreaB_IsPointMirrorOfStartAreaA()
        {
            var map = ScriptableObject.CreateInstance<MapDefinition>();
            Vector2 a = map.startAreaA;
            Vector2 b = map.StartAreaB;
            Assert.AreEqual(map.Center, (a + b) * 0.5f);
            Assert.AreEqual(b, map.GetStartArea(1));
        }

        [TestCase(1000)]
        [TestCase(1024)]
        [TestCase(17)]
        public void InvalidResolution_IsRejected(int resolution)
        {
            var map = ScriptableObject.CreateInstance<MapDefinition>();
            map.heightmapResolutionPerTile = resolution;
            Assert.IsFalse(map.HasValidResolution());
        }
    }
}
