using UnityEngine;

namespace AirRTS.World
{
    /// <summary>
    /// Read-only questions about the ground. Camera, movement and visibility all ask
    /// the same query so they agree on heights (technical plan §4.1).
    /// </summary>
    public interface ITerrainQuery
    {
        /// <summary>Map edge length in metres.</summary>
        float MapSize { get; }

        /// <summary>Ground height in metres at world (x, z), clamped to the map.</summary>
        float GetHeight(float worldX, float worldZ);

        /// <summary>World height of the water surface in metres.</summary>
        float WaterLevel { get; }
    }

    /// <summary>
    /// <see cref="ITerrainQuery"/> backed by a <see cref="HeightField"/>. Build it from
    /// the generator or from the terrain tiles actually placed in the scene.
    /// </summary>
    public sealed class TerrainQuery : ITerrainQuery
    {
        private readonly HeightField _field;

        /// <summary>Creates a query over an existing height field.</summary>
        public TerrainQuery(HeightField field, float waterLevel)
        {
            _field = field;
            WaterLevel = waterLevel;
        }

        /// <inheritdoc />
        public float MapSize => _field.SizeMeters;

        /// <inheritdoc />
        public float WaterLevel { get; }

        /// <summary>The height field behind this query.</summary>
        public HeightField Field => _field;

        /// <inheritdoc />
        public float GetHeight(float worldX, float worldZ) => _field.SampleMeters(worldX, worldZ);

        /// <summary>
        /// Rebuilds the combined height field from the scene's terrain tiles, so the
        /// query reflects what is rendered even after hand edits in the editor.
        /// <paramref name="tiles"/> is ordered z-major: index = tileZ * tilesPerSide + tileX.
        /// </summary>
        public static TerrainQuery FromTerrains(Terrain[] tiles, MapDefinition def)
        {
            int tileRes = def.heightmapResolutionPerTile;
            int n = def.GridResolution;
            var samples = new float[n * n];
            for (int tz = 0; tz < def.tilesPerSide; tz++)
            {
                for (int tx = 0; tx < def.tilesPerSide; tx++)
                {
                    var data = tiles[tz * def.tilesPerSide + tx].terrainData;
                    float[,] h = data.GetHeights(0, 0, tileRes, tileRes);
                    int offX = tx * (tileRes - 1);
                    int offZ = tz * (tileRes - 1);
                    for (int z = 0; z < tileRes; z++)
                        for (int x = 0; x < tileRes; x++)
                            samples[(offZ + z) * n + offX + x] = h[z, x];
                }
            }
            var field = new HeightField(n, def.mapSizeMeters, def.maxTerrainHeight, samples);
            return new TerrainQuery(field, def.waterLevel);
        }
    }
}
