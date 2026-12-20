using UnityEngine;

namespace AirRTS.World
{
    /// <summary>
    /// Deterministic generator of the authored sandbox heightmap: rolling hills and
    /// ridges, one meandering river along the anti-diagonal and two flat start areas.
    /// The result is point-symmetric through the map centre, so both factions get the
    /// same ground. Same <see cref="MapDefinition"/> in, same heights out.
    /// </summary>
    public static class HeightmapGenerator
    {
        /// <summary>Generates the full combined height field for <paramref name="def"/>.</summary>
        public static HeightField Generate(MapDefinition def)
        {
            int n = def.GridResolution;
            float spacing = def.SampleSpacing;
            var samples = new float[n * n];
            int total = n * n;
            int half = (total + 1) / 2; // the centre sample (odd n) is its own mirror

            for (int k = 0; k < half; k++)
            {
                int z = k / n;
                int x = k % n;
                float meters = HeightAt(def, x * spacing, z * spacing);
                float normalized = Mathf.Clamp01(meters / def.maxTerrainHeight);
                samples[k] = normalized;
                samples[total - 1 - k] = normalized; // point mirror through the centre
            }

            return new HeightField(n, def.mapSizeMeters, def.maxTerrainHeight, samples);
        }

        /// <summary>
        /// Unmirrored height in metres at a world position. Exposed for tests; the
        /// symmetric map comes from <see cref="Generate"/>.
        /// </summary>
        public static float HeightAt(MapDefinition def, float wx, float wz)
        {
            float size = def.mapSizeMeters;
            float u = wx / size;
            float v = wz / size;

            // Hills: fBm blended with ridged noise.
            float smooth = Fbm(def.seed, u * def.hillFrequency, v * def.hillFrequency, def.hillOctaves, def.hillPersistence);
            float ridged = RidgedFbm(def.seed + 7919, u * def.hillFrequency * 1.3f, v * def.hillFrequency * 1.3f, def.hillOctaves, def.hillPersistence);
            float hills = Mathf.Lerp(smooth, ridged, def.ridgeBlend);
            float h = def.baseGroundHeight + hills * def.hillAmplitude;

            // River valley along x + z = size, meandering with an odd function so the
            // point mirror maps the river onto itself.
            const float invSqrt2 = 0.70710678f;
            float along = (wx - wz) * invSqrt2;
            float across = (wx + wz - size) * invSqrt2;
            float meander = def.riverMeanderAmplitude * Mathf.Sin(along * 2f * Mathf.PI / def.riverMeanderWavelength);
            float distToRiver = Mathf.Abs(across - meander);
            float halfWidth = def.riverWidth * 0.5f;
            if (distToRiver < halfWidth + def.riverBankWidth)
            {
                float t = Mathf.InverseLerp(halfWidth, halfWidth + def.riverBankWidth, distToRiver);
                float bank = SmoothStep(t);
                h = Mathf.Lerp(def.riverBedHeight, h, bank);

                // Fords: raise the bed just above the water so ground units can cross.
                // Offsets come in +d/-d pairs, which keeps the point symmetry.
                if (def.fordAlongOffsets != null)
                {
                    float fordHeight = def.waterLevel + def.fordClearance;
                    foreach (float d in def.fordAlongOffsets)
                    {
                        float near = Mathf.Min(Mathf.Abs(along - d), Mathf.Abs(along + d));
                        float half = def.fordWidth * 0.5f;
                        if (near < half + def.riverBankWidth && h < fordHeight)
                        {
                            float k = 1f - SmoothStep(Mathf.InverseLerp(half, half + def.riverBankWidth, near));
                            h = Mathf.Lerp(h, fordHeight, k);
                        }
                    }
                }
            }

            // Flat start areas (A and its mirror B). Both are evaluated so the mirror
            // step never copies an un-flattened half.
            h = FlattenStartArea(def, def.startAreaA, wx, wz, h);
            h = FlattenStartArea(def, def.StartAreaB, wx, wz, h);
            return h;
        }

        private static float FlattenStartArea(MapDefinition def, Vector2 centre, float wx, float wz, float h)
        {
            float d = Vector2.Distance(centre, new Vector2(wx, wz));
            if (d >= def.startAreaRadius + def.startAreaBlend) return h;
            float t = Mathf.InverseLerp(def.startAreaRadius, def.startAreaRadius + def.startAreaBlend, d);
            return Mathf.Lerp(def.startAreaHeight, h, SmoothStep(t));
        }

        private static float SmoothStep(float t) => t * t * (3f - 2f * t);

        /// <summary>Fractal value noise in 0..1.</summary>
        public static float Fbm(int seed, float x, float y, int octaves, float persistence)
        {
            float sum = 0f, amp = 1f, norm = 0f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * ValueNoise(seed + i * 1013, x * freq, y * freq);
                norm += amp;
                amp *= persistence;
                freq *= 2f;
            }
            return sum / norm;
        }

        /// <summary>Ridged fractal noise in 0..1 (sharp crests).</summary>
        public static float RidgedFbm(int seed, float x, float y, int octaves, float persistence)
        {
            float sum = 0f, amp = 1f, norm = 0f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(ValueNoise(seed + i * 2027, x * freq, y * freq) * 2f - 1f);
                sum += amp * n * n;
                norm += amp;
                amp *= persistence;
                freq *= 2f;
            }
            return sum / norm;
        }

        /// <summary>Smooth lattice value noise in 0..1, fully determined by the seed.</summary>
        public static float ValueNoise(int seed, float x, float y)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = x - x0;
            float ty = y - y0;
            tx = tx * tx * tx * (tx * (tx * 6f - 15f) + 10f);
            ty = ty * ty * ty * (ty * (ty * 6f - 15f) + 10f);
            float a = Hash01(seed, x0, y0);
            float b = Hash01(seed, x0 + 1, y0);
            float c = Hash01(seed, x0, y0 + 1);
            float d = Hash01(seed, x0 + 1, y0 + 1);
            float ab = a + (b - a) * tx;
            float cd = c + (d - c) * tx;
            return ab + (cd - ab) * ty;
        }

        private static float Hash01(int seed, int x, int y)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)x * 0x85EBCA77u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE3Du;
                h *= 0x27D4EB2Fu;
                h ^= h >> 15;
                h *= 0x165667B1u;
                h ^= h >> 13;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }
    }
}
