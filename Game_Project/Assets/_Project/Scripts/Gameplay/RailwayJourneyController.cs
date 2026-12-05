using System;
using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Route;
using IndianRailSim.Train;
using IndianRailSim.Signalling;
using IndianRailSim.Save;

namespace IndianRailSim.Gameplay
{
    public enum JourneyState
    {
        NotStarted = 0,
        InProgress = 1,
        StoppedAtStation = 2,
        Completed = 3
    }

    /// <summary>
    /// Coordinates active journey progression, signal/speed compliance, station stop validation,
    /// timetable updates, and mission scoring.
    /// </summary>
    public class RailwayJourneyController : MonoBehaviour
    {
        public RouteProgressTracker progressTracker;
        public StationStopValidator stopValidator;
        public RailwayTimetableController timetable;
        public TrainController trainController;
        public MissionScoringController scoringController;
        public DifficultyLevel difficulty = DifficultyLevel.Normal;

        public JourneyState State { get; private set; } = JourneyState.NotStarted;
        public int OverspeedIncidents { get; private set; }
        public int RedSignalViolations { get; private set; }
        public int EmergencyBrakeCount { get; private set; }
        public bool SignalWarningActive { get; private set; }
        public float DistanceTravelledMeters { get; private set; }
        public MissionResultData LastResult { get; private set; }

        private readonly List<float> _stopErrors = new List<float>();
        private float _startDistanceMeters;
        private int _totalObjectives;
        private bool _wasOverspeed;
        private bool _wasEmergency;
        private RailwaySignalController _lastPassedRedSignal;

        public event Action<MissionResultData> OnJourneyCompleted;

        public void BeginJourney(RouteConfig route, TrainController train, IEnumerable<RailwaySignalController> signals)
        {
            trainController = train;
            if (!progressTracker) progressTracker = GetComponent<RouteProgressTracker>() ?? gameObject.AddComponent<RouteProgressTracker>();
            if (!stopValidator) stopValidator = GetComponent<StationStopValidator>() ?? gameObject.AddComponent<StationStopValidator>();
            if (!timetable) timetable = GetComponent<RailwayTimetableController>() ?? gameObject.AddComponent<RailwayTimetableController>();
            if (!scoringController) scoringController = GetComponent<MissionScoringController>() ?? gameObject.AddComponent<MissionScoringController>();

            scoringController.activeDifficulty = difficulty;
            var diffParams = DifficultyParameters.For(difficulty);
            if (train != null && train.brakeController != null)
                train.brakeController.DifficultyBrakeAssistMultiplier = diffParams.brakeAssistMultiplier;

            progressTracker.Initialize(route, train != null ? train.movementController : null, signals);
            stopValidator.ResetForNextStation();
            timetable.Initialize(route);

            _startDistanceMeters = progressTracker.CurrentDistanceMeters;
            DistanceTravelledMeters = 0f;
            _totalObjectives = route != null && route.stationStops != null ? route.stationStops.Count : 0;

            OverspeedIncidents = 0;
            RedSignalViolations = 0;
            EmergencyBrakeCount = 0;
            _stopErrors.Clear();
            _wasOverspeed = false;
            _wasEmergency = false;
            _lastPassedRedSignal = null;

            State = JourneyState.InProgress;
        }

        public void StepJourney(float dt)
        {
            if (State == JourneyState.NotStarted || State == JourneyState.Completed || trainController == null)
                return;

            timetable.StepClock(dt);
            progressTracker.UpdateProgress();
            DistanceTravelledMeters = Mathf.Max(DistanceTravelledMeters, progressTracker.CurrentDistanceMeters - _startDistanceMeters);

            var diffParams = DifficultyParameters.For(difficulty);

            // 1. Speed compliance check against route + spline limits (scaled by Difficulty)
            float absSpeed = Mathf.Abs(trainController.SpeedKmh);
            bool overspeed = absSpeed > (progressTracker.CurrentPermittedSpeedKmh + diffParams.overspeedToleranceKmh);
            if (overspeed && !_wasOverspeed)
                OverspeedIncidents++;
            _wasOverspeed = overspeed;

            // 2. Emergency brake tracking
            bool emerg = trainController.brakeController != null && trainController.brakeController.EmergencyBrakeActive;
            if (emerg && !_wasEmergency)
                EmergencyBrakeCount++;
            _wasEmergency = emerg;

            // 3. Signal reading & compliance
            var nextSig = progressTracker.NextSignal;
            if (nextSig != null)
            {
                nextSig.EvaluateSignal();
                SignalWarningActive = (nextSig.CurrentAspect == SignalAspect.Red || nextSig.CurrentAspect == SignalAspect.Yellow)
                    && progressTracker.DistanceToNextSignalMeters <= diffParams.signalWarningDistanceMeters;
                if (nextSig.CurrentAspect == SignalAspect.Red &&
                    progressTracker.DistanceToNextSignalMeters < 2.0f &&
                    absSpeed > 2.0f &&
                    _lastPassedRedSignal != nextSig)
                {
                    _lastPassedRedSignal = nextSig;
                    RedSignalViolations++;
                }
            }
            else
            {
                SignalWarningActive = false;
            }

            // 4. Station Stop Validation
            RouteStationStop targetStop = progressTracker.NextStation;
            if (targetStop != null)
            {
                bool validated = stopValidator.EvaluateStop(
                    targetStop,
                    progressTracker.CurrentDistanceMeters,
                    trainController.SpeedKmh,
                    trainController.doorController,
                    dt
                );

                if (stopValidator.IsStoppedWithinZone)
                {
                    State = JourneyState.StoppedAtStation;
                    timetable.RecordArrival(progressTracker.CurrentStopIndex);
                }

                if (validated)
                {
                    _stopErrors.Add(stopValidator.LastStopAccuracyErrorMeters);
                    timetable.RecordDeparture(progressTracker.CurrentStopIndex);
                    progressTracker.AdvanceToNextStop();
                    stopValidator.ResetForNextStation();

                    if (progressTracker.NextStation == null)
                    {
                        CompleteJourney();
                    }
                    else
                    {
                        State = JourneyState.InProgress;
                    }
                }
            }
        }

        public MissionResultData CompleteJourney()
        {
            State = JourneyState.Completed;
            var cfg = progressTracker.routeConfig;
            if (!scoringController) scoringController = GetComponent<MissionScoringController>() ?? gameObject.AddComponent<MissionScoringController>();
            scoringController.activeDifficulty = difficulty;

            float avgErr = 0f;
            if (_stopErrors.Count > 0)
            {
                foreach (float e in _stopErrors) avgErr += e;
                avgErr /= _stopErrors.Count;
            }

            int lastIdx = timetable.Entries.Count - 1;
            float finalDelay = lastIdx >= 0 ? Mathf.Max(0f, timetable.GetCurrentDelayMinutes(lastIdx)) : 0f;

            LastResult = scoringController.CalculateResult(
                true,
                cfg,
                DistanceTravelledMeters,
                finalDelay,
                avgErr,
                OverspeedIncidents,
                RedSignalViolations,
                EmergencyBrakeCount,
                _stopErrors.Count,
                _totalObjectives);

            OnJourneyCompleted?.Invoke(LastResult);
            return LastResult;
        }
    }
}
