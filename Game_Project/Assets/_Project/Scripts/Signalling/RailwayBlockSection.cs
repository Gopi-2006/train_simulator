using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Track;
using IndianRailSim.Train;

namespace IndianRailSim.Signalling
{
    /// <summary>
    /// Represents a protected railway block section spanning TrackSpline segments / route range.
    /// Supports block reservation, full-train (head-to-tail) clearance, and junction conflict prevention.
    /// </summary>
    public class RailwayBlockSection : MonoBehaviour
    {
        [Header("Block Configuration")]
        public string blockId = "BLK_01";
        public List<TrackSpline> splines = new List<TrackSpline>();
        public float blockStartDistanceMeters = -1f;
        public float blockEndDistanceMeters = -1f;

        [Header("Optional Junction Guard")]
        public TrackJunction guardedJunction;
        public TurnoutDirection requiredDirection = TurnoutDirection.Main;

        public TrainController OccupyingTrain { get; private set; }
        public TrainController ReservedByTrain { get; private set; }
        public bool IsOccupied => OccupyingTrain != null;
        public bool IsReserved => ReservedByTrain != null;

        public bool IsJunctionAligned()
        {
            if (guardedJunction == null) return true;
            return guardedJunction.activeRoute == requiredDirection;
        }

        public bool CanTrainEnter(TrainController requester)
        {
            if (!IsJunctionAligned()) return false;
            if (ReservedByTrain != null && ReservedByTrain != requester) return false;
            if (OccupyingTrain == null) return true;
            return OccupyingTrain == requester;
        }

        public bool TryReserveBlock(TrainController requester)
        {
            if (requester == null) return false;
            if (OccupyingTrain != null && OccupyingTrain != requester) return false;
            if (ReservedByTrain != null && ReservedByTrain != requester) return false;
            ReservedByTrain = requester;
            return true;
        }

        public void ReleaseReservation(TrainController requester)
        {
            if (ReservedByTrain == requester)
                ReservedByTrain = null;
        }

        public bool TryEnterBlock(TrainController train)
        {
            if (train == null || !CanTrainEnter(train)) return false;
            OccupyingTrain = train;
            if (ReservedByTrain == train) ReservedByTrain = null;
            return true;
        }

        public void ExitBlock(TrainController train)
        {
            if (OccupyingTrain == train)
                OccupyingTrain = null;
            if (ReservedByTrain == train)
                ReservedByTrain = null;
        }

        public void ForceClear()
        {
            OccupyingTrain = null;
            ReservedByTrain = null;
        }

        /// <summary>
        /// Evaluates full-train occupancy (head to tail) so a block is only released after the entire train clears it.
        /// </summary>
        public void EvaluateFullTrainOccupancy(IReadOnlyList<TrainController> trains)
        {
            if (trains == null) return;

            // Keep existing occupant only if still overlapping
            if (OccupyingTrain != null && !IsTrainOverlappingBlock(OccupyingTrain))
                OccupyingTrain = null;

            if (OccupyingTrain == null)
            {
                for (int i = 0; i < trains.Count; i++)
                {
                    TrainController tc = trains[i];
                    if (tc == null) continue;
                    if (IsTrainOverlappingBlock(tc))
                    {
                        OccupyingTrain = tc;
                        if (ReservedByTrain == tc) ReservedByTrain = null;
                        break;
                    }
                }
            }
        }

        public bool IsTrainOverlappingBlock(TrainController train)
        {
            if (train == null || train.movementController == null) return false;

            if (blockStartDistanceMeters >= 0f && blockEndDistanceMeters > blockStartDistanceMeters)
            {
                float head = train.movementController.LeadDistanceMeters;
                float len = train.couplingController != null ? train.couplingController.TotalLengthMeters : 180f;
                float tail = head - len;
                return head >= blockStartDistanceMeters && tail <= blockEndDistanceMeters;
            }

            TrackSpline leadSpline = train.movementController.CurrentLeadSpline;
            return leadSpline != null && splines.Contains(leadSpline);
        }

        public void EvaluateTrainOccupancy(TrainController train)
        {
            if (train == null || train.movementController == null) return;
            bool inside = IsTrainOverlappingBlock(train);
            if (inside && OccupyingTrain == null)
                OccupyingTrain = train;
            else if (!inside && OccupyingTrain == train)
                OccupyingTrain = null;
        }
    }
}
