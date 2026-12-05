using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Track;
using IndianRailSim.Train;

namespace IndianRailSim.AI
{
    /// <summary>
    /// Controls AI train route traversal, junction selection, forward/reverse direction,
    /// and target-distance stopping using the existing TrainController & TrainMovementController.
    /// </summary>
    public class AITrainMovementController : MonoBehaviour
    {
        public TrainController trainController;
        public bool useSimplifiedDistantUpdate;

        public float LeadDistanceMeters =>
            trainController != null && trainController.movementController != null
                ? trainController.movementController.LeadDistanceMeters
                : 0f;

        public float SpeedKmh => trainController != null ? trainController.SpeedKmh : 0f;

        public void InitializeRoute(TrackSpline startSpline, float initialLeadDistance)
        {
            if (trainController == null) trainController = GetComponent<TrainController>();
            if (trainController == null || trainController.movementController == null) return;

            trainController.CacheComponents();
            trainController.movementController.SetTrackRoute(startSpline, initialLeadDistance);
            trainController.movementController.PlaceVehiclesOnSplineRoute(trainController.couplingController.Vehicles);
        }

        public void SelectJunctionBranch(TrackJunction junction, TurnoutDirection direction)
        {
            if (trainController == null || trainController.movementController == null) return;
            trainController.movementController.SetJunctionRoute(junction, direction);
        }

        public void SetReverseMode(bool reverse)
        {
            if (trainController == null) return;
            trainController.SetReverser(reverse ? ReverserState.Reverse : ReverserState.Forward);
        }

        public void ApplyThrottleAndBrake(int notch, float brake01, bool emergency)
        {
            if (trainController == null) return;
            if (emergency)
            {
                trainController.TriggerEmergencyBrake();
                return;
            }
            if (trainController.brakeController != null && trainController.brakeController.EmergencyBrakeActive && brake01 < 0.9f)
                trainController.ReleaseEmergencyBrake();

            trainController.SetThrottleNotch(notch);
            trainController.SetBrake(brake01);
        }
    }
}
