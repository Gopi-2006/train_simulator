using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Train;
using IndianRailSim.Signalling;
using IndianRailSim.Gameplay;

namespace IndianRailSim.AI
{
    /// <summary>
    /// Central coordinator for simultaneous Player + AI train operations:
    /// updates block/signal safety, computes ahead-train following distances,
    /// manages timetable departures/cancellations, and feeds RailwayTrafficUI.
    /// </summary>
    public class RailwayTrafficManager : MonoBehaviour
    {
        [Header("Traffic Settings")]
        public float trafficUpdateIntervalSeconds = 0.05f;
        public TrainController playerTrain;
        public RailwayDispatchController dispatchController;
        public RailwayTimetableController timetableController;

        [Header("Active Fleet")]
        public List<AITrainController> aiTrains = new List<AITrainController>();
        private readonly Dictionary<AITrainController, RailwayTrainSchedule> _schedules = new Dictionary<AITrainController, RailwayTrainSchedule>();
        private readonly List<TrainController> _allTrainControllers = new List<TrainController>();

        private float _timer;

        public IReadOnlyList<TrainController> AllTrains => _allTrainControllers;
        public bool IsPaused { get; set; }

        private void Awake()
        {
            if (!dispatchController) dispatchController = GetComponent<RailwayDispatchController>() ?? gameObject.AddComponent<RailwayDispatchController>();
            RebuildAllTrainsList();
        }

        private void Update()
        {
            if (IsPaused || Time.timeScale <= 0.001f) return;
            _timer += Time.deltaTime;
            if (_timer < trafficUpdateIntervalSeconds) return;
            float dt = _timer;
            _timer = 0f;
            StepTraffic(dt);
        }

        public void RegisterPlayerTrain(TrainController player)
        {
            playerTrain = player;
            RebuildAllTrainsList();
        }

        public void RegisterAITrain(AITrainController ai, RailwayTrainSchedule schedule)
        {
            if (ai == null || aiTrains.Contains(ai)) return;
            aiTrains.Add(ai);
            if (schedule != null) _schedules[ai] = schedule;
            RebuildAllTrainsList();
        }

        public void CancelAITrain(string trainNumber)
        {
            foreach (var ai in aiTrains)
            {
                if (ai != null && ai.trainNumber == trainNumber)
                {
                    ai.isCancelled = true;
                    ai.aiDriver?.CancelService();
                }
            }
        }

        private void RebuildAllTrainsList()
        {
            _allTrainControllers.Clear();
            if (playerTrain != null) _allTrainControllers.Add(playerTrain);
            foreach (var ai in aiTrains)
            {
                if (ai != null && ai.trainController != null)
                    _allTrainControllers.Add(ai.trainController);
            }
        }

        public void StepTraffic(float dt)
        {
            if (IsPaused) return;
            RebuildAllTrainsList();
            if (dispatchController != null)
                dispatchController.EvaluateAllBlocksAndSignals(_allTrainControllers);

            float simMin = timetableController != null ? timetableController.ElapsedSimMinutes : 0f;

            for (int i = 0; i < aiTrains.Count; i++)
            {
                var ai = aiTrains[i];
                if (ai == null || ai.trainController == null || ai.trainController.movementController == null) continue;

                // Check departure authorization if waiting
                if (_schedules.TryGetValue(ai, out var sched) && !ai.aiDriver.DepartureAuthorized && !ai.isCancelled)
                {
                    dispatchController?.AuthorizeDeparture(ai, null, simMin, sched.scheduledDepartureMinutes);
                }

                // Compute distance to nearest train ahead on route
                float myDist = ai.aiMovement.LeadDistanceMeters;
                float nearestAheadGap = -1f;
                for (int j = 0; j < _allTrainControllers.Count; j++)
                {
                    var other = _allTrainControllers[j];
                    if (other == null || other == ai.trainController || other.movementController == null) continue;
                    float otherDist = other.movementController.LeadDistanceMeters;
                    float otherLen = other.couplingController != null ? other.couplingController.TotalLengthMeters : 180f;
                    float otherTail = otherDist - otherLen;
                    if (otherDist > myDist)
                    {
                        float gap = otherTail - myDist;
                        if (nearestAheadGap < 0f || gap < nearestAheadGap)
                            nearestAheadGap = Mathf.Max(0f, gap);
                    }
                }
                ai.DistanceToTrainAhead = nearestAheadGap;

                // Find next signal ahead
                RailwaySignalController aheadSig = null;
                float aheadSigDist = 0f;
                if (dispatchController != null)
                {
                    float best = float.MaxValue;
                    foreach (var s in dispatchController.signals)
                    {
                        if (s == null) continue;
                        if (s.splineDistanceMeters >= myDist - 1f && s.splineDistanceMeters < best)
                        {
                            best = s.splineDistanceMeters;
                            aheadSig = s;
                            aheadSigDist = s.splineDistanceMeters - myDist;
                        }
                    }
                }
                ai.CurrentAheadSignal = aheadSig;
                ai.DistanceToAheadSignal = aheadSigDist;

                ai.StepAI(dt);
            }
        }
    }
}
