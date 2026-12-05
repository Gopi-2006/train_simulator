using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Train;
using IndianRailSim.Track;
using IndianRailSim.Station;
using IndianRailSim.Signalling;

namespace IndianRailSim.AI
{
    /// <summary>
    /// Manages block reservations, junction conflict prevention, platform assignment,
    /// and departure authorization across all active trains.
    /// </summary>
    public class RailwayDispatchController : MonoBehaviour
    {
        public List<RailwayBlockSection> blockSections = new List<RailwayBlockSection>();
        public List<RailwaySignalController> signals = new List<RailwaySignalController>();
        public List<RailwayStationController> stations = new List<RailwayStationController>();

        private readonly Dictionary<TrackJunction, TrainController> _junctionLocks = new Dictionary<TrackJunction, TrainController>();

        public void EvaluateAllBlocksAndSignals(IReadOnlyList<TrainController> allTrains)
        {
            for (int i = 0; i < blockSections.Count; i++)
            {
                if (blockSections[i] != null)
                    blockSections[i].EvaluateFullTrainOccupancy(allTrains);
            }

            for (int i = 0; i < signals.Count; i++)
            {
                if (signals[i] != null)
                    signals[i].EvaluateSignal();
            }
        }

        public bool TryLockJunction(TrackJunction junction, TrainController train, TurnoutDirection desiredRoute)
        {
            if (junction == null || train == null) return false;
            if (_junctionLocks.TryGetValue(junction, out var owner) && owner != null && owner != train)
                return false;

            _junctionLocks[junction] = train;
            junction.activeRoute = desiredRoute;
            return true;
        }

        public void ReleaseJunction(TrackJunction junction, TrainController train)
        {
            if (junction == null) return;
            if (_junctionLocks.TryGetValue(junction, out var owner) && owner == train)
                _junctionLocks.Remove(junction);
        }

        public bool RequestPlatform(RailwayStationController station, TrainController train, int preferredPf, out int assignedPf)
        {
            assignedPf = -1;
            if (station == null) return false;
            return station.TryAssignPlatform(train, preferredPf, out assignedPf);
        }

        public bool AuthorizeDeparture(AITrainController aiTrain, RailwayBlockSection nextBlock, float currentSimMinutes, float scheduledDepartureMin)
        {
            if (aiTrain == null || aiTrain.isCancelled) return false;
            if (currentSimMinutes < scheduledDepartureMin + aiTrain.delayMinutes) return false;
            if (aiTrain.aiDriver != null && aiTrain.aiDriver.DwellRemainingSeconds > 0.1f) return false;

            if (nextBlock != null && !nextBlock.CanTrainEnter(aiTrain.trainController))
                return false;

            if (nextBlock != null)
                nextBlock.TryReserveBlock(aiTrain.trainController);

            if (aiTrain.aiDriver != null)
                aiTrain.aiDriver.DepartureAuthorized = true;

            return true;
        }
    }
}
