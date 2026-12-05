using System;
using UnityEngine;
using IndianRailSim.Core;

namespace IndianRailSim.AI
{
    /// <summary>
    /// Configurable schedule entry for an AI (or player) railway service.
    /// </summary>
    [Serializable]
    public class RailwayTrainSchedule
    {
        public string trainNumber = "12607";
        public string serviceName = "Lalbagh Express";
        public AIServiceType serviceType = AIServiceType.Express;
        [Range(1, 5)] public int priority = 1;
        public TrainFormationConfig formationConfig;

        [Header("Station & Timing")]
        public int preferredPlatform = 1;
        public float initialSpawnDistanceMeters = 300f;
        public float firstStopDistanceMeters = 5050f;
        public float dwellTimeSeconds = 8f;
        public float scheduledDepartureMinutes = 0f;
        public float initialDelayMinutes = 0f;
        public bool isCancelled = false;
    }
}
