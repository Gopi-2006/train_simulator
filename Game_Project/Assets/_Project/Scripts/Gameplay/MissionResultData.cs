using System;

namespace IndianRailSim.Gameplay
{
    /// <summary>
    /// Recorded gameplay outcome for a completed or ended railway mission.
    /// Tracks only real simulated telemetry (no invented stats).
    /// </summary>
    [Serializable]
    public struct MissionResultData
    {
        public bool completed;
        public int finalScore;
        public string performanceGrade;
        public float distanceTravelledMeters;
        public float finalDelayMinutes;
        public float averageStopAccuracyMeters;
        public int overspeedIncidents;
        public int redSignalViolations;
        public int emergencyBrakeCount;
        public int objectivesCompleted;
        public int totalObjectives;
        public int xpAwarded;
        public int creditsAwarded;
    }
}
