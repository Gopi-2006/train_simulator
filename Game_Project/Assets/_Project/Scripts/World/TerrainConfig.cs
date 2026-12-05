using UnityEngine;

namespace IndianRailSim.World
{
    public enum WorldQualityLevel
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Configurable terrain & world-streaming quality presets for Android, iOS, and Windows.
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainConfig", menuName = "IndianRailSim/Terrain Config")]
    public class TerrainConfig : ScriptableObject
    {
        [Header("Terrain Dimensions")]
        public float tileLengthMeters = 1000f;
        public float tileWidthMeters = 600f;
        public float maxTerrainHeightMeters = 40f;
        public int heightmapResolution = 129;
        public int alphamapResolution = 64;

        [Header("Track Clearance")]
        public float trackClearanceHalfWidthMeters = 7.0f;
        public float embankmentBlendWidthMeters = 18.0f;
        public float trackSubgradeOffsetMeters = 0.55f;

        [Header("Quality Presets")]
        public WorldQualityLevel activeQuality = WorldQualityLevel.Medium;

        public float GetChunkLoadRadiusMeters(WorldQualityLevel q)
        {
            switch (q)
            {
                case WorldQualityLevel.Low: return 750f;
                case WorldQualityLevel.High: return 1750f;
                default: return 1250f;
            }
        }

        public float GetTerrainPixelError(WorldQualityLevel q)
        {
            switch (q)
            {
                case WorldQualityLevel.Low: return 24f;
                case WorldQualityLevel.High: return 5f;
                default: return 12f;
            }
        }

        public float GetVegetationDensityScale(WorldQualityLevel q)
        {
            switch (q)
            {
                case WorldQualityLevel.Low: return 0.35f;
                case WorldQualityLevel.High: return 1.0f;
                default: return 0.65f;
            }
        }
    }
}
