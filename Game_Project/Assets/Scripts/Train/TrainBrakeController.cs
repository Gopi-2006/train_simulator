using UnityEngine;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Simulates Indian Railways air-brake pipe (BP 5.0 kg/cm2), brake cylinder pressure,
    /// independent locomotive brake, dynamic braking, and emergency brake application.
    /// </summary>
    public class TrainBrakeController : MonoBehaviour
    {
        [Header("Air Brake Dynamics")]
        [SerializeField] private float chargeRate = 0.65f;
        [SerializeField] private float applyRate = 1.25f;
        [SerializeField] private float emergencyApplyRate = 4.0f;
        [SerializeField] private float locoIndependentRate = 2.2f;

        [Header("Brake Force & Speed Thresholds")]
        [SerializeField, Range(0f, 1f)] private float dynamicBrakeMaxRatio = 0.45f;
        [SerializeField] private float minDynamicBrakeSpeedKmh = 5f;
        [SerializeField] private float maxDynamicBrakeSpeedKmh = 140f;

        public float TargetBrake01 { get; private set; }
        public float EffectiveBrake01 { get; private set; }

        public float TargetLocoBrake01 { get; private set; }
        public float EffectiveLocoBrake01 { get; private set; }

        public float TargetDynamicBrake01 { get; private set; }
        public float EffectiveDynamicBrake01 { get; private set; }

        public float BrakePipePressureKgCm2 => EmergencyBrakeActive
            ? Mathf.Lerp(5.0f, 0.0f, EffectiveBrake01)
            : Mathf.Lerp(5.0f, 3.2f, EffectiveBrake01);

        public float BrakeCylinderPressureKgCm2 => Mathf.Lerp(0.0f, 3.8f, Mathf.Max(EffectiveBrake01, EffectiveLocoBrake01));
        public bool EmergencyBrakeActive { get; private set; }
        public float DifficultyBrakeAssistMultiplier { get; set; } = 1.0f;
        public float AssistedEffectiveBrake01 => Mathf.Clamp01(EffectiveBrake01 * (EmergencyBrakeActive ? 1f : DifficultyBrakeAssistMultiplier));

        /// <summary>
        /// Sets the automatic train air-brake handle (0 = Release, 1 = Full Service).
        /// </summary>
        public void SetBrakeInput(float brake01)
        {
            if (EmergencyBrakeActive && brake01 < 0.95f)
            {
                EmergencyBrakeActive = false;
            }
            TargetBrake01 = Mathf.Clamp01(brake01);
        }

        /// <summary>
        /// Sets the independent locomotive direct brake (0 = Release, 1 = Full).
        /// </summary>
        public void SetLocoIndependentBrake(float brake01)
        {
            TargetLocoBrake01 = Mathf.Clamp01(brake01);
        }

        /// <summary>
        /// Sets the dynamic (regenerative/rheostatic) brake demand (0..1).
        /// </summary>
        public void SetDynamicBrake(float dynamic01)
        {
            TargetDynamicBrake01 = Mathf.Clamp01(dynamic01);
        }

        public void TriggerEmergencyBrake()
        {
            EmergencyBrakeActive = true;
            TargetBrake01 = 1f;
            TargetDynamicBrake01 = 0f;
        }

        public void ReleaseEmergencyBrake()
        {
            EmergencyBrakeActive = false;
            TargetBrake01 = 0f;
        }

        public void StepBrake(float dt)
        {
            if (dt <= 0f) return;

            float targetAir = EmergencyBrakeActive ? 1f : TargetBrake01;
            float airRate = EmergencyBrakeActive
                ? emergencyApplyRate
                : (targetAir > EffectiveBrake01 ? applyRate * Mathf.Max(0.5f, DifficultyBrakeAssistMultiplier) : chargeRate);
            EffectiveBrake01 = Mathf.MoveTowards(EffectiveBrake01, targetAir, airRate * dt);

            EffectiveLocoBrake01 = Mathf.MoveTowards(EffectiveLocoBrake01, TargetLocoBrake01, locoIndependentRate * dt);
            EffectiveDynamicBrake01 = Mathf.MoveTowards(EffectiveDynamicBrake01, TargetDynamicBrake01, applyRate * dt);
        }

        /// <summary>
        /// Returns effective dynamic brake factor (0..dynamicBrakeMaxRatio) scaled by current train speed.
        /// Dynamic braking fades smoothly to zero below minDynamicBrakeSpeedKmh.
        /// </summary>
        public float GetSpeedScaledDynamicBrakeFactor(float absSpeedKmh)
        {
            if (EffectiveDynamicBrake01 <= 0.001f || absSpeedKmh <= 0.5f) return 0f;
            float lowFade = Mathf.Clamp01(absSpeedKmh / Mathf.Max(1f, minDynamicBrakeSpeedKmh));
            float highFade = absSpeedKmh > maxDynamicBrakeSpeedKmh
                ? Mathf.Clamp01(maxDynamicBrakeSpeedKmh / absSpeedKmh)
                : 1f;
            return EffectiveDynamicBrake01 * dynamicBrakeMaxRatio * lowFade * highFade;
        }
    }
}
