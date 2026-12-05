using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Core;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Represents an independently identifiable locomotive, coach, or wagon in a train formation.
    /// </summary>
    public class TrainVehicle : MonoBehaviour
    {
        [Header("Configuration")]
        public VehicleConfig config;
        public string unitNumber = "00001";
        public bool isReversed;

        [Header("Runtime Placement")]
        [HideInInspector] public int formationIndex;
        [HideInInspector] public float distanceOffsetFromLead;

        [Header("Articulation & Animation References")]
        public List<Transform> bogies = new List<Transform>();
        public List<float> bogieOffsetsZ = new List<float>();
        public List<Transform> wheels = new List<Transform>();
        public List<float> wheelRadii = new List<float>();
        public List<Transform> leftDoors = new List<Transform>();
        public List<Transform> rightDoors = new List<Transform>();
        public List<Transform> pantographs = new List<Transform>();
        public List<GameObject> headlights = new List<GameObject>();
        public List<GameObject> cabLights = new List<GameObject>();
        public List<Transform> wipers = new List<Transform>();

        [Header("Anchors & Cab")]
        public Transform frontCoupler;
        public Transform rearCoupler;
        public Transform cockpitCameraAnchor;
        public bool hasUsableCabInterior;

        public float MassKg => config != null ? config.massTons * 1000f : 50000f;
        public float LengthMeters => config != null ? config.lengthMeters : 20f;
        public float WheelRadius => config != null ? Mathf.Max(0.2f, config.wheelRadiusMeters) : 0.5f;
        public bool IsPowered => config != null && (config.role == VehicleRole.Locomotive || config.role == VehicleRole.MotorCoach);

        public void ApplyPlacement(Vector3 position, Quaternion rotation)
        {
            Quaternion finalRot = isReversed ? rotation * Quaternion.Euler(0f, 180f, 0f) : rotation;
            transform.SetPositionAndRotation(position, finalRot);
        }

        /// <summary>
        /// Aligns a bogie transform to the track tangent at its spline sample while preserving its local position.
        /// </summary>
        public void ApplyBogieRotation(int bogieIndex, Quaternion trackRotation)
        {
            if (bogieIndex < 0 || bogieIndex >= bogies.Count) return;
            Transform bogie = bogies[bogieIndex];
            if (bogie == null) return;

            // Only rotate bogie independently if its pivot is actually offset from the vehicle origin
            if (bogie.localPosition.sqrMagnitude > 0.25f)
            {
                Quaternion finalRot = isReversed ? trackRotation * Quaternion.Euler(0f, 180f, 0f) : trackRotation;
                bogie.rotation = finalRot;
            }
        }
    }
}
