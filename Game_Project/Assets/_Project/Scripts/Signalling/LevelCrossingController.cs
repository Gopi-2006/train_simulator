using UnityEngine;
using IndianRailSim.Track;
using IndianRailSim.Train;

namespace IndianRailSim.Signalling
{
    public enum CrossingState
    {
        Open = 0,
        Lowering = 1,
        Closed = 2,
        Raising = 3
    }

    /// <summary>
    /// Automatic Indian Railway level crossing gate controller:
    /// detects approaching train on TrackSpline, activates flashing warning lights & bell,
    /// lowers barriers before arrival, holds while occupied, and raises after clearing.
    /// </summary>
    public class LevelCrossingController : MonoBehaviour
    {
        [Header("Track Trigger Settings")]
        public TrackSpline crossingSpline;
        public float crossingRouteDistanceMeters = 760f;
        public float approachTriggerDistanceMeters = 180f;
        public float clearMarginMeters = 25f;

        [Header("Barrier & Warning References")]
        public Transform leftBarrierArm;
        public Transform rightBarrierArm;
        public GameObject warningLightLeft;
        public GameObject warningLightRight;
        public AudioSource crossingBellAudio;
        public TrainController trackedTrain;

        [Header("Animation")]
        [SerializeField] private float barrierSpeedDegPerSec = 45f;
        [SerializeField] private float openAngleZ = 82f;
        [SerializeField] private float closedAngleZ = 0f;

        public CrossingState State { get; private set; } = CrossingState.Open;
        public float CurrentBarrierAngleZ { get; private set; } = 82f;
        public bool WarningLightsActive { get; private set; }
        public bool BellActive { get; private set; }

        private float _flashTimer;

        private void Awake()
        {
            CurrentBarrierAngleZ = openAngleZ;
            ApplyBarrierAngles();
            SetWarningLights(false);
        }

        private void Update()
        {
            if (trackedTrain == null || trackedTrain.movementController == null || trackedTrain.couplingController == null)
                return;

            float leadDist = trackedTrain.movementController.LeadDistanceMeters;
            float trainLen = trackedTrain.couplingController.TotalLengthMeters;
            StepCrossing(Time.deltaTime, leadDist, trainLen);
        }

        public void StepCrossing(float dt, float trainLeadDistanceMeters, float trainLengthMeters)
        {
            float trainTailDistance = trainLeadDistanceMeters - Mathf.Max(20f, trainLengthMeters);
            bool trainApproachingOrOccupying =
                trainLeadDistanceMeters >= (crossingRouteDistanceMeters - approachTriggerDistanceMeters) &&
                trainTailDistance <= (crossingRouteDistanceMeters + clearMarginMeters);

            if (trainApproachingOrOccupying)
            {
                if (State == CrossingState.Open || State == CrossingState.Raising)
                    State = CrossingState.Lowering;

                WarningLightsActive = true;
                BellActive = true;
                if (crossingBellAudio != null && crossingBellAudio.clip != null && !crossingBellAudio.isPlaying)
                    crossingBellAudio.Play();
            }
            else
            {
                if (State == CrossingState.Closed || State == CrossingState.Lowering)
                    State = CrossingState.Raising;
            }

            if (State == CrossingState.Lowering)
            {
                CurrentBarrierAngleZ = Mathf.MoveTowards(CurrentBarrierAngleZ, closedAngleZ, barrierSpeedDegPerSec * dt);
                if (Mathf.Abs(CurrentBarrierAngleZ - closedAngleZ) < 0.1f)
                    State = CrossingState.Closed;
            }
            else if (State == CrossingState.Raising)
            {
                CurrentBarrierAngleZ = Mathf.MoveTowards(CurrentBarrierAngleZ, openAngleZ, barrierSpeedDegPerSec * dt);
                if (Mathf.Abs(CurrentBarrierAngleZ - openAngleZ) < 0.1f)
                {
                    State = CrossingState.Open;
                    WarningLightsActive = false;
                    BellActive = false;
                    if (crossingBellAudio != null && crossingBellAudio.isPlaying)
                        crossingBellAudio.Stop();
                }
            }

            ApplyBarrierAngles();
            UpdateFlashingLights(dt);
        }

        private void ApplyBarrierAngles()
        {
            if (leftBarrierArm != null)
                leftBarrierArm.localRotation = Quaternion.Euler(0f, 0f, CurrentBarrierAngleZ);
            if (rightBarrierArm != null)
                rightBarrierArm.localRotation = Quaternion.Euler(0f, 0f, -CurrentBarrierAngleZ);
        }

        private void UpdateFlashingLights(float dt)
        {
            if (!WarningLightsActive)
            {
                SetWarningLights(false);
                return;
            }

            _flashTimer += dt * 3.0f;
            bool phase = ((int)_flashTimer % 2) == 0;
            if (warningLightLeft != null) warningLightLeft.SetActive(phase);
            if (warningLightRight != null) warningLightRight.SetActive(!phase);
        }

        private void SetWarningLights(bool active)
        {
            if (warningLightLeft != null) warningLightLeft.SetActive(active);
            if (warningLightRight != null) warningLightRight.SetActive(active);
        }
    }
}
