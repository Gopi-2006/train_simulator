using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Manages the ordered list of coupled vehicles, computes aggregate mass/power/tractive effort,
    /// and supports runtime coupling and decoupling.
    /// </summary>
    public class TrainCouplingController : MonoBehaviour
    {
        [SerializeField] private float couplerGapMeters = 0.15f;
        [SerializeField] private List<TrainVehicle> coupledVehicles = new List<TrainVehicle>();

        public IReadOnlyList<TrainVehicle> Vehicles => coupledVehicles;
        public float TotalMassKg { get; private set; }
        public float TotalPowerKw { get; private set; }
        public float TotalMaxTractiveEffortKn { get; private set; }
        public float MaxAllowedSpeedKmh { get; private set; } = 130f;
        public float TotalLengthMeters { get; private set; }
        public bool RequiresElectrification { get; private set; } = true;
        public bool HasAnyPantograph { get; private set; } = true;
        public float WeightedAccelerationScale { get; private set; } = 1.0f;

        public void SetVehicles(IEnumerable<TrainVehicle> vehicles, float gapMeters = 0.15f)
        {
            couplerGapMeters = gapMeters;
            coupledVehicles.Clear();
            coupledVehicles.AddRange(vehicles);
            RecalculateFormation();
        }

        public void CoupleVehicle(TrainVehicle vehicle)
        {
            if (vehicle == null || coupledVehicles.Contains(vehicle)) return;
            coupledVehicles.Add(vehicle);
            RecalculateFormation();
        }

        public List<TrainVehicle> DecoupleFromIndex(int splitIndex)
        {
            var detached = new List<TrainVehicle>();
            if (splitIndex <= 0 || splitIndex >= coupledVehicles.Count) return detached;

            for (int i = splitIndex; i < coupledVehicles.Count; i++)
                detached.Add(coupledVehicles[i]);

            coupledVehicles.RemoveRange(splitIndex, coupledVehicles.Count - splitIndex);
            RecalculateFormation();
            return detached;
        }

        public void RecalculateFormation()
        {
            TotalMassKg = 0f;
            TotalPowerKw = 0f;
            TotalMaxTractiveEffortKn = 0f;
            MaxAllowedSpeedKmh = 160f;
            TotalLengthMeters = 0f;
            RequiresElectrification = false;
            HasAnyPantograph = false;
            float accelWeightSum = 0f;
            float accelPowerSum = 0f;

            float offset = 0f;
            for (int i = 0; i < coupledVehicles.Count; i++)
            {
                TrainVehicle v = coupledVehicles[i];
                if (v == null) continue;

                v.formationIndex = i;
                if (i == 0)
                {
                    v.distanceOffsetFromLead = 0f;
                }
                else
                {
                    TrainVehicle prev = coupledVehicles[i - 1];
                    offset += (prev.LengthMeters * 0.5f) + (v.LengthMeters * 0.5f) + couplerGapMeters;
                    v.distanceOffsetFromLead = offset;
                }

                TotalMassKg += v.MassKg;
                TotalLengthMeters += v.LengthMeters + (i > 0 ? couplerGapMeters : 0f);

                if (v.config != null && v.config.hasPantograph)
                    HasAnyPantograph = true;

                if (v.IsPowered && v.config != null)
                {
                    TotalPowerKw += v.config.maxPowerKw;
                    TotalMaxTractiveEffortKn += v.config.maxTractiveEffortKn;
                    MaxAllowedSpeedKmh = Mathf.Min(MaxAllowedSpeedKmh, v.config.maxSpeedKmh);
                    if (v.config.requiresElectrification)
                        RequiresElectrification = true;
                    accelWeightSum += v.config.maxPowerKw * Mathf.Max(0.2f, v.config.accelerationScale);
                    accelPowerSum += v.config.maxPowerKw;
                }
            }

            WeightedAccelerationScale = accelPowerSum > 0f ? accelWeightSum / accelPowerSum : 1.0f;
            if (TotalPowerKw <= 0f)
            {
                TotalPowerKw = 4500f;
                TotalMaxTractiveEffortKn = 320f;
                RequiresElectrification = true;
            }
        }
    }
}
