using UnityEngine;

namespace IndianRailSim.Core
{
    [CreateAssetMenu(fileName = "VehicleConfig", menuName = "IndianRailSim/Vehicle Config")]
    public class VehicleConfig : ScriptableObject
    {
        [Header("Identification")]
        public string vehicleId = "WAP7_01";
        public string displayName = "WAP-7 Electric Locomotive";
        public VehicleRole role = VehicleRole.Locomotive;
        public CoachVariantType coachVariant = CoachVariantType.None;
        public TractionType tractionType = TractionType.Electric25kV;

        [Header("Physical Dimensions & Mass")]
        [Tooltip("Coupler-to-coupler length in metres")]
        public float lengthMeters = 20.56f;
        [Tooltip("Vehicle mass in metric tons")]
        public float massTons = 123f;
        [Tooltip("Wheel radius in metres (e.g. 0.546m for WAP-7, 0.4575m for LHB)")]
        public float wheelRadiusMeters = 0.546f;

        [Header("Propulsion & Performance (Powered Vehicles)")]
        [Tooltip("Continuous power output in kilowatts (e.g. 4500 kW for WAP-7)")]
        public float maxPowerKw = 4500f;
        [Tooltip("Starting tractive effort in kilonewtons")]
        public float maxTractiveEffortKn = 322f;
        public float maxSpeedKmh = 140f;
        [Range(0.2f, 2.0f)] public float accelerationScale = 1.0f;

        [Header("Brake & Electrical Configuration")]
        public float maxBrakeForcePerTonKn = 1.15f;
        public float locoIndependentBrakeKn = 165f;
        public bool requiresElectrification = true;
        public string audioProfileId = "Electric_25kV";

        [Header("Capabilities")]
        public bool hasPantograph = true;
        public bool hasHeadlights = true;
        public bool hasDoors = true;

        [Header("Prefab & Model Status")]
        public GameObject prefab;
        public bool hasDedicated3DModel = true;
    }
}
