using UnityEngine;

namespace IndianRailSim.World
{
    /// <summary>
    /// Represents a 500m modular world chunk holding non-critical scenery, vegetation, buildings,
    /// and optional terrain reference. Never unloads core TrackSplines, signals, junctions, or OHE.
    /// </summary>
    public class RailwayWorldChunk : MonoBehaviour
    {
        public int chunkIndex;
        public float startDistanceMeters;
        public float endDistanceMeters;
        public GameObject sceneryRoot;
        public Terrain terrainTile;
        public int vegetationCount;

        public bool IsLoaded { get; private set; } = true;

        public void SetChunkLoaded(bool load)
        {
            if (IsLoaded == load) return;
            IsLoaded = load;

            if (sceneryRoot != null)
                sceneryRoot.SetActive(load);

            if (terrainTile != null)
                terrainTile.gameObject.SetActive(load);
        }

        public bool OverlapsRange(float minDist, float maxDist)
        {
            return endDistanceMeters >= minDist && startDistanceMeters <= maxDist;
        }
    }
}
