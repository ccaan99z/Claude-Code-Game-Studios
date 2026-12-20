using UnityEngine;
using UnityEngine.Rendering;

namespace AirRTS.World
{
    /// <summary>Tunable look of the strategic topographic layer (GDD §9).</summary>
    [System.Serializable]
    public sealed class TopographyStyle
    {
        [Tooltip("Texture size in pixels covering the whole map.")]
        public int textureSize = 2048;

        [Tooltip("Height difference between minor contour lines, metres.")]
        public float contourInterval = 20f;

        [Tooltip("Every Nth contour is drawn as a major (brighter) line.")]
        public int majorContourEvery = 5;

        [Tooltip("Coordinate grid spacing in metres.")]
        public float gridSpacing = 1000f;

        [Tooltip("Vertices per edge of the strategic mesh.")]
        public int meshResolution = 257;

        public Color lowGround = new Color(0.05f, 0.09f, 0.08f);
        public Color highGround = new Color(0.20f, 0.27f, 0.22f);
        public Color water = new Color(0.03f, 0.07f, 0.13f);
        public Color minorContour = new Color(0.36f, 0.55f, 0.42f);
        public Color majorContour = new Color(0.62f, 0.86f, 0.66f);
        public Color grid = new Color(0.40f, 0.52f, 0.62f);
    }

    /// <summary>
    /// Builds the strategic view's dark topographic map: a texture with height tint,
    /// contour lines and a coordinate grid, and a low-detail mesh of the same ground.
    /// Both use the same world coordinates as the terrain tiles.
    /// </summary>
    public static class StrategicTopography
    {
        /// <summary>Bakes the topographic texture for the whole map.</summary>
        public static Texture2D BakeTexture(HeightField field, float waterLevel, TopographyStyle style)
        {
            int size = style.textureSize;
            var pixels = new Color32[size * size];
            float metersPerPixel = field.SizeMeters / size;

            // Height band index per pixel, sampled at pixel centres.
            var band = new int[size * size];
            var height = new float[size * size];
            float minH = float.MaxValue, maxH = float.MinValue;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float h = field.SampleMeters((x + 0.5f) * metersPerPixel, (y + 0.5f) * metersPerPixel);
                    height[y * size + x] = h;
                    band[y * size + x] = Mathf.FloorToInt(h / style.contourInterval);
                    if (h < minH) minH = h;
                    if (h > maxH) maxH = h;
                }
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    float h = height[i];
                    Color c = h < waterLevel
                        ? style.water
                        : Color.Lerp(style.lowGround, style.highGround, Mathf.InverseLerp(minH, maxH, h));

                    // A contour crosses this pixel when a right or upper neighbour is in a lower band.
                    int b = band[i];
                    int bRight = x + 1 < size ? band[i + 1] : b;
                    int bUp = y + 1 < size ? band[i + size] : b;
                    int lower = Mathf.Max(b, Mathf.Max(bRight, bUp));
                    if (h >= waterLevel && (bRight != b || bUp != b))
                    {
                        bool major = style.majorContourEvery > 0 && lower % style.majorContourEvery == 0;
                        c = major ? style.majorContour : Color.Lerp(c, style.minorContour, 0.8f);
                    }

                    if (IsGridPixel(x, metersPerPixel, style.gridSpacing) || IsGridPixel(y, metersPerPixel, style.gridSpacing))
                        c = Color.Lerp(c, style.grid, 0.65f);

                    pixels[i] = c;
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "StrategicTopography",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
        }

        /// <summary>True when pixel column/row <paramref name="p"/> contains a grid line.</summary>
        public static bool IsGridPixel(int p, float metersPerPixel, float gridSpacing)
        {
            if (gridSpacing <= 0f) return false;
            float start = p * metersPerPixel;
            float end = start + metersPerPixel;
            return Mathf.FloorToInt(start / gridSpacing) != Mathf.FloorToInt(end / gridSpacing) || start % gridSpacing == 0f;
        }

        /// <summary>
        /// Builds a regular grid mesh of the ground with UVs spanning the whole map,
        /// for display with the baked texture in strategic view.
        /// </summary>
        public static Mesh BuildMesh(HeightField field, int resolution)
        {
            int n = Mathf.Max(2, resolution);
            var vertices = new Vector3[n * n];
            var uvs = new Vector2[n * n];
            float step = field.SizeMeters / (n - 1);
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    float wx = x * step;
                    float wz = z * step;
                    vertices[z * n + x] = new Vector3(wx, field.SampleMeters(wx, wz), wz);
                    uvs[z * n + x] = new Vector2((float)x / (n - 1), (float)z / (n - 1));
                }
            }

            var triangles = new int[(n - 1) * (n - 1) * 6];
            int t = 0;
            for (int z = 0; z < n - 1; z++)
            {
                for (int x = 0; x < n - 1; x++)
                {
                    int i = z * n + x;
                    triangles[t++] = i;
                    triangles[t++] = i + n;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + n;
                    triangles[t++] = i + n + 1;
                }
            }

            var mesh = new Mesh { name = "StrategicTopographyMesh", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
