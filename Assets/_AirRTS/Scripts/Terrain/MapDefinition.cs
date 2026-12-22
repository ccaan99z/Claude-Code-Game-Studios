using UnityEngine;

namespace AirRTS.World
{
    /// <summary>
    /// Design-time description of one map: size, tiling, vertical scale, water level
    /// and the parameters the deterministic heightmap generator uses.
    /// 1 Unity unit = 1 game metre. Every value here is a tunable starting point
    /// (GDD §3.1, technical plan §4.1), not a final balance number.
    /// </summary>
    [CreateAssetMenu(menuName = "AirRTS/Map Definition", fileName = "MapDefinition")]
    public sealed class MapDefinition : ScriptableObject
    {
        [Tooltip("Aircraft production uses a single bay at the ordering hangar or helipad.")]
        public bool dedicatedAircraftBays;

        [Header("Size and tiling")]
        [Tooltip("Edge length of the square map in metres (world units).")]
        public float mapSizeMeters = 8000f;

        [Tooltip("Terrain tiles per side. 2 gives four 4000 x 4000 m tiles.")]
        [Min(1)] public int tilesPerSide = 2;

        [Tooltip("Heightmap samples per tile edge. Unity accepts 2^n + 1 (33..4097).")]
        public int heightmapResolutionPerTile = 1025;

        [Tooltip("Height in metres that a normalised height of 1 maps to.")]
        public float maxTerrainHeight = 400f;

        [Tooltip("Alphamap (splat) resolution per tile.")]
        public int alphamapResolutionPerTile = 512;

        [Header("Water")]
        [Tooltip("World height of the water surface in metres. Deep water is impassable.")]
        public float waterLevel = 30f;

        [Header("Generator")]
        [Tooltip("Seed of the authored layout. The map is generated once, not per match.")]
        public int seed = 1337;

        [Tooltip("Lowest open-ground height in metres.")]
        public float baseGroundHeight = 45f;

        [Tooltip("Height range in metres added by rolling hills.")]
        public float hillAmplitude = 260f;

        [Tooltip("Number of hill features across the whole map (lowest octave).")]
        public float hillFrequency = 3f;

        [Range(1, 8)] public int hillOctaves = 5;
        [Range(0.1f, 0.9f)] public float hillPersistence = 0.5f;

        [Tooltip("0 = rounded hills, 1 = sharp ridges.")]
        [Range(0f, 1f)] public float ridgeBlend = 0.35f;

        [Header("River (runs along the anti-diagonal, x + z = mapSize)")]
        public float riverWidth = 160f;
        public float riverBankWidth = 220f;
        public float riverBedHeight = 18f;
        public float riverMeanderAmplitude = 350f;
        public float riverMeanderWavelength = 2600f;

        [Header("Fords (shallow crossings; a ford at +d along the river has its mirror at -d)")]
        [Tooltip("Positions of the fords along the river axis, metres from the map centre. Each value adds a mirrored pair.")]
        public float[] fordAlongOffsets = { 1500f };
        [Tooltip("Width of a ford along the river, metres.")]
        public float fordWidth = 140f;
        [Tooltip("Ford surface height above the water level, metres.")]
        public float fordClearance = 3f;

        [Header("Start areas (faction B is the point mirror of faction A)")]
        public Vector2 startAreaA = new Vector2(1600f, 1600f);
        public float startAreaRadius = 450f;
        public float startAreaBlend = 350f;
        public float startAreaHeight = 90f;

        /// <summary>Edge length of one terrain tile in metres.</summary>
        public float TileSizeMeters => mapSizeMeters / tilesPerSide;

        /// <summary>Samples per edge of the combined heightmap (tiles share edge samples).</summary>
        public int GridResolution => tilesPerSide * (heightmapResolutionPerTile - 1) + 1;

        /// <summary>Distance in metres between two neighbouring height samples.</summary>
        public float SampleSpacing => mapSizeMeters / (GridResolution - 1);

        /// <summary>Centre of the map in world XZ.</summary>
        public Vector2 Center => new Vector2(mapSizeMeters * 0.5f, mapSizeMeters * 0.5f);

        /// <summary>Faction B start area: point mirror of A through the map centre.</summary>
        public Vector2 StartAreaB => new Vector2(mapSizeMeters - startAreaA.x, mapSizeMeters - startAreaA.y);

        /// <summary>Returns the start area of faction 0 (A) or 1 (B).</summary>
        public Vector2 GetStartArea(int factionIndex) => factionIndex == 0 ? startAreaA : StartAreaB;

        /// <summary>River centre-line offset across the axis at a given distance along it.</summary>
        public float RiverMeander(float along) =>
            riverMeanderAmplitude * Mathf.Sin(along * 2f * Mathf.PI / riverMeanderWavelength);

        /// <summary>World XZ of a point given river-axis coordinates (along, across).</summary>
        public Vector2 RiverToWorld(float along, float across)
        {
            const float invSqrt2 = 0.70710678f;
            return new Vector2((along + across) * invSqrt2 + mapSizeMeters * 0.5f,
                               (across - along) * invSqrt2 + mapSizeMeters * 0.5f);
        }

        /// <summary>Number of fords (each offset gives a mirrored pair).</summary>
        public int FordCount => fordAlongOffsets == null ? 0 : fordAlongOffsets.Length * 2;

        /// <summary>World XZ of ford <paramref name="i"/>. Ford 2k+1 is the point mirror of ford 2k.</summary>
        public Vector2 GetFord(int i)
        {
            float along = fordAlongOffsets[i / 2] * (i % 2 == 0 ? 1f : -1f);
            return RiverToWorld(along, RiverMeander(along));
        }

        /// <summary>
        /// Bank points on either side of ford <paramref name="i"/>, on the ford's axis.
        /// Ground routes enter at one and leave at the other.
        /// </summary>
        public void GetFordBanks(int i, out Vector2 bankLow, out Vector2 bankHigh)
        {
            float along = fordAlongOffsets[i / 2] * (i % 2 == 0 ? 1f : -1f);
            float centre = RiverMeander(along);
            float reach = riverWidth * 0.5f + riverBankWidth * 0.8f;
            bankLow = RiverToWorld(along, centre - reach);
            bankHigh = RiverToWorld(along, centre + reach);
        }

        /// <summary>True when the per-tile resolution is one Unity's TerrainData accepts.</summary>
        public bool HasValidResolution()
        {
            int n = heightmapResolutionPerTile - 1;
            return heightmapResolutionPerTile >= 33 && heightmapResolutionPerTile <= 4097 && (n & (n - 1)) == 0;
        }
    }
}
