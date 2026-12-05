using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Train;
using IndianRailSim.Audio;

namespace IndianRailSim.Station
{
    /// <summary>
    /// Coordinates an Indian railway station: platforms, platform occupancy/assignment,
    /// night/day illumination, and train proximity detection for station audio.
    /// </summary>
    public class RailwayStationController : MonoBehaviour
    {
        [Header("Station Metadata")]
        public string stationName = "BENGALURU CANT.";
        public string stationCode = "BNC";
        public float stationZoneStartMeters = 80f;
        public float stationZoneEndMeters = 520f;

        [Header("References")]
        public List<RailwayPlatform> platforms = new List<RailwayPlatform>();
        public List<Light> stationLights = new List<Light>();
        public TrainController trackedTrain;
        public TrainAudioController trainAudio;

        private readonly Dictionary<int, TrainController> _occupiedPlatforms = new Dictionary<int, TrainController>();

        public bool NightLightsEnabled { get; private set; }
        public bool TrainInStationZone { get; private set; }

        private void Update()
        {
            if (trackedTrain != null && trackedTrain.movementController != null)
            {
                UpdateTrainProximity(trackedTrain.movementController.LeadDistanceMeters, trainAudio);
            }
        }

        public bool IsPlatformOccupied(int platformNumber)
        {
            return _occupiedPlatforms.TryGetValue(platformNumber, out var t) && t != null;
        }

        public bool TryAssignPlatform(TrainController train, int preferredPlatform, out int assignedPlatform)
        {
            assignedPlatform = -1;
            if (train == null) return false;

            // Already assigned to this train
            foreach (var kv in _occupiedPlatforms)
            {
                if (kv.Value == train)
                {
                    assignedPlatform = kv.Key;
                    return true;
                }
            }

            if (preferredPlatform > 0 && !IsPlatformOccupied(preferredPlatform))
            {
                _occupiedPlatforms[preferredPlatform] = train;
                assignedPlatform = preferredPlatform;
                return true;
            }

            foreach (var pf in platforms)
            {
                if (pf == null) continue;
                if (!IsPlatformOccupied(pf.platformNumber))
                {
                    _occupiedPlatforms[pf.platformNumber] = train;
                    assignedPlatform = pf.platformNumber;
                    return true;
                }
            }

            // Fallback if no platforms list populated
            if (platforms.Count == 0 && !IsPlatformOccupied(1))
            {
                _occupiedPlatforms[1] = train;
                assignedPlatform = 1;
                return true;
            }

            return false;
        }

        public void ReleasePlatform(TrainController train)
        {
            if (train == null) return;
            int found = -1;
            foreach (var kv in _occupiedPlatforms)
            {
                if (kv.Value == train) { found = kv.Key; break; }
            }
            if (found >= 0) _occupiedPlatforms.Remove(found);
        }

        public void SetNightLighting(bool enabled, float intensityMultiplier = 1f)
        {
            NightLightsEnabled = enabled;
            foreach (Light l in stationLights)
            {
                if (l == null) continue;
                l.enabled = enabled;
                if (enabled) l.intensity = 4.0f * intensityMultiplier;
            }

            foreach (RailwayPlatform pf in platforms)
            {
                if (pf == null) continue;
                foreach (Light l in pf.platformLights)
                {
                    if (l == null) continue;
                    l.enabled = enabled;
                    if (enabled) l.intensity = 3.5f * intensityMultiplier;
                }
            }
        }

        public void UpdateTrainProximity(float leadDistanceMeters, TrainAudioController audioCtrl)
        {
            bool inside = leadDistanceMeters >= stationZoneStartMeters && leadDistanceMeters <= stationZoneEndMeters;
            TrainInStationZone = inside;
            if (audioCtrl != null)
                audioCtrl.SetStationProximity(inside);
        }
    }
}
