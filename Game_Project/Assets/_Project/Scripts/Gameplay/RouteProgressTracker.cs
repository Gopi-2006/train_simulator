using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Route;
using IndianRailSim.Train;
using IndianRailSim.Signalling;

namespace IndianRailSim.Gameplay
{
    /// <summary>
    /// Tracks train distance along the active RouteConfig, remaining distance to the next station stop,
    /// distance/aspect of the next RailwaySignalController, and active route speed restrictions.
    /// </summary>
    public class RouteProgressTracker : MonoBehaviour
    {
        public RouteConfig routeConfig;
        public TrainMovementController movementController;
        public List<RailwaySignalController> routeSignals = new List<RailwaySignalController>();

        public int CurrentStopIndex { get; private set; }
        public float CurrentDistanceMeters { get; private set; }
        public float TotalRouteLengthMeters { get; private set; }
        public float Progress01 { get; private set; }
        public float CurrentPermittedSpeedKmh { get; private set; } = 110f;
        public float DistanceToNextStationMeters { get; private set; }
        public float DistanceToNextSignalMeters { get; private set; }
        public RailwaySignalController NextSignal { get; private set; }

        public RouteStationStop CurrentStation =>
            (routeConfig != null && CurrentStopIndex > 0 && CurrentStopIndex - 1 < routeConfig.stationStops.Count)
                ? routeConfig.stationStops[CurrentStopIndex - 1]
                : (routeConfig != null && routeConfig.stationStops.Count > 0 ? routeConfig.stationStops[0] : null);

        public RouteStationStop NextStation =>
            (routeConfig != null && CurrentStopIndex >= 0 && CurrentStopIndex < routeConfig.stationStops.Count)
                ? routeConfig.stationStops[CurrentStopIndex]
                : null;

        public void Initialize(RouteConfig cfg, TrainMovementController mv, IEnumerable<RailwaySignalController> signals)
        {
            routeConfig = cfg;
            movementController = mv;
            routeSignals.Clear();
            if (signals != null) routeSignals.AddRange(signals);
            routeSignals.Sort((a, b) => a.splineDistanceMeters.CompareTo(b.splineDistanceMeters));

            CurrentStopIndex = (cfg != null && cfg.stationStops.Count > 1) ? 1 : 0;
            TotalRouteLengthMeters = cfg != null && cfg.totalLengthMeters > 1f
                ? cfg.totalLengthMeters
                : (mv != null ? mv.TotalRouteLength : 1000f);

            UpdateProgress();
        }

        public void AdvanceToNextStop()
        {
            if (routeConfig != null && CurrentStopIndex < routeConfig.stationStops.Count)
                CurrentStopIndex++;
        }

        public void UpdateProgress()
        {
            if (movementController == null) return;

            CurrentDistanceMeters = movementController.LeadDistanceMeters;
            if (TotalRouteLengthMeters > 1f)
                Progress01 = Mathf.Clamp01(CurrentDistanceMeters / TotalRouteLengthMeters);

            float splineLimit = movementController.CurrentSpeedLimitKmh;
            CurrentPermittedSpeedKmh = routeConfig != null
                ? routeConfig.GetSpeedLimitAtDistance(CurrentDistanceMeters, splineLimit)
                : splineLimit;

            RouteStationStop next = NextStation;
            DistanceToNextStationMeters = next != null ? next.stopDistanceMeters - CurrentDistanceMeters : 0f;

            NextSignal = null;
            DistanceToNextSignalMeters = 0f;
            for (int i = 0; i < routeSignals.Count; i++)
            {
                var s = routeSignals[i];
                if (s == null) continue;
                if (s.splineDistanceMeters >= CurrentDistanceMeters - 2f)
                {
                    NextSignal = s;
                    DistanceToNextSignalMeters = Mathf.Max(0f, s.splineDistanceMeters - CurrentDistanceMeters);
                    break;
                }
            }
        }
    }
}
