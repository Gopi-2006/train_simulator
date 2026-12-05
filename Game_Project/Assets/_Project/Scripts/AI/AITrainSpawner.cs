using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;
using IndianRailSim.Audio;
using IndianRailSim.OHE;

namespace IndianRailSim.AI
{
    /// <summary>
    /// Spawns AI trains from TrainFormationConfig assets without duplicate train numbers
    /// and binds them to TrackSpline routes, OHE, and RailwayTrafficManager.
    /// </summary>
    public class AITrainSpawner : MonoBehaviour
    {
        private readonly HashSet<string> _spawnedTrainNumbers = new HashSet<string>();

        public AITrainController SpawnAITrain(
            RailwayTrainSchedule schedule,
            TrackSpline startSpline,
            float initialLeadDistance,
            OHESectionController oheCtrl,
            RailwayTrafficManager trafficManager)
        {
            if (schedule == null || schedule.formationConfig == null || startSpline == null)
                return null;

            if (_spawnedTrainNumbers.Contains(schedule.trainNumber))
                return null; // Prevent duplicate AI train spawning

            var go = new GameObject($"AI_Train_{schedule.trainNumber}_{schedule.serviceType}");
            go.AddComponent<TrainPhysicsController>();
            go.AddComponent<TrainMovementController>();
            go.AddComponent<TrainBrakeController>();
            go.AddComponent<TrainWheelController>();
            go.AddComponent<TrainCouplingController>();
            var fm = go.AddComponent<TrainFormationController>();
            go.AddComponent<TrainDoorController>();
            var audio = go.AddComponent<TrainAudioController>();
            audio.EnsureDefaultAudioSources();

            var tc = go.AddComponent<TrainController>();
            tc.formationConfig = schedule.formationConfig;
            tc.oheSectionController = oheCtrl;
            tc.CacheComponents();
            fm.BuildFromFormationConfig(schedule.formationConfig, go.transform);

            var aiMove = go.AddComponent<AITrainMovementController>();
            var aiDriver = go.AddComponent<AITrainDriver>();
            var aiCtrl = go.AddComponent<AITrainController>();
            aiCtrl.trainNumber = schedule.trainNumber;
            aiCtrl.trainName = schedule.serviceName;
            aiCtrl.serviceType = schedule.serviceType;
            aiCtrl.priority = schedule.priority;
            aiCtrl.assignedPlatform = schedule.preferredPlatform;
            aiCtrl.delayMinutes = schedule.initialDelayMinutes;
            aiCtrl.isCancelled = schedule.isCancelled;
            aiCtrl.CacheSubsystems();

            aiMove.InitializeRoute(startSpline, initialLeadDistance);
            if (schedule.firstStopDistanceMeters > 0f)
                aiDriver.SetStationStopTarget(schedule.firstStopDistanceMeters, schedule.dwellTimeSeconds);

            _spawnedTrainNumbers.Add(schedule.trainNumber);
            if (trafficManager != null)
                trafficManager.RegisterAITrain(aiCtrl, schedule);

            return aiCtrl;
        }

        public void ClearRegistry() => _spawnedTrainNumbers.Clear();
    }
}
