using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Train;
using IndianRailSim.Signalling;
using IndianRailSim.Audio;

namespace IndianRailSim.AI
{
    public enum AIServiceType
    {
        Express = 0,
        Passenger = 1,
        Freight = 2,
        MEMU = 3,
        DEMU = 4,
        VandeBharat = 5
    }

    /// <summary>
    /// Central AI train controller combining TrainController, AITrainMovementController,
    /// AITrainDriver, schedule metadata, and reused TrainAudioController.
    /// </summary>
    public class AITrainController : MonoBehaviour
    {
        [Header("Schedule & Identity")]
        public string trainNumber = "12007";
        public string trainName = "Shatabdi Express";
        public AIServiceType serviceType = AIServiceType.Express;
        public int priority = 1;
        public int assignedPlatform = 1;
        public float delayMinutes;
        public bool isCancelled;
        public bool reverseModeRequested;

        [Header("Subsystems")]
        public TrainController trainController;
        public AITrainMovementController aiMovement;
        public AITrainDriver aiDriver;
        public TrainAudioController audioController;

        public string NextStationCode { get; set; } = "BYPL";
        public RailwaySignalController CurrentAheadSignal { get; set; }
        public float DistanceToAheadSignal { get; set; }
        public float DistanceToTrainAhead { get; set; } = -1f;
        public float PermittedSpeedKmh { get; set; } = 100f;

        private void Awake()
        {
            CacheSubsystems();
        }

        public void CacheSubsystems()
        {
            if (!trainController) trainController = GetComponent<TrainController>();
            if (!aiMovement) aiMovement = GetComponent<AITrainMovementController>() ?? gameObject.AddComponent<AITrainMovementController>();
            if (!aiDriver) aiDriver = GetComponent<AITrainDriver>() ?? gameObject.AddComponent<AITrainDriver>();
            if (!audioController) audioController = GetComponent<TrainAudioController>();
            if (aiMovement != null) aiMovement.trainController = trainController;
        }

        public void StepAI(float dt)
        {
            if (trainController == null || aiDriver == null || aiMovement == null) return;
            if (isCancelled)
            {
                aiDriver.CancelService();
                return;
            }

            aiDriver.StepDriver(
                dt,
                aiMovement,
                PermittedSpeedKmh,
                CurrentAheadSignal,
                DistanceToAheadSignal,
                DistanceToTrainAhead,
                reverseModeRequested
            );

            trainController.StepSimulation(dt);
        }

        public void SoundHornWarning()
        {
            if (audioController != null) audioController.PlayHorn();
        }
    }
}
