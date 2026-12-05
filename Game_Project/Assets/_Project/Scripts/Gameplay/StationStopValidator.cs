using UnityEngine;
using IndianRailSim.Route;
using IndianRailSim.Train;

namespace IndianRailSim.Gameplay
{
    /// <summary>
    /// Validates station stops: approach speed guidance, platform alignment, stopping position accuracy,
    /// complete standstill, and dwell timer.
    /// </summary>
    public class StationStopValidator : MonoBehaviour
    {
        [SerializeField] private float approachAlertDistanceMeters = 350f;
        [SerializeField] private float standstillThresholdKmh = 0.25f;

        public bool IsApproachingStation { get; private set; }
        public bool IsStoppedWithinZone { get; private set; }
        public bool CurrentStopValidated { get; private set; }
        public float RecommendedApproachSpeedKmh { get; private set; } = 60f;
        public float DwellElapsedSeconds { get; private set; }
        public float LastStopAccuracyErrorMeters { get; private set; }
        public string GuidanceText { get; private set; } = "PROCEED";

        public void ResetForNextStation()
        {
            IsStoppedWithinZone = false;
            CurrentStopValidated = false;
            DwellElapsedSeconds = 0f;
            GuidanceText = "PROCEED";
        }

        public bool EvaluateStop(RouteStationStop targetStop, float leadDistanceMeters, float speedKmh, TrainDoorController doorCtrl, float dt)
        {
            if (targetStop == null)
            {
                IsApproachingStation = false;
                GuidanceText = "ROUTE COMPLETE";
                return false;
            }

            float remaining = targetStop.stopDistanceMeters - leadDistanceMeters;
            float absErr = Mathf.Abs(remaining);
            float absSpeed = Mathf.Abs(speedKmh);

            IsApproachingStation = remaining <= approachAlertDistanceMeters && remaining >= -targetStop.stopToleranceMeters;

            if (remaining > 5f)
            {
                float recMs = Mathf.Sqrt(2f * 0.50f * Mathf.Max(0f, remaining));
                RecommendedApproachSpeedKmh = Mathf.Clamp(recMs * 3.6f, 15f, 65f);
            }
            else
            {
                RecommendedApproachSpeedKmh = 10f;
            }

            bool inZone = absErr <= targetStop.stopToleranceMeters;
            bool stopped = absSpeed <= standstillThresholdKmh;

            if (remaining < -targetStop.stopToleranceMeters)
            {
                IsStoppedWithinZone = false;
                GuidanceText = $"OVERSHOT {targetStop.stationCode} ({absErr:0.0}m)";
                return false;
            }

            if (inZone && stopped)
            {
                IsStoppedWithinZone = true;
                LastStopAccuracyErrorMeters = absErr;
                DwellElapsedSeconds += dt;

                if (DwellElapsedSeconds >= targetStop.dwellTimeSeconds)
                {
                    CurrentStopValidated = true;
                    GuidanceText = $"DEPARTURE CLEAR - {targetStop.stationCode} PF-{targetStop.platformNumber}";
                    return true;
                }

                float remDwell = Mathf.Max(0f, targetStop.dwellTimeSeconds - DwellElapsedSeconds);
                GuidanceText = $"BOARDING PF-{targetStop.platformNumber} ({remDwell:0}s) | Err:{absErr:0.1}m";
                return false;
            }

            IsStoppedWithinZone = false;
            if (IsApproachingStation)
                GuidanceText = $"STOP AT {targetStop.stationCode} PF-{targetStop.platformNumber} IN {remaining:0}m (REC {RecommendedApproachSpeedKmh:0} km/h)";
            else
                GuidanceText = $"NEXT: {targetStop.stationName} ({remaining:0}m)";

            return false;
        }
    }
}
