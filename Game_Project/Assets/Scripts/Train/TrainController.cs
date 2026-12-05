using System;
using UnityEngine;
using IndianRailSim.Core;
using IndianRailSim.Audio;
using IndianRailSim.Input;
using IndianRailSim.OHE;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Central orchestrator for an Indian Railways trainset (WAP-7 + LHB Coaches, Freight, EMU, Vande Bharat).
    /// Coordinates formation, throttle notches (0-8), braking systems, TrackSpline movement,
    /// safety/overspeed protection, wheel rotation, doors, and audio.
    /// </summary>
    [RequireComponent(typeof(TrainPhysicsController))]
    [RequireComponent(typeof(TrainMovementController))]
    [RequireComponent(typeof(TrainBrakeController))]
    [RequireComponent(typeof(TrainWheelController))]
    [RequireComponent(typeof(TrainCouplingController))]
    [RequireComponent(typeof(TrainDoorController))]
    public class TrainController : MonoBehaviour
    {
        public const int MaxThrottleNotch = 8;

        [Header("Formation")]
        public TrainFormationConfig formationConfig;

        [Header("Subsystems")]
        public TrainPhysicsController physicsController;
        public TrainMovementController movementController;
        public TrainBrakeController brakeController;
        public TrainWheelController wheelController;
        public TrainCouplingController couplingController;
        public TrainFormationController formationController;
        public TrainDoorController doorController;
        public TrainAudioController audioController;
        public TrainInputController inputController;
        public OHESectionController oheSectionController;
        public PantographVisualController pantographVisualController;

        [Header("Controls State")]
        [Range(0, MaxThrottleNotch)] public int throttleNotch;
        [Range(0f, 1f)] public float throttle01;
        [Range(0f, 1f)] public float brake01 = 0.25f;
        [Range(0f, 1f)] public float locoBrake01;
        [Range(0f, 1f)] public float dynamicBrake01;
        public ReverserState reverser = ReverserState.Forward;
        public bool headlightsOn = true;
        public bool cabLightsOn = true;
        public bool wipersOn;
        public bool pantographRaised = true;
        private float _wiperPhase;
        private float _prevLeadYaw;

        [Header("Safety & Speed Limits")]
        [SerializeField] private float overspeedWarningToleranceKmh = 2.0f;
        [SerializeField] private bool autoServiceBrakeOnOverspeed = true;
        [SerializeField] private float overspeedPenaltyBrake01 = 0.45f;

        public bool IsOverspeed { get; private set; }
        public float SpeedKmh => physicsController != null ? physicsController.SpeedKmh : 0f;
        public float SpeedMs => physicsController != null ? physicsController.SpeedMs : 0f;
        public float CurrentSpeedLimitKmh => movementController != null ? movementController.CurrentSpeedLimitKmh : 130f;

        public event Action<bool> OnOverspeedChanged;

        private void Reset()
        {
            CacheComponents();
        }

        private void Awake()
        {
            CacheComponents();
            if (formationController != null)
                formationController.InitializeFormation();
            else
                couplingController.RecalculateFormation();

            ApplyHeadlights();
            ApplyCabLights();
            ApplyPantographs();
        }

        public void CacheComponents()
        {
            if (!physicsController) physicsController = GetComponent<TrainPhysicsController>();
            if (!movementController) movementController = GetComponent<TrainMovementController>();
            if (!brakeController) brakeController = GetComponent<TrainBrakeController>();
            if (!wheelController) wheelController = GetComponent<TrainWheelController>();
            if (!couplingController) couplingController = GetComponent<TrainCouplingController>();
            if (!formationController) formationController = GetComponent<TrainFormationController>();
            if (!doorController) doorController = GetComponent<TrainDoorController>();
            if (!audioController) audioController = GetComponent<TrainAudioController>();
            if (!inputController) inputController = GetComponent<TrainInputController>();
            if (!pantographVisualController) pantographVisualController = GetComponent<PantographVisualController>();
            if (!oheSectionController) oheSectionController = FindFirstObjectByType<OHESectionController>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (inputController != null)
            {
                if (Mathf.Abs(inputController.ThrottleDelta) > 0.001f)
                    SetThrottle(throttle01 + inputController.ThrottleDelta * dt * 0.6f);

                if (Mathf.Abs(inputController.BrakeDelta) > 0.001f)
                    SetBrake(brake01 + inputController.BrakeDelta * dt * 0.7f);

                if (Mathf.Abs(inputController.LocoBrakeDelta) > 0.001f)
                    SetLocoBrake(locoBrake01 + inputController.LocoBrakeDelta * dt * 0.7f);

                if (Mathf.Abs(inputController.DynamicBrakeDelta) > 0.001f)
                    SetDynamicBrake(dynamicBrake01 + inputController.DynamicBrakeDelta * dt * 0.7f);
            }

            if (audioController != null && physicsController != null && brakeController != null)
            {
                float yawRate = 0f;
                if (couplingController != null && couplingController.Vehicles.Count > 0 && couplingController.Vehicles[0] != null)
                {
                    float yaw = couplingController.Vehicles[0].transform.eulerAngles.y;
                    yawRate = Mathf.DeltaAngle(_prevLeadYaw, yaw) / dt;
                    _prevLeadYaw = yaw;
                }

                float effectiveThrottle = pantographRaised ? throttle01 : 0f;
                int effectiveNotch = pantographRaised ? throttleNotch : 0;
                audioController.UpdateAudio(
                    physicsController.SpeedKmh,
                    effectiveThrottle,
                    effectiveNotch,
                    brakeController.EffectiveBrake01,
                    physicsController.AccelerationMs2,
                    movementController != null ? movementController.LastTravelDeltaMeters : 0f,
                    pantographRaised,
                    brakeController.BrakePipePressureKgCm2,
                    brakeController.EmergencyBrakeActive,
                    yawRate,
                    dt
                );
            }
        }

        private void FixedUpdate()
        {
            StepSimulation(Time.fixedDeltaTime);
        }

        /// <summary>
        /// Deterministic physics and movement step (called by FixedUpdate or automated tests).
        /// </summary>
        public void StepSimulation(float dt)
        {
            if (dt <= 0f) return;

            // Safety interlock: close doors when moving; cut traction if pantograph lowered or emergency brake active
            if (Mathf.Abs(physicsController.SpeedKmh) > 3f && (doorController.LeftDoorsOpen || doorController.RightDoorsOpen))
                doorController.CloseAllDoors();

            if (brakeController.EmergencyBrakeActive)
                SetThrottleNotch(0);

            bool requiresElectric = couplingController == null || couplingController.RequiresElectrification;
            bool tractionPowerOk = !requiresElectric || pantographRaised;
            if (requiresElectric && oheSectionController != null)
            {
                oheSectionController.EvaluateAtPosition(movementController.CurrentLeadSpline, movementController.LeadDistanceMeters);
                tractionPowerOk = oheSectionController.IsTractionAllowed(pantographRaised);
            }

            float effectiveThrottle = (tractionPowerOk && !brakeController.EmergencyBrakeActive) ? throttle01 : 0f;

            if (pantographVisualController != null)
                pantographVisualController.StepPantograph(dt, pantographRaised);

            // Track speed limit & overspeed check
            float trackLimit = movementController.CurrentSpeedLimitKmh;
            float allowedMax = Mathf.Min(couplingController.MaxAllowedSpeedKmh, trackLimit);
            float absSpeedKmh = Mathf.Abs(physicsController.SpeedKmh);
            bool overspeedNow = absSpeedKmh > (allowedMax + overspeedWarningToleranceKmh);
            if (overspeedNow != IsOverspeed)
            {
                IsOverspeed = overspeedNow;
                OnOverspeedChanged?.Invoke(IsOverspeed);
            }

            // Requested target-distance stopping or overspeed service braking
            float requestedAirBrake = brake01;
            if (movementController.HasStopTarget)
            {
                float stopBrake = movementController.ComputeAutoStopBrake01(physicsController.SpeedMs);
                requestedAirBrake = Mathf.Max(requestedAirBrake, stopBrake);
                if (stopBrake > 0.05f) effectiveThrottle = 0f;
            }
            else if (autoServiceBrakeOnOverspeed && IsOverspeed)
            {
                requestedAirBrake = Mathf.Max(requestedAirBrake, overspeedPenaltyBrake01);
                effectiveThrottle = 0f;
            }

            brakeController.SetBrakeInput(requestedAirBrake);
            brakeController.SetLocoIndependentBrake(locoBrake01);
            brakeController.SetDynamicBrake(dynamicBrake01);
            brakeController.StepBrake(dt);

            float dynFactor = brakeController.GetSpeedScaledDynamicBrakeFactor(absSpeedKmh);

            physicsController.StepPhysics(
                dt,
                effectiveThrottle,
                brakeController.EffectiveBrake01,
                brakeController.EffectiveLocoBrake01,
                dynFactor,
                brakeController.EmergencyBrakeActive,
                reverser,
                couplingController.TotalMassKg,
                couplingController.TotalPowerKw,
                couplingController.TotalMaxTractiveEffortKn,
                couplingController.MaxAllowedSpeedKmh,
                movementController.CurrentGradientRadians
            );

            movementController.AdvanceAndPlace(physicsController.SpeedMs, dt, couplingController.Vehicles);
            wheelController.StepWheelsByDistance(movementController.LastTravelDeltaMeters, couplingController.Vehicles);
            doorController.StepDoors(dt, couplingController.Vehicles);
            StepWipers(dt);
        }

        public void SetThrottleNotch(int notch)
        {
            throttleNotch = Mathf.Clamp(notch, 0, MaxThrottleNotch);
            throttle01 = throttleNotch / (float)MaxThrottleNotch;
        }

        public void StepThrottleNotch(int delta)
        {
            SetThrottleNotch(throttleNotch + delta);
        }

        public void SetThrottle(float value01)
        {
            throttle01 = Mathf.Clamp01(value01);
            throttleNotch = Mathf.RoundToInt(throttle01 * MaxThrottleNotch);
        }

        public void SetBrake(float value01) => brake01 = Mathf.Clamp01(value01);
        public void SetLocoBrake(float value01) => locoBrake01 = Mathf.Clamp01(value01);
        public void SetDynamicBrake(float value01) => dynamicBrake01 = Mathf.Clamp01(value01);

        public void TriggerEmergencyBrake()
        {
            SetThrottleNotch(0);
            brake01 = 1f;
            brakeController.TriggerEmergencyBrake();
        }

        public void ReleaseEmergencyBrake()
        {
            brake01 = 0f;
            brakeController.ReleaseEmergencyBrake();
        }

        public void RequestStopAtDistance(float targetDistanceMeters)
        {
            movementController.SetTargetStopDistance(targetDistanceMeters);
        }

        public void CancelStopRequest()
        {
            movementController.ClearTargetStopDistance();
        }

        public void CycleReverser(int direction)
        {
            if (Mathf.Abs(physicsController.SpeedKmh) > 1.0f) return;
            int next = Mathf.Clamp((int)reverser + direction, -1, 1);
            reverser = (ReverserState)next;
        }

        public void SetReverser(ReverserState state)
        {
            if (Mathf.Abs(physicsController.SpeedKmh) > 1.0f) return;
            reverser = state;
        }

        public void ToggleHeadlights()
        {
            headlightsOn = !headlightsOn;
            ApplyHeadlights();
        }

        public void ToggleCabLights()
        {
            cabLightsOn = !cabLightsOn;
            ApplyCabLights();
        }

        public void ToggleWipers()
        {
            wipersOn = !wipersOn;
            if (!wipersOn) ResetWipers();
        }

        public void ToggleLeftDoors() => doorController?.ToggleLeftDoors();
        public void ToggleRightDoors() => doorController?.ToggleRightDoors();
        public void CloseAllDoors() => doorController?.CloseAllDoors();

        public void TogglePantograph()
        {
            pantographRaised = !pantographRaised;
            ApplyPantographs();
        }

        public void StartHorn(bool secondary = false) => audioController?.StartHorn(secondary);
        public void StopHorn(bool secondary = false) => audioController?.StopHorn(secondary);
        public void SoundHorn() => audioController?.PlayHorn();

        private void ApplyHeadlights()
        {
            foreach (TrainVehicle v in couplingController.Vehicles)
            {
                if (v == null) continue;
                foreach (GameObject hl in v.headlights)
                {
                    if (hl != null) hl.SetActive(headlightsOn);
                }
            }
        }

        private void ApplyCabLights()
        {
            foreach (TrainVehicle v in couplingController.Vehicles)
            {
                if (v == null) continue;
                foreach (GameObject cl in v.cabLights)
                {
                    if (cl != null) cl.SetActive(cabLightsOn);
                }
            }
        }

        private void StepWipers(float dt)
        {
            if (!wipersOn) return;
            _wiperPhase += dt * 3.5f;
            float angle = Mathf.Sin(_wiperPhase) * 28f;
            foreach (TrainVehicle v in couplingController.Vehicles)
            {
                if (v == null) continue;
                foreach (Transform w in v.wipers)
                {
                    if (w != null) w.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        private void ResetWipers()
        {
            _wiperPhase = 0f;
            foreach (TrainVehicle v in couplingController.Vehicles)
            {
                if (v == null) continue;
                foreach (Transform w in v.wipers)
                {
                    if (w != null) w.localRotation = Quaternion.identity;
                }
            }
        }

        private void ApplyPantographs()
        {
            foreach (TrainVehicle v in couplingController.Vehicles)
            {
                if (v == null) continue;
                foreach (Transform p in v.pantographs)
                {
                    if (p != null)
                        p.localRotation = Quaternion.Euler(pantographRaised ? 0f : -28f, 0f, 0f);
                }
            }
        }
    }
}
