using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Train;

namespace IndianRailSim.World
{
    /// <summary>
    /// Streams RailwayWorldChunks around the active train (supporting both forward and reverse travel)
    /// without duplicate loading or unloading active track/signal/junction infrastructure.
    /// </summary>
    public class RailwayWorldStreamingController : MonoBehaviour
    {
        [Header("Streaming Settings")]
        public TrainController trackedTrain;
        public float loadRadiusMeters = 1250f;
        public float unloadHysteresisMeters = 250f;

        [Header("Registered Chunks")]
        public List<RailwayWorldChunk> chunks = new List<RailwayWorldChunk>();

        private readonly HashSet<int> _loadedIndices = new HashSet<int>();

        public int ActiveChunkCount => _loadedIndices.Count;
        public IReadOnlyCollection<int> LoadedChunkIndices => _loadedIndices;

        private void Start()
        {
            UpdateStreaming();
        }

        private void Update()
        {
            UpdateStreaming();
        }

        public void RegisterChunks(IEnumerable<RailwayWorldChunk> list)
        {
            chunks.Clear();
            _loadedIndices.Clear();
            if (list == null) return;
            foreach (var c in list)
            {
                if (c == null) continue;
                chunks.Add(c);
                if (c.IsLoaded) _loadedIndices.Add(c.chunkIndex);
            }
        }

        public void UpdateStreaming()
        {
            if (trackedTrain == null || trackedTrain.movementController == null || chunks.Count == 0)
                return;

            float leadDist = trackedTrain.movementController.LeadDistanceMeters;
            float trainLen = trackedTrain.couplingController != null ? trackedTrain.couplingController.TotalLengthMeters : 210f;
            UpdateStreamingAtDistance(leadDist, trainLen);
        }

        public void UpdateStreamingAtDistance(float leadDistanceMeters, float trainLengthMeters)
        {
            float tailDist = leadDistanceMeters - Mathf.Max(0f, trainLengthMeters);
            float loadMin = tailDist - loadRadiusMeters;
            float loadMax = leadDistanceMeters + loadRadiusMeters;
            float unloadMin = loadMin - unloadHysteresisMeters;
            float unloadMax = loadMax + unloadHysteresisMeters;

            for (int i = 0; i < chunks.Count; i++)
            {
                RailwayWorldChunk chunk = chunks[i];
                if (chunk == null) continue;

                bool shouldLoad = chunk.OverlapsRange(loadMin, loadMax);
                bool shouldUnload = !chunk.OverlapsRange(unloadMin, unloadMax);

                if (shouldLoad && !chunk.IsLoaded)
                {
                    chunk.SetChunkLoaded(true);
                    _loadedIndices.Add(chunk.chunkIndex);
                }
                else if (shouldUnload && chunk.IsLoaded)
                {
                    chunk.SetChunkLoaded(false);
                    _loadedIndices.Remove(chunk.chunkIndex);
                }
                else if (chunk.IsLoaded)
                {
                    _loadedIndices.Add(chunk.chunkIndex);
                }
            }
        }
    }
}
