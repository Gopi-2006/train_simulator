using System;
using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Core
{
    [Serializable]
    public class FormationVehicleEntry
    {
        public VehicleConfig vehicleConfig;
        public bool isReversed;
        public string unitNumberOverride;
    }

    [CreateAssetMenu(fileName = "TrainFormationConfig", menuName = "IndianRailSim/Train Formation Config")]
    public class TrainFormationConfig : ScriptableObject
    {
        [Header("Selection Menu Metadata")]
        public string trainId = "WAP7_EXPRESS";
        public string formationName = "WAP-7 + 8 LHB Coaches";
        public TrainFormationType formationType = TrainFormationType.SingleLocoCoaches;
        public string powerTypeLabel = "25kV AC Electric";
        public float maxSpeedKmh = 130f;
        public TrainDifficulty difficulty = TrainDifficulty.Medium;
        public GameObject previewModel;

        [Header("Consist Layout")]
        public float couplerGapMeters = 0.15f;
        public List<FormationVehicleEntry> vehicles = new List<FormationVehicleEntry>();

        public int CoachCount => vehicles != null ? vehicles.Count : 0;
    }
}
