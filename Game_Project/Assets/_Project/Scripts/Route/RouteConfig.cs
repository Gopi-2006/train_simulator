using System;
using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.OHE;

namespace IndianRailSim.Route
{
    [Serializable]
    public class RouteStationStop
    {
        public string stationName = "Station";
        public string stationCode = "STN";
        public int platformNumber = 1;
        [Tooltip("+1 = Right side of track, -1 = Left side of track")]
        public float platformSide = 1f;
        public float stopDistanceMeters = 350f;
        public float stopToleranceMeters = 18f;
        public float dwellTimeSeconds = 8f;
        public float scheduledArrivalMinutes = 0f;
        public float scheduledDepartureMinutes = 1f;
    }

    [Serializable]
    public class RouteSpeedZone
    {
        public string zoneName = "Main Line";
        public float startDistanceMeters = 0f;
        public float endDistanceMeters = 1000f;
        public float speedLimitKmh = 110f;
    }

    [Serializable]
    public class RouteScoringSettings
    {
        public int baseScore = 1000;
        public int maxStopAccuracyBonus = 200;
        public int overspeedPenalty = 50;
        public int redSignalPenalty = 250;
        public int emergencyBrakePenalty = 40;
        public int delayPenaltyPerMinute = 15;
    }

    /// <summary>
    /// Modular ScriptableObject defining an Indian Railway route: stations, speed restrictions,
    /// OHE zones, spline names, and mission scoring rules.
    /// </summary>
    [CreateAssetMenu(fileName = "RouteConfig", menuName = "IndianRailSim/Route Config")]
    public class RouteConfig : ScriptableObject
    {
        [Header("Route Metadata")]
        public string routeId = "ROUTE_01";
        public string routeName = "Bengaluru Cant. - Krishnarajapuram";
        public string startingStation = "Bengaluru Cant. (BNC)";
        public string destinationStation = "Krishnarajapuram (KJM)";
        public float totalLengthMeters = 1848.5f;
        public float initialSpawnLeadMeters = 240f;

        [Header("Connected Splines & Stations")]
        public List<string> connectedSplineNames = new List<string>();
        public List<RouteStationStop> stationStops = new List<RouteStationStop>();

        [Header("Speed Restrictions & OHE")]
        public List<RouteSpeedZone> speedRestrictions = new List<RouteSpeedZone>();
        public List<OHESectionZone> oheSections = new List<OHESectionZone>();

        [Header("Scoring")]
        public RouteScoringSettings scoring = new RouteScoringSettings();

        public float GetSpeedLimitAtDistance(float distanceMeters, float fallbackSplineLimitKmh)
        {
            float limit = fallbackSplineLimitKmh > 0f ? fallbackSplineLimitKmh : 110f;
            for (int i = 0; i < speedRestrictions.Count; i++)
            {
                var z = speedRestrictions[i];
                if (distanceMeters >= z.startDistanceMeters && distanceMeters <= z.endDistanceMeters)
                    limit = Mathf.Min(limit, z.speedLimitKmh);
            }
            return limit;
        }
    }
}
