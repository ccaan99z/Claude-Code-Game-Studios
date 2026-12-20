using AirRTS.CameraSystem;
using AirRTS.World;
using UnityEngine;

namespace AirRTS.Tests
{
    /// <summary>Factory helpers shared by the EditMode tests.</summary>
    public static class TestFixtures
    {
        /// <summary>
        /// The default 8 km map at a low per-tile resolution (129), so generator tests
        /// run in milliseconds while keeping every other default.
        /// </summary>
        public static MapDefinition SmallMap(int seed = 1337)
        {
            var map = ScriptableObject.CreateInstance<MapDefinition>();
            map.heightmapResolutionPerTile = 129;
            map.alphamapResolutionPerTile = 64;
            map.seed = seed;
            return map;
        }

        /// <summary>Default camera settings.</summary>
        public static CameraSettings DefaultCamera() => ScriptableObject.CreateInstance<CameraSettings>();

        /// <summary>Flat ground at a fixed height, for camera tests.</summary>
        public sealed class FlatTerrain : ITerrainQuery
        {
            private readonly float _height;
            public FlatTerrain(float height, float size = 8000f) { _height = height; MapSize = size; }
            public float MapSize { get; }
            public float WaterLevel => 0f;
            public float GetHeight(float worldX, float worldZ) => _height;
        }

        /// <summary>Flat ground with a tall square block, for clearance tests.</summary>
        public sealed class BlockTerrain : ITerrainQuery
        {
            public Rect Block;
            public float BlockHeight;
            public float MapSize => 8000f;
            public float WaterLevel => 0f;
            public float GetHeight(float worldX, float worldZ) =>
                Block.Contains(new Vector2(worldX, worldZ)) ? BlockHeight : 0f;
        }
    }
}
