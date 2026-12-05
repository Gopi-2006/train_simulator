using UnityEngine;
using IndianRailSim.Train;

namespace IndianRailSim.OHE
{
    /// <summary>
    /// Smoothly animates WAP-7 pantograph raising/lowering, clamps pan-head height to the
    /// configured 25kV contact wire height (preventing pass-through), and triggers optional sparks.
    /// </summary>
    public class PantographVisualController : MonoBehaviour
    {
        [Header("References")]
        public TrainController trainController;
        public ParticleSystem sparkParticles;

        [Header("Contact Height & Kinematics")]
        public float contactWireHeightMeters = 5.50f;
        public float raisedAngleDeg = 0f;
        public float loweredAngleDeg = -28f;
        public float moveSpeedDegPerSec = 35f;

        public float CurrentAngleDeg { get; private set; }
        public float CurrentPanHeightMeters { get; private set; } = 5.50f;
        public bool IsAtWireContact { get; private set; }

        private bool _initialized;

        private void Awake()
        {
            if (trainController == null) trainController = GetComponent<TrainController>();
            SnapToState(trainController == null || trainController.pantographRaised);
        }

        public void SnapToState(bool raised)
        {
            CurrentAngleDeg = raised ? raisedAngleDeg : loweredAngleDeg;
            ApplyPantographTransforms();
            _initialized = true;
        }

        public void StepPantograph(float dt, bool targetRaised, float maxAllowedWireHeight = 5.50f)
        {
            if (!_initialized) SnapToState(targetRaised);

            float targetAngle = targetRaised ? raisedAngleDeg : loweredAngleDeg;
            CurrentAngleDeg = Mathf.MoveTowards(CurrentAngleDeg, targetAngle, moveSpeedDegPerSec * dt);
            contactWireHeightMeters = maxAllowedWireHeight;
            ApplyPantographTransforms();
        }

        private void ApplyPantographTransforms()
        {
            float t = Mathf.InverseLerp(loweredAngleDeg, raisedAngleDeg, CurrentAngleDeg);
            // Clamp pan height so it never exceeds contactWireHeightMeters (prevents passing through wire)
            CurrentPanHeightMeters = Mathf.Min(contactWireHeightMeters, Mathf.Lerp(4.45f, contactWireHeightMeters, t));
            IsAtWireContact = t > 0.96f;

            if (trainController == null || trainController.couplingController == null) return;
            foreach (TrainVehicle v in trainController.couplingController.Vehicles)
            {
                if (v == null) continue;
                foreach (Transform p in v.pantographs)
                {
                    if (p != null)
                        p.localRotation = Quaternion.Euler(CurrentAngleDeg, 0f, 0f);
                }
            }
        }

        public void TriggerSpark()
        {
            if (sparkParticles != null)
                sparkParticles.Play();
        }
    }
}
