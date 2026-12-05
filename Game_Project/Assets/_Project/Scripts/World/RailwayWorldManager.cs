using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace IndianRailSim.World
{
    /// <summary>
    /// Central coordinator for TerrainConfig quality presets, world chunk streaming,
    /// and runtime memory/object profiling.
    /// </summary>
    public class RailwayWorldManager : MonoBehaviour
    {
        public TerrainConfig terrainConfig;
        public RailwayWorldStreamingController streamingController;
        public List<Terrain> sceneTerrains = new List<Terrain>();

        public int ActiveTerrainCount { get; private set; }
        public int VisibleRendererCount { get; private set; }
        public float TotalAllocatedMB { get; private set; }
        public float MeshMemoryMB { get; private set; }
        public float TextureMemoryMB { get; private set; }

        private void Start()
        {
            if (terrainConfig != null)
                ApplyQualityLevel(terrainConfig.activeQuality);
        }

        public void ApplyQualityLevel(WorldQualityLevel quality)
        {
            if (terrainConfig != null)
                terrainConfig.activeQuality = quality;

            float loadDist = terrainConfig != null ? terrainConfig.GetChunkLoadRadiusMeters(quality) : 1250f;
            float pixelErr = terrainConfig != null ? terrainConfig.GetTerrainPixelError(quality) : 12f;

            if (streamingController != null)
                streamingController.loadRadiusMeters = loadDist;

            foreach (var t in sceneTerrains)
            {
                if (t == null) continue;
                t.heightmapPixelError = pixelErr;
                t.basemapDistance = quality == WorldQualityLevel.Low ? 350f : (quality == WorldQualityLevel.High ? 1000f : 650f);
            }
        }

        public void CapturePerformanceSnapshot()
        {
            int activeTerrains = 0;
            foreach (var t in sceneTerrains)
            {
                if (t != null && t.gameObject.activeInHierarchy) activeTerrains++;
            }
            ActiveTerrainCount = activeTerrains;

            int visRends = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.enabled && r.gameObject.activeInHierarchy) visRends++;
            }
            VisibleRendererCount = visRends;

            TotalAllocatedMB = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);

            long meshBytes = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
                meshBytes += Profiler.GetRuntimeMemorySizeLong(m);
            MeshMemoryMB = meshBytes / (1024f * 1024f);

            long texBytes = 0;
            foreach (var tx in Resources.FindObjectsOfTypeAll<Texture>())
                texBytes += Profiler.GetRuntimeMemorySizeLong(tx);
            TextureMemoryMB = texBytes / (1024f * 1024f);
        }
    }
}
