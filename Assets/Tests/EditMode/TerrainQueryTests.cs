using AirRTS.World;
using NUnit.Framework;

namespace AirRTS.Tests
{
    public class TerrainQueryTests
    {
        private static HeightField Ramp()
        {
            // 3x3 grid over 100 m: height rises 0, 0.5, 1 along x; max height 10 m.
            var s = new[] { 0f, 0.5f, 1f, 0f, 0.5f, 1f, 0f, 0.5f, 1f };
            return new HeightField(3, 100f, 10f, s);
        }

        [Test]
        public void GetHeight_AtSamplePoints_MatchesGrid()
        {
            var q = new TerrainQuery(Ramp(), 0f);
            Assert.AreEqual(0f, q.GetHeight(0f, 0f), 1e-5f);
            Assert.AreEqual(5f, q.GetHeight(50f, 50f), 1e-5f);
            Assert.AreEqual(10f, q.GetHeight(100f, 100f), 1e-5f);
        }

        [Test]
        public void GetHeight_BetweenSamples_Interpolates()
        {
            var q = new TerrainQuery(Ramp(), 0f);
            Assert.AreEqual(2.5f, q.GetHeight(25f, 10f), 1e-5f);
        }

        [Test]
        public void GetHeight_OutsideMap_ClampsToEdge()
        {
            var q = new TerrainQuery(Ramp(), 0f);
            Assert.AreEqual(0f, q.GetHeight(-500f, 50f), 1e-5f);
            Assert.AreEqual(10f, q.GetHeight(900f, 50f), 1e-5f);
        }
    }
}
