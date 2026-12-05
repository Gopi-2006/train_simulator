using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Route;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Signalling;
using IndianRailSim.OHE;

namespace IndianRailSim.Gameplay
{
    /// <summary>
    /// Top-level mission manager: connects selected TrainFormationConfig and RouteConfig,
    /// spawns/places train at the starting station, and drives RailwayJourneyController.
    /// </summary>
    public class RailwayMissionManager : MonoBehaviour
    {
        [Header("Active Mission Configuration")]
        public RouteConfig activeRoute;
        public TrainFormationConfig selectedFormation;

        [Header("Scene References")]
        public TrainController trainController;
        public RailwayJourneyController journeyController;
        public TrackSpline startingSpline;
        public List<RailwaySignalController> routeSignals = new List<RailwaySignalController>();
        public OHESectionController oheSectionController;

        public bool MissionActive => journeyController != null && journeyController.State != JourneyState.NotStarted;

        private void Start()
        {
            if (activeRoute != null && trainController != null && journeyController != null &&
                journeyController.State == JourneyState.NotStarted)
            {
                StartMission(activeRoute, selectedFormation);
            }
        }

        private void Update()
        {
            if (journeyController != null && journeyController.State != JourneyState.NotStarted &&
                journeyController.State != JourneyState.Completed)
            {
                journeyController.StepJourney(Time.deltaTime);
            }
        }

        public void StartMission(RouteConfig route, TrainFormationConfig formation = null)
        {
            activeRoute = route;
            if (formation != null) selectedFormation = formation;
            if (activeRoute == null || trainController == null) return;

            trainController.CacheComponents();
            if (selectedFormation != null && trainController.formationController != null)
            {
                trainController.formationConfig = selectedFormation;
                trainController.formationController.BuildFromFormationConfig(selectedFormation);
            }
            else if (trainController.formationController != null)
            {
                trainController.formationController.InitializeFormation();
            }

            if (oheSectionController != null)
            {
                trainController.oheSectionController = oheSectionController;
                if (activeRoute.oheSections != null && activeRoute.oheSections.Count > 0)
                {
                    oheSectionController.zones.Clear();
                    oheSectionController.zones.AddRange(activeRoute.oheSections);
                }
            }

            if (startingSpline != null && trainController.movementController != null)
            {
                trainController.movementController.SetTrackRoute(startingSpline, activeRoute.initialSpawnLeadMeters);
                trainController.movementController.PlaceVehiclesOnSplineRoute(trainController.couplingController.Vehicles);
            }

            if (journeyController == null)
                journeyController = GetComponent<RailwayJourneyController>() ?? gameObject.AddComponent<RailwayJourneyController>();

            journeyController.BeginJourney(activeRoute, trainController, routeSignals);
        }

        public void StepMission(float dt)
        {
            if (journeyController != null)
                journeyController.StepJourney(dt);
        }
    }
}
