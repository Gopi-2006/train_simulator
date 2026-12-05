using System;
using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Core;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Builds and validates the ordered locomotive-to-coach formation (e.g., WAP-7 + 8 LHB coaches),
    /// discovering bogies, wheels, couplers, pantographs, and headlights, and syncing with TrainCouplingController.
    /// </summary>
    public class TrainFormationController : MonoBehaviour
    {
        [Header("Formation Settings")]
        [SerializeField] private Transform trainModelRoot;
        [SerializeField] private float couplerGapMeters = 0.15f;
        [SerializeField] private bool autoDiscoverOnAwake = true;

        [Header("Default WAP-7 + LHB Specs")]
        [SerializeField] private float locoLengthMeters = 20.56f;
        [SerializeField] private float locoMassTons = 123f;
        [SerializeField] private float locoPowerKw = 4500f;
        [SerializeField] private float locoTractiveEffortKn = 322f;
        [SerializeField] private float locoMaxSpeedKmh = 140f;
        [SerializeField] private float locoWheelRadiusMeters = 0.546f;

        [SerializeField] private float coachLengthMeters = 23.54f;
        [SerializeField] private float coachMassTons = 42f;
        [SerializeField] private float coachWheelRadiusMeters = 0.4575f;

        [Header("Ordered Vehicles")]
        [SerializeField] private List<TrainVehicle> orderedVehicles = new List<TrainVehicle>();

        private TrainCouplingController _couplingController;

        public IReadOnlyList<TrainVehicle> OrderedVehicles => orderedVehicles;

        private void Awake()
        {
            _couplingController = GetComponent<TrainCouplingController>();
            if (autoDiscoverOnAwake)
            {
                InitializeFormation();
            }
        }

        /// <summary>
        /// Initializes or refreshes the train formation from trainModelRoot (or existing TrainVehicle children)
        /// and updates TrainCouplingController.
        /// </summary>
        public void InitializeFormation()
        {
            if (_couplingController == null)
                _couplingController = GetComponent<TrainCouplingController>();

            if (orderedVehicles.Count == 0)
            {
                Transform root = trainModelRoot != null ? trainModelRoot : transform;
                DiscoverWAP7Formation(root);

                if (orderedVehicles.Count == 0)
                {
                    var tc = GetComponent<TrainController>();
                    if (tc != null && tc.formationConfig != null)
                        BuildFromFormationConfig(tc.formationConfig, root);
                }
            }

            if (_couplingController != null && orderedVehicles.Count > 0)
            {
                _couplingController.SetVehicles(orderedVehicles, couplerGapMeters);
            }
        }

        /// <summary>
        /// Builds a train formation from a TrainFormationConfig ScriptableObject
        /// (supporting Single, Double-headed, Top-and-Tail, Freight, MEMU, DEMU, and Vande Bharat).
        /// </summary>
        public void BuildFromFormationConfig(TrainFormationConfig config, Transform parentRoot = null)
        {
            if (config == null || config.vehicles == null) return;
            if (_couplingController == null)
                _couplingController = GetComponent<TrainCouplingController>();

            Transform parent = parentRoot != null ? parentRoot : (trainModelRoot != null ? trainModelRoot : transform);

            for (int i = orderedVehicles.Count - 1; i >= 0; i--)
            {
                if (orderedVehicles[i] != null && orderedVehicles[i].transform.parent == parent)
                {
                    if (Application.isPlaying) Destroy(orderedVehicles[i].gameObject);
                    else DestroyImmediate(orderedVehicles[i].gameObject);
                }
            }
            orderedVehicles.Clear();
            couplerGapMeters = config.couplerGapMeters;

            for (int i = 0; i < config.vehicles.Count; i++)
            {
                FormationVehicleEntry entry = config.vehicles[i];
                if (entry == null || entry.vehicleConfig == null) continue;

                GameObject go;
                if (entry.vehicleConfig.prefab != null)
                {
                    go = Instantiate(entry.vehicleConfig.prefab, parent, false);
                    go.name = $"{i + 1:00}_{entry.vehicleConfig.vehicleId}";
                }
                else
                {
                    go = new GameObject($"{i + 1:00}_{entry.vehicleConfig.vehicleId}");
                    go.transform.SetParent(parent, false);
                }

                var tv = go.GetComponent<TrainVehicle>();
                if (tv == null) tv = go.AddComponent<TrainVehicle>();
                tv.config = entry.vehicleConfig;
                tv.isReversed = entry.isReversed;
                tv.unitNumber = !string.IsNullOrEmpty(entry.unitNumberOverride)
                    ? entry.unitNumberOverride
                    : $"{entry.vehicleConfig.vehicleId}_{i + 1:00}";

                PopulateVehicleParts(tv);
                orderedVehicles.Add(tv);
            }

            if (_couplingController != null)
                _couplingController.SetVehicles(orderedVehicles, couplerGapMeters);
        }

        public void SetTrainModelRoot(Transform root)
        {
            trainModelRoot = root;
            orderedVehicles.Clear();
            InitializeFormation();
        }

        private void DiscoverWAP7Formation(Transform root)
        {
            orderedVehicles.Clear();
            if (root == null) return;

            // 1. Check if TrainVehicle components already exist on children
            var existingVehicles = new List<TrainVehicle>();
            for (int i = 0; i < root.childCount; i++)
            {
                var tv = root.GetChild(i).GetComponent<TrainVehicle>();
                if (tv != null) existingVehicles.Add(tv);
            }
            if (existingVehicles.Count > 0)
            {
                orderedVehicles.AddRange(existingVehicles);
                foreach (var tv in orderedVehicles)
                    PopulateVehicleParts(tv);
                return;
            }

            // 2. Group WAP7_* parts under a dedicated WAP7_Locomotive child if not already grouped
            Transform locoRoot = root.Find("WAP7_Locomotive");
            if (locoRoot == null)
            {
                var locoParts = new List<Transform>();
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform child = root.GetChild(i);
                    if (child.gameObject.activeSelf && child.name.StartsWith("WAP7_"))
                        locoParts.Add(child);
                }

                if (locoParts.Count > 0)
                {
                    var locoGo = new GameObject("WAP7_Locomotive");
                    locoGo.transform.SetParent(root, false);
                    locoGo.transform.SetSiblingIndex(0);
                    locoRoot = locoGo.transform;

                    foreach (Transform part in locoParts)
                        part.SetParent(locoRoot, true);
                }
            }

            if (locoRoot != null)
            {
                TrainVehicle locoVehicle = ConfigureVehicle(
                    locoRoot.gameObject,
                    "WAP7_01",
                    "WAP-7 Electric Locomotive",
                    VehicleRole.Locomotive,
                    locoLengthMeters,
                    locoMassTons,
                    locoWheelRadiusMeters,
                    locoPowerKw,
                    locoTractiveEffortKn,
                    locoMaxSpeedKmh
                );
                PopulateVehicleParts(locoVehicle);
                orderedVehicles.Add(locoVehicle);
            }

            // 3. Collect Coach_XX_Root in ascending numerical order
            var coaches = new List<Transform>();
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.gameObject.activeSelf && child.name.StartsWith("Coach_") && child.name.EndsWith("_Root"))
                    coaches.Add(child);
            }

            coaches.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));

            for (int i = 0; i < coaches.Count; i++)
            {
                Transform coach = coaches[i];
                TrainVehicle coachVehicle = ConfigureVehicle(
                    coach.gameObject,
                    $"LHB_{i + 1:00}",
                    $"LHB Coach {i + 1:00}",
                    VehicleRole.PassengerCoach,
                    coachLengthMeters,
                    coachMassTons,
                    coachWheelRadiusMeters,
                    0f,
                    0f,
                    locoMaxSpeedKmh
                );
                PopulateVehicleParts(coachVehicle);
                orderedVehicles.Add(coachVehicle);
            }
        }

        private static TrainVehicle ConfigureVehicle(
            GameObject go,
            string unitNumber,
            string displayName,
            VehicleRole role,
            float lengthMeters,
            float massTons,
            float wheelRadiusMeters,
            float maxPowerKw,
            float maxTeKn,
            float maxSpeedKmh)
        {
            var tv = go.GetComponent<TrainVehicle>();
            if (tv == null) tv = go.AddComponent<TrainVehicle>();
            tv.unitNumber = unitNumber;

            if (tv.config == null)
            {
                var cfg = ScriptableObject.CreateInstance<VehicleConfig>();
                cfg.name = unitNumber + "_RuntimeConfig";
                cfg.vehicleId = unitNumber;
                cfg.displayName = displayName;
                cfg.role = role;
                cfg.lengthMeters = lengthMeters;
                cfg.massTons = massTons;
                cfg.wheelRadiusMeters = wheelRadiusMeters;
                cfg.maxPowerKw = maxPowerKw;
                cfg.maxTractiveEffortKn = maxTeKn;
                cfg.maxSpeedKmh = maxSpeedKmh;
                cfg.hasPantograph = role == VehicleRole.Locomotive;
                cfg.hasHeadlights = role == VehicleRole.Locomotive;
                cfg.hasDoors = role == VehicleRole.PassengerCoach;
                tv.config = cfg;
            }

            return tv;
        }

        private static void PopulateVehicleParts(TrainVehicle tv)
        {
            tv.bogies.Clear();
            tv.bogieOffsetsZ.Clear();
            tv.wheels.Clear();
            tv.pantographs.Clear();
            tv.headlights.Clear();
            tv.cabLights.Clear();
            tv.wipers.Clear();
            tv.hasUsableCabInterior = false;

            float defaultBogieHalfSpan = tv.LengthMeters * 0.31f;
            Bounds? frontCabSeatBounds = null;
            Bounds? frontCabDeskBounds = null;

            foreach (Transform t in tv.GetComponentsInChildren<Transform>(false))
            {
                if (t == tv.transform) continue;
                string n = t.name;

                if (n.IndexOf("wheel", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("axle", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tv.wheels.Add(t);
                }
                else if (n.IndexOf("bogie", StringComparison.OrdinalIgnoreCase) >= 0 && !n.Contains("_Spring_") && !n.Contains("_Damper_"))
                {
                    tv.bogies.Add(t);
                    float localZ = t.localPosition.z;
                    if (Mathf.Abs(localZ) < 0.25f && t.TryGetComponent<Renderer>(out var r))
                    {
                        localZ = tv.transform.InverseTransformPoint(r.bounds.center).z;
                    }
                    if (Mathf.Abs(localZ) < 0.25f)
                    {
                        localZ = tv.bogies.Count == 1 ? defaultBogieHalfSpan : -defaultBogieHalfSpan;
                    }
                    tv.bogieOffsetsZ.Add(localZ);
                }
                else if (n.StartsWith("WAP7_Pantograph_") && !n.Contains("Arm") && !n.Contains("PanHead"))
                {
                    tv.pantographs.Add(t);
                }
                else if (n.IndexOf("cablight", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("cab_light", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tv.cabLights.Add(t.gameObject);
                }
                else if (n.IndexOf("headlight", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tv.headlights.Add(t.gameObject);
                }
                else if (n.IndexOf("wiper", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tv.wipers.Add(t);
                }
                else if (n.Contains("_Coupler"))
                {
                    float z = t.localPosition.z;
                    if (z >= 0f && tv.frontCoupler == null) tv.frontCoupler = t;
                    else if (z < 0f && tv.rearCoupler == null) tv.rearCoupler = t;
                }

                // Inspect locomotive cab interior meshes (front cab: center.z > 4m or bounds.max.z > 6m)
                if (tv.config != null && tv.config.role == VehicleRole.Locomotive && t.TryGetComponent<Renderer>(out var cabRend))
                {
                    Vector3 localCenter = tv.transform.InverseTransformPoint(cabRend.bounds.center);
                    Vector3 localMax = tv.transform.InverseTransformPoint(cabRend.bounds.max);
                    if (localCenter.z > 4.0f || localMax.z > 6.0f)
                    {
                        if (n.IndexOf("Seat", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            tv.hasUsableCabInterior = true;
                            if (localCenter.z > 4.0f)
                                frontCabSeatBounds = new Bounds(localCenter, cabRend.bounds.size);
                        }
                        else if (n.IndexOf("Desk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 n.IndexOf("Cab", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 n.IndexOf("Gauge", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            tv.hasUsableCabInterior = true;
                            if (!frontCabDeskBounds.HasValue && localCenter.z > 4.0f)
                                frontCabDeskBounds = new Bounds(localCenter, cabRend.bounds.size);
                        }
                    }
                }
            }

            if (tv.config != null && tv.config.role == VehicleRole.Locomotive && tv.cockpitCameraAnchor == null)
            {
                Transform existingAnchor = tv.transform.Find("DriverCabinCameraAnchor");
                if (existingAnchor == null)
                {
                    var anchorGo = new GameObject("DriverCabinCameraAnchor");
                    anchorGo.transform.SetParent(tv.transform, false);
                    existingAnchor = anchorGo.transform;
                }

                Vector3 anchorLocalPos;
                if (frontCabSeatBounds.HasValue)
                {
                    Vector3 sc = frontCabSeatBounds.Value.center;
                    anchorLocalPos = new Vector3(sc.x, sc.y + 0.65f, sc.z + 0.15f);
                }
                else if (frontCabDeskBounds.HasValue)
                {
                    Vector3 dc = frontCabDeskBounds.Value.center;
                    anchorLocalPos = new Vector3(dc.x - 0.55f, dc.y + 0.70f, dc.z - 0.55f);
                }
                else
                {
                    anchorLocalPos = new Vector3(-0.62f, 2.75f, 8.20f);
                }

                existingAnchor.localPosition = anchorLocalPos;
                existingAnchor.localRotation = Quaternion.identity;
                tv.cockpitCameraAnchor = existingAnchor;
            }
        }
    }
}
