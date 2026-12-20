using AirRTS.World;
using NUnit.Framework;
using UnityEngine;

namespace AirRTS.Tests
{
    public class HeightmapGeneratorTests
    {
        [Test]
        public void Generate_IsPointSymmetricThroughCentre()
        {
            HeightField field = HeightmapGenerator.Generate(TestFixtures.SmallMap());
            int n = field.Resolution;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                    Assert.AreEqual(field.GetNormalized(x, z), field.GetNormalized(n - 1 - x, n - 1 - z), 0f,
                        $"Asymmetric at ({x},{z})");
        }

        [Test]
        public void Generate_SameSeed_ProducesIdenticalHeights()
        {
            float[] a = HeightmapGenerator.Generate(TestFixtures.SmallMap(42)).Samples;
            float[] b = HeightmapGenerator.Generate(TestFixtures.SmallMap(42)).Samples;
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void Generate_DifferentSeed_ProducesDifferentHeights()
        {
            float[] a = HeightmapGenerator.Generate(TestFixtures.SmallMap(1)).Samples;
            float[] b = HeightmapGenerator.Generate(TestFixtures.SmallMap(2)).Samples;
            CollectionAssert.AreNotEqual(a, b);
        }

        [Test]
        public void Generate_AllSamplesNormalised()
        {
            foreach (float h in HeightmapGenerator.Generate(TestFixtures.SmallMap()).Samples)
                Assert.That(h, Is.InRange(0f, 1f));
        }

        [Test]
        public void StartAreas_AreFlatAndEqualHeight()
        {
            var map = TestFixtures.SmallMap();
            HeightField field = HeightmapGenerator.Generate(map);
            float inner = map.startAreaRadius * 0.8f;
            for (int f = 0; f < 2; f++)
            {
                Vector2 c = map.GetStartArea(f);
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.PI / 4f;
                    float h = field.SampleMeters(c.x + Mathf.Cos(ang) * inner, c.y + Mathf.Sin(ang) * inner);
                    Assert.AreEqual(map.startAreaHeight, h, 0.5f, $"Faction {f} start area not flat at sample {i}");
                }
            }
        }

        [Test]
        public void RiverCentre_IsBelowWaterLevel()
        {
            var map = TestFixtures.SmallMap();
            HeightField field = HeightmapGenerator.Generate(map);
            // The map centre lies on the river's axis (meander offset is zero there).
            Assert.Less(field.SampleMeters(map.Center.x, map.Center.y), map.waterLevel);
        }

        [Test]
        public void OpenGround_MostlyAboveWater()
        {
            var map = TestFixtures.SmallMap();
            HeightField field = HeightmapGenerator.Generate(map);
            int dry = 0;
            foreach (float h in field.Samples) if (h * map.maxTerrainHeight >= map.waterLevel) dry++;
            Assert.Greater(dry / (float)field.Samples.Length, 0.85f);
        }

        [Test]
        public void ExtractTile_NeighbouringTilesShareEdgeSamples()
        {
            var map = TestFixtures.SmallMap();
            HeightField field = HeightmapGenerator.Generate(map);
            int res = map.heightmapResolutionPerTile;
            float[,] t00 = field.ExtractTile(0, 0, res);
            float[,] t10 = field.ExtractTile(1, 0, res);
            float[,] t01 = field.ExtractTile(0, 1, res);
            for (int i = 0; i < res; i++)
            {
                Assert.AreEqual(t00[i, res - 1], t10[i, 0], 0f, "Seam between tiles (0,0) and (1,0)");
                Assert.AreEqual(t00[res - 1, i], t01[0, i], 0f, "Seam between tiles (0,0) and (0,1)");
            }
        }
    }
}
