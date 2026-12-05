using UnityEngine;
using IndianRailSim.Core;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Dedicated railway physics simulation: locomotive & train mass, rotational inertia (momentum),
    /// tractive effort curve, Davis rolling resistance, track gradient resistance,
    /// air brakes, independent locomotive brake, dynamic braking, and emergency braking.
    /// </summary>
    public class TrainPhysicsController : MonoBehaviour
    {
        [Header("Locomotive Overrides (Optional)")]
        [SerializeField] private bool overrideFormationLocomotiveSpecs;
        [SerializeField] private float locomotiveMassTons = 123f;
        [SerializeField] private float tractionForceKn = 322f;
        [SerializeField] private float locomotivePowerKw = 4500f;
        [SerializeField] private float configuredMaxSpeedKmh = 140f;
        [SerializeField] private float maxReverseSpeedKmh = 45f;
        [SerializeField] private float accelerationMultiplier = 1.0f;

        [Header("Momentum & Rolling Resistance (Davis Formula)")]
        [Tooltip("Additional effective mass fraction from rotating wheelsets and traction motors")]
        [SerializeField, Range(0f, 0.25f)] private float rotationalInertiaFactor = 0.08f;
        [SerializeField] private float davisA = 1.4f;
        [SerializeField] private float davisB = 0.025f;
        [SerializeField] private float davisC = 0.00045f;
        [SerializeField] private float gradientResistanceScale = 1.0f;

        [Header("Braking Constants")]
        [SerializeField] private float maxBrakeForcePerTonKn = 1.15f;
        [SerializeField] private float locoIndependentBrakeForceKn = 165f;
        [SerializeField] private float maxDynamicBrakeForceKn = 180f;
        [SerializeField] private float emergencyBrakeMultiplier = 1.35f;

        public float SpeedMs { get; private set; }
        public float SpeedKmh => SpeedMs * 3.6f;
        public float AccelerationMs2 { get; private set; }
        public float GradientPercent { get; private set; }
        public float LastTractiveForceKn { get; private set; }
        public float LastBrakeForceKn { get; private set; }
        public float LastResistanceForceKn { get; private set; }
        public float ConfiguredMaxSpeedKmh => configuredMaxSpeedKmh;

        public void SetMaxSpeedKmh(float maxSpeed)
        {
            configuredMaxSpeedKmh = Mathf.Max(10f, maxSpeed);
        }

        /// <summary>
        /// Standard physics step (kept compatible with existing callers).
        /// </summary>
        public void StepPhysics(
            float dt,
            float throttle01,
            float brake01,
            ReverserState reverser,
            float totalMassKg,
            float totalPowerKw,
            float totalMaxTractiveEffortKn,
            float maxSpeedKmh,
            float gradientRadians)
        {
            StepPhysics(
                dt, throttle01, brake01, 0f, 0f, false,
                reverser, totalMassKg, totalPowerKw, totalMaxTractiveEffortKn, maxSpeedKmh, gradientRadians);
        }

        /// <summary>
        /// Full physics step including independent locomotive brake, dynamic braking, and emergency braking.
        /// </summary>
        public void StepPhysics(
            float dt,
            float throttle01,
            float trainAirBrake01,
            float locoIndependentBrake01,
            float dynamicBrakeFactor,
            bool emergencyBrakeActive,
            ReverserState reverser,
            float totalMassKg,
            float totalPowerKw,
            float totalMaxTractiveEffortKn,
            float maxSpeedKmh,
            float gradientRadians)
        {
            if (dt <= 0f) return;

            float effectiveMassKg = totalMassKg > 1f ? totalMassKg : locomotiveMassTons * 1000f;
            if (overrideFormationLocomotiveSpecs)
            {
                totalPowerKw = locomotivePowerKw;
                totalMaxTractiveEffortKn = tractionForceKn;
                maxSpeedKmh = configuredMaxSpeedKmh;
            }
            else if (configuredMaxSpeedKmh > 1f)
            {
                maxSpeedKmh = Mathf.Min(maxSpeedKmh, configuredMaxSpeedKmh);
            }

            float inertiaMassKg = effectiveMassKg * (1f + rotationalInertiaFactor);
            float massTons = effectiveMassKg / 1000f;
            float absSpeedMs = Mathf.Abs(SpeedMs);
            float absSpeedKmh = absSpeedMs * 3.6f;
            GradientPercent = Mathf.Tan(gradientRadians) * 100f;

            // 1. Tractive Effort (N) — cut off during emergency brake
            float tractiveForceN = 0f;
            bool canAccelerateFwd = reverser == ReverserState.Forward && SpeedKmh < maxSpeedKmh;
            bool canAccelerateRev = reverser == ReverserState.Reverse && SpeedKmh > -maxReverseSpeedKmh;

            if (!emergencyBrakeActive && throttle01 > 0.001f && (canAccelerateFwd || canAccelerateRev))
            {
                float powerWatts = Mathf.Max(100f, totalPowerKw) * 1000f;
                float maxTeN = Mathf.Max(10f, totalMaxTractiveEffortKn) * 1000f;
                float powerLimitedN = powerWatts / Mathf.Max(absSpeedMs, 1.5f);
                float availableN = Mathf.Min(maxTeN, powerLimitedN);
                tractiveForceN = availableN * Mathf.Clamp01(throttle01) * accelerationMultiplier * (int)reverser;
            }

            // 2. Davis Rolling Resistance (N) opposing motion
            float resistanceKn = massTons * (davisA + davisB * absSpeedKmh + davisC * absSpeedKmh * absSpeedKmh) * 0.00981f;
            float resistanceForceN = absSpeedMs > 0.01f ? -Mathf.Sign(SpeedMs) * resistanceKn * 1000f : 0f;

            // 3. Track Gradient Force (N) — negative for uphill (positive gradientRadians)
            float gradientForceN = -effectiveMassKg * 9.81f * Mathf.Sin(gradientRadians) * gradientResistanceScale;

            // 4. Combined Braking Force (N)
            float airBrakeN = massTons * maxBrakeForcePerTonKn * 1000f * Mathf.Clamp01(trainAirBrake01);
            if (emergencyBrakeActive) airBrakeN *= emergencyBrakeMultiplier;

            float locoBrakeN = locoIndependentBrakeForceKn * 1000f * Mathf.Clamp01(locoIndependentBrake01);
            float dynamicBrakeN = maxDynamicBrakeForceKn * 1000f * Mathf.Clamp01(dynamicBrakeFactor);
            float totalBrakeCapacityN = airBrakeN + locoBrakeN + dynamicBrakeN;

            float brakeForceN = absSpeedMs > 0.02f ? -Mathf.Sign(SpeedMs) * totalBrakeCapacityN : 0f;

            LastTractiveForceKn = tractiveForceN / 1000f;
            LastResistanceForceKn = resistanceForceN / 1000f;
            LastBrakeForceKn = brakeForceN / 1000f;

            float netForceN = tractiveForceN + resistanceForceN + gradientForceN + brakeForceN;
            AccelerationMs2 = netForceN / inertiaMassKg;

            float nextSpeed = SpeedMs + AccelerationMs2 * dt;

            // Static holding brake at standstill: prevent creeping or sign oscillation
            if (absSpeedMs <= 0.05f && totalBrakeCapacityN > Mathf.Abs(tractiveForceN + gradientForceN))
            {
                nextSpeed = 0f;
                AccelerationMs2 = 0f;
            }
            else if (absSpeedMs > 0.01f && Mathf.Sign(nextSpeed) != Mathf.Sign(SpeedMs) && Mathf.Abs(tractiveForceN) < 1f)
            {
                // Stopped by braking or rolling resistance
                nextSpeed = 0f;
                AccelerationMs2 = 0f;
            }

            float maxFwdMs = maxSpeedKmh / 3.6f;
            float maxRevMs = maxReverseSpeedKmh / 3.6f;
            SpeedMs = Mathf.Clamp(nextSpeed, -maxRevMs, maxFwdMs);
        }

        public void ResetSpeed()
        {
            SpeedMs = 0f;
            AccelerationMs2 = 0f;
            LastTractiveForceKn = 0f;
            LastBrakeForceKn = 0f;
            LastResistanceForceKn = 0f;
        }
    }
}
