using UnityEngine;

namespace AirRTS.World
{
    /// <summary>
    /// A square grid of normalised heights (0..1) covering the whole map, row-major
    /// with index = z * Resolution + x. This is the single source of height data that
    /// terrain tiles, the strategic topography and <see cref="TerrainQuery"/> share.
    /// </summary>
    public sealed class HeightField
    {
        /// <summary>Samples per edge.</summary>
        public int Resolution { get; }

        /// <summary>Map edge length in metres.</summary>
        public float SizeMeters { get; }

        /// <summary>Metres that a normalised height of 1 represents.</summary>
        public float MaxHeight { get; }

        /// <summary>Raw normalised samples, row-major (z, x).</summary>
        public float[] Samples { get; }

        /// <summary>Creates a height field. <paramref name="samples"/> must hold resolution² values.</summary>
        public HeightField(int resolution, float sizeMeters, float maxHeight, float[] samples)
        {
            Resolution = resolution;
            SizeMeters = sizeMeters;
            MaxHeight = maxHeight;
            Samples = samples;
        }

        /// <summary>Distance in metres between neighbouring samples.</summary>
        public float Spacing => SizeMeters / (Resolution - 1);

        /// <summary>Normalised height at grid index (x, z).</summary>
        public float GetNormalized(int x, int z) => Samples[z * Resolution + x];

        /// <summary>Height in metres at grid index (x, z).</summary>
        public float GetMeters(int x, int z) => Samples[z * Resolution + x] * MaxHeight;

        /// <summary>
        /// Bilinear height in metres at world position (x, z). Positions outside the
        /// map are clamped to its edge.
        /// </summary>
        public float SampleMeters(float worldX, float worldZ)
        {
            float fx = Mathf.Clamp(worldX / Spacing, 0f, Resolution - 1);
            float fz = Mathf.Clamp(worldZ / Spacing, 0f, Resolution - 1);
            int x0 = Mathf.Min((int)fx, Resolution - 2);
            int z0 = Mathf.Min((int)fz, Resolution - 2);
            float tx = fx - x0;
            float tz = fz - z0;
            float h00 = GetNormalized(x0, z0);
            float h10 = GetNormalized(x0 + 1, z0);
            float h01 = GetNormalized(x0, z0 + 1);
            float h11 = GetNormalized(x0 + 1, z0 + 1);
            float h0 = h00 + (h10 - h00) * tx;
            float h1 = h01 + (h11 - h01) * tx;
            return (h0 + (h1 - h0) * tz) * MaxHeight;
        }

        /// <summary>
        /// Copies the samples one terrain tile needs into a [z, x] array, as
        /// <c>TerrainData.SetHeights</c> expects. Adjacent tiles share their edge row/column.
        /// </summary>
        public float[,] ExtractTile(int tileX, int tileZ, int tileResolution)
        {
            var result = new float[tileResolution, tileResolution];
            int offX = tileX * (tileResolution - 1);
            int offZ = tileZ * (tileResolution - 1);
            for (int z = 0; z < tileResolution; z++)
            {
                int row = (offZ + z) * Resolution + offX;
                for (int x = 0; x < tileResolution; x++)
                    result[z, x] = Samples[row + x];
            }
            return result;
        }
    }
}
