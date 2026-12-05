using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Rotates all wheelsets across every coupled vehicle proportional to actual travel distance and wheel radius.
    /// </summary>
    public class TrainWheelController : MonoBehaviour
    {
        public float TotalWheelRotationDegrees { get; private set; }

        /// <summary>
        /// Rotates wheels using exact linear travel distance on the track.
        /// </summary>
        public void StepWheelsByDistance(float deltaDistanceMeters, IReadOnlyList<TrainVehicle> vehicles)
        {
            if (Mathf.Abs(deltaDistanceMeters) < 0.00001f || vehicles == null) return;

            bool recorded = false;
            for (int i = 0; i < vehicles.Count; i++)
            {
                TrainVehicle v = vehicles[i];
                if (v == null || v.wheels.Count == 0) continue;

                float defaultRadius = v.WheelRadius;
                for (int w = 0; w < v.wheels.Count; w++)
                {
                    Transform wheel = v.wheels[w];
                    if (wheel == null) continue;

                    float radius = (v.wheelRadii != null && w < v.wheelRadii.Count && v.wheelRadii[w] > 0.1f)
                        ? v.wheelRadii[w]
                        : defaultRadius;

                    float degDelta = (deltaDistanceMeters / radius) * Mathf.Rad2Deg;
                    float signedDelta = v.isReversed ? -degDelta : degDelta;
                    wheel.Rotate(Vector3.right, signedDelta, Space.Self);

                    if (!recorded)
                    {
                        TotalWheelRotationDegrees += signedDelta;
                        recorded = true;
                    }
                }
            }
        }

        public void StepWheels(float speedMs, float dt, IReadOnlyList<TrainVehicle> vehicles)
        {
            StepWheelsByDistance(speedMs * dt, vehicles);
        }
    }
}
