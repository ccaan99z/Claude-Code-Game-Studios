using System;
using UnityEngine;

namespace AirRTS.World
{
    /// <summary>
    /// Turns a <see cref="HeightField"/> into seamless Unity terrain tiles. Tiles share
    /// their edge samples, so neighbouring tiles meet without gaps.
    /// </summary>
    public static class TerrainBuilder
    {
        /// <summary>
        /// Creates one <see cref="TerrainData"/> per tile, filled with heights and
        /// splat weights. Returned z-major: index = tileZ * tilesPerSide + tileX.
        /// </summary>
        public static TerrainData[] CreateTileData(MapDefinition def, HeightField field, TerrainLayer[] layers)
        {
            int tiles = def.tilesPerSide;
            var result = new TerrainData[tiles * tiles];
            for (int tz = 0; tz < tiles; tz++)
            {
                for (int tx = 0; tx < tiles; tx++)
                {
                    var data = new TerrainData
                    {
                        name = $"TerrainTile_{tx}_{tz}",
                        heightmapResolution = def.heightmapResolutionPerTile,
                    };
                    // size must be set after heightmapResolution, which resets it.
                    data.size = new Vector3(def.TileSizeMeters, def.maxTerrainHeight, def.TileSizeMeters);
                    data.SetHeights(0, 0, field.ExtractTile(tx, tz, def.heightmapResolutionPerTile));

                    if (layers != null && layers.Length > 0)
                    {
                        data.terrainLayers = layers;
                        data.alphamapResolution = def.alphamapResolutionPerTile;
                        data.SetAlphamaps(0, 0, SplatPainter.Paint(def, field, tx, tz, layers.Length));
                    }
                    result[tz * tiles + tx] = data;
                }
            }
            return result;
        }

        /// <summary>
        /// Places terrain GameObjects for the given tile data under <paramref name="parent"/>.
        /// All tiles share one grouping id so Unity auto-connects their seams and LOD.
        /// </summary>
        public static Terrain[] PlaceTiles(MapDefinition def, TerrainData[] data, Material material, Transform parent)
        {
            if (data.Length != def.tilesPerSide * def.tilesPerSide)
                throw new ArgumentException("Tile data count does not match the map definition.", nameof(data));

            var terrains = new Terrain[data.Length];
            for (int tz = 0; tz < def.tilesPerSide; tz++)
            {
                for (int tx = 0; tx < def.tilesPerSide; tx++)
                {
                    int i = tz * def.tilesPerSide + tx;
                    var go = Terrain.CreateTerrainGameObject(data[i]);
                    go.name = $"Terrain_{tx}_{tz}";
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = new Vector3(tx * def.TileSizeMeters, 0f, tz * def.TileSizeMeters);
                    var terrain = go.GetComponent<Terrain>();
                    terrain.groupingID = 1;
                    terrain.allowAutoConnect = true;
                    terrain.heightmapPixelError = 4f;
                    terrain.basemapDistance = 1500f;
                    if (material != null) terrain.materialTemplate = material;
                    terrains[i] = terrain;
                }
            }
            return terrains;
        }
    }

    /// <summary>
    /// Paints splat weights from height and slope: grass on open ground, mud near
    /// water, rock on steep slopes. Layer order: 0 grass, 1 rock, 2 mud.
    /// </summary>
    public static class SplatPainter
    {
        /// <summary>Slope in degrees above which rock fully replaces grass.</summary>
        public const float RockSlopeFull = 32f;

        /// <summary>Slope in degrees where rock starts to show.</summary>
        public const float RockSlopeStart = 18f;

        /// <summary>Returns [z, x, layer] weights for one tile.</summary>
        public static float[,,] Paint(MapDefinition def, HeightField field, int tileX, int tileZ, int layerCount)
        {
            int res = def.alphamapResolutionPerTile;
            var maps = new float[res, res, layerCount];
            float tile = def.TileSizeMeters;
            float step = tile / (res - 1);
            float probe = field.Spacing;

            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float wx = tileX * tile + x * step;
                    float wz = tileZ * tile + z * step;
                    float h = field.SampleMeters(wx, wz);
                    float dx = field.SampleMeters(wx + probe, wz) - field.SampleMeters(wx - probe, wz);
                    float dz = field.SampleMeters(wx, wz + probe) - field.SampleMeters(wx, wz - probe);
                    float slope = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) / (2f * probe)) * Mathf.Rad2Deg;

                    float rock = Mathf.InverseLerp(RockSlopeStart, RockSlopeFull, slope);
                    float mud = 1f - Mathf.InverseLerp(def.waterLevel + 2f, def.waterLevel + 14f, h);
                    mud *= 1f - rock;
                    float grass = Mathf.Max(0f, 1f - rock - mud);

                    if (layerCount > 0) maps[z, x, 0] = grass;
                    if (layerCount > 1) maps[z, x, 1] = rock;
                    if (layerCount > 2) maps[z, x, 2] = mud;
                }
            }
            return maps;
        }
    }
}
