using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Signalling;
using IndianRailSim.Route;

namespace IndianRailSim.AI
{
    public enum AIDriverState
    {
        WaitingDeparture = 0,
        Cruising = 1,
        BrakingForSignal = 2,
        BrakingForTraffic = 3,
        ApproachingStation = 4,
        StoppedAtStation = 5,
        Reversing = 6,
        EmergencyStopped = 7,
        Cancelled = 8
    }

    /// <summary>
    /// AI train driving brain: respects speed limits, stops at red signals, maintains safe distance
    /// from trains ahead, stops accurately at station platforms, and enforces emergency safety braking.
    /// </summary>
    public class AITrainDriver : MonoBehaviour
    {
        [Header("Safety & Performance Parameters")]
        public float aiDecisionIntervalSeconds = 0.10f;
        public float safeFollowingDistanceMeters = 140f;
        public float emergencyDistanceMeters = 45f;
        public float signalStopBufferMeters = 18f;

        public AIDriverState State { get; private set; } = AIDriverState.WaitingDeparture;
        public bool DepartureAuthorized { get; set; }
        public float TargetStopDistanceMeters { get; private set; } = -1f;
        public float TargetDwellDurationSeconds { get; private set; }
        public float DwellRemainingSeconds { get; private set; }

        private float _decisionTimer;
        private bool _stationDwellStarted;

        public void SetStationStopTarget(float stopDistMeters, float dwellSeconds)
        {
            TargetStopDistanceMeters = stopDistMeters;
            TargetDwellDurationSeconds = dwellSeconds;
            DwellRemainingSeconds = 0f;
            _stationDwellStarted = false;
        }

        public void ClearStationStopTarget()
        {
            TargetStopDistanceMeters = -1f;
            TargetDwellDurationSeconds = 0f;
            DwellRemainingSeconds = 0f;
            _stationDwellStarted = false;
        }

        public void CancelService()
        {
            State = AIDriverState.Cancelled;
            DepartureAuthorized = false;
        }

        public void StepDriver(
            float dt,
            AITrainMovementController movement,
            float permittedSpeedKmh,
            RailwaySignalController nextSignal,
            float distToNextSignal,
            float distanceToTrainAhead,
            bool reverseRequested)
        {
            if (movement == null || movement.trainController == null) return;
            if (State == AIDriverState.Cancelled)
            {
                movement.ApplyThrottleAndBrake(0, 1f, false);
                return;
            }

            _decisionTimer += dt;
            if (_decisionTimer + 0.0001f < aiDecisionIntervalSeconds && State != AIDriverState.EmergencyStopped)
                return;
            _decisionTimer = 0f;

            float absSpeed = Mathf.Abs(movement.SpeedKmh);
            float leadDist = movement.LeadDistanceMeters;

            // 1. Reverse shunting mode
            if (reverseRequested)
            {
                if (absSpeed < 1f && movement.trainController.reverser != ReverserState.Reverse)
                    movement.SetReverseMode(true);
                State = AIDriverState.Reversing;
                movement.ApplyThrottleAndBrake(3, 0f, false);
                return;
            }
            else if (absSpeed < 1f && movement.trainController.reverser == ReverserState.Reverse)
            {
                movement.SetReverseMode(false);
            }

            // 2. Waiting for departure authorization
            if (!DepartureAuthorized && absSpeed < 0.5f)
            {
                State = AIDriverState.WaitingDeparture;
                movement.ApplyThrottleAndBrake(0, 0.8f, false);
                return;
            }

            // 3. Emergency safety violation check (too close to train ahead or passed red signal)
            if (distanceToTrainAhead > 0f && distanceToTrainAhead < emergencyDistanceMeters)
            {
                State = AIDriverState.EmergencyStopped;
                movement.ApplyThrottleAndBrake(0, 1f, true);
                return;
            }

            // 4. Safe following distance behind train ahead
            if (distanceToTrainAhead > 0f && distanceToTrainAhead < safeFollowingDistanceMeters)
            {
                State = AIDriverState.BrakingForTraffic;
                float ratio = 1f - Mathf.Clamp01((distanceToTrainAhead - emergencyDistanceMeters) / (safeFollowingDistanceMeters - emergencyDistanceMeters));
                movement.ApplyThrottleAndBrake(0, Mathf.Clamp(0.4f + ratio * 0.6f, 0.35f, 1f), false);
                return;
            }

            // 5. Red / Yellow Signal compliance
            if (nextSignal != null)
            {
                if (nextSignal.CurrentAspect == SignalAspect.Red && distToNextSignal < 220f)
                {
                    State = AIDriverState.BrakingForSignal;
                    if (distToNextSignal <= signalStopBufferMeters)
                    {
                        movement.ApplyThrottleAndBrake(0, 1f, absSpeed > 15f);
                        return;
                    }
                    float reqBrake = Mathf.Clamp01((absSpeed * absSpeed) / (2f * 3.6f * 3.6f * 0.6f * Mathf.Max(5f, distToNextSignal - signalStopBufferMeters)));
                    movement.ApplyThrottleAndBrake(0, Mathf.Max(0.35f, reqBrake), false);
                    return;
                }
                if (nextSignal.CurrentAspect == SignalAspect.Yellow)
                    permittedSpeedKmh = Mathf.Min(permittedSpeedKmh, 45f);
                else if (nextSignal.CurrentAspect == SignalAspect.DoubleYellow)
                    permittedSpeedKmh = Mathf.Min(permittedSpeedKmh, 75f);
            }

            // 6. Station Stop Target
            if (TargetStopDistanceMeters > 0f)
            {
                float rem = TargetStopDistanceMeters - leadDist;
                if (Mathf.Abs(rem) <= 15f && absSpeed <= 0.3f)
                {
                    if (!_stationDwellStarted)
                    {
                        _stationDwellStarted = true;
                        DwellRemainingSeconds = TargetDwellDurationSeconds;
                    }
                    State = AIDriverState.StoppedAtStation;
                    DwellRemainingSeconds = Mathf.Max(0f, DwellRemainingSeconds - aiDecisionIntervalSeconds);
                    if (DwellRemainingSeconds <= 0f && DepartureAuthorized)
                    {
                        ClearStationStopTarget();
                    }
                    else
                    {
                        movement.ApplyThrottleAndBrake(0, 0.7f, false);
                        return;
                    }
                }
                if (rem <= 220f && rem > -15f)
                {
                    State = AIDriverState.ApproachingStation;
                    float stopBrake = movement.trainController.movementController.ComputeAutoStopBrake01(movement.trainController.SpeedMs, 0.65f);
                    if (stopBrake > 0.05f)
                    {
                        movement.ApplyThrottleAndBrake(0, stopBrake, false);
                        return;
                    }
                }
            }

            // 7. Normal Cruising under Permitted Speed
            State = AIDriverState.Cruising;
            if (absSpeed > permittedSpeedKmh - 2f)
                movement.ApplyThrottleAndBrake(0, absSpeed > permittedSpeedKmh + 2f ? 0.4f : 0f, false);
            else if (absSpeed < permittedSpeedKmh - 12f)
                movement.ApplyThrottleAndBrake(6, 0f, false);
            else
                movement.ApplyThrottleAndBrake(3, 0f, false);
        }
    }
}
