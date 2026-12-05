using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.UI
{
    [Serializable]
    public class RouteMetadataCard
    {
        public string routeId;
        public string sceneName;
        public string routeAssetResourceOrPath;
        public string displayTitle;
        public string corridorSubtitle;
        public float lengthKm;
        public string stationsSummary;
        public string trackConditions;
        public string defaultWeather;
        public string difficulty;
        public string estimatedJourneyTime;
        public string availableTrainTypes;
    }

    /// <summary>
    /// Provides verified metadata for the two existing playable Indian Railway routes
    /// (Route 01 and Route 02) without inventing unavailable routes.
    /// </summary>
    public static class RouteCatalog
    {
        public static List<RouteMetadataCard> GetAvailableRoutes()
        {
            return new List<RouteMetadataCard>
            {
                new RouteMetadataCard
                {
                    routeId = "ROUTE_01",
                    sceneName = "Route_01_Gameplay",
                    routeAssetResourceOrPath = "Assets/_Project/Data/Routes/Route_01_BNC_KJM.asset",
                    displayTitle = "Route 01 - Bengaluru Cant. to Krishnarajapuram",
                    corridorSubtitle = "Bengaluru Cant. (BNC) -> Baiyappanahalli (BYPL) -> Krishnarajapuram (KJM)",
                    lengthKm = 1.85f,
                    stationsSummary = "Bengaluru Cant. (BNC), Baiyappanahalli (BYPL), Krishnarajapuram (KJM)",
                    trackConditions = "Broad Gauge 1676mm | 25kV AC Electrified | Junction Turnout | 65-80 km/h",
                    defaultWeather = "Clear Day",
                    difficulty = "Standard",
                    estimatedJourneyTime = "5 - 8 min",
                    availableTrainTypes = "Electric Locomotives, Express, Passenger, MEMU, Vande Bharat"
                },
                new RouteMetadataCard
                {
                    routeId = "ROUTE_02_10KM",
                    sceneName = "Route_02_Long_10km",
                    routeAssetResourceOrPath = "Assets/_Project/Data/Routes/Route_02_10km.asset",
                    displayTitle = "Route 02 - 10 km Long Route",
                    corridorSubtitle = "Extended 10 km Streamed Terrain Corridor with Simultaneous AI Traffic",
                    lengthKm = 10.00f,
                    stationsSummary = "Bengaluru Cant. (BNC), Baiyappanahalli (BYPL), Krishnarajapuram (KJM)",
                    trackConditions = "Broad Gauge 1676mm | 25kV AC + Neutral Sections | Gradients & Curves | AI Traffic",
                    defaultWeather = "Clear / Dynamic",
                    difficulty = "Advanced",
                    estimatedJourneyTime = "15 - 22 min",
                    availableTrainTypes = "All Fleet Formations (Electric, Diesel, Express, Passenger, Freight, MEMU/DEMU, Vande Bharat)"
                }
            };
        }
    }
}
