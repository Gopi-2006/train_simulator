using UnityEngine;
using UnityEngine.UI;
using IndianRailSim.Train;
using IndianRailSim.Camera;
using IndianRailSim.Input;
using IndianRailSim.Gameplay;
using IndianRailSim.Signalling;

namespace IndianRailSim.UI
{
    /// <summary>
    /// Modern Indian Railways driver HUD displaying speedometer, speed limit, throttle notch (0-8),
    /// brake %, BP/BC pressures, reverser, train status, overspeed warning, camera mode, and pause menu.
    /// </summary>
    public class TrainHUDController : MonoBehaviour
    {
        [Header("Controllers")]
        public TrainController trainController;
        public TrainCameraController cameraController;
        public TrainInputController inputController;
        public RailwayMissionManager missionManager;

        [Header("Telemetry Texts")]
        public Text speedText;
        public Text speedLimitText;
        public Text throttleNotchText;
        public Text brakeText;
        public Text brakePipeText;
        public Text brakeCylinderText;
        public Text statusText;
        public Text reverserText;
        public Text cameraModeText;

        [Header("Warnings & Panels")]
        public GameObject overspeedWarningObject;
        public Text overspeedWarningText;
        public GameObject pausePanel;
        public GameObject missionResultPanel;
        public Text missionResultText;

        [Header("Mission & Route Telemetry (Optional)")]
        public Text trainNameText;
        public Text routeNameText;
        public Text currentStationText;
        public Text nextStationText;
        public Text distanceToStationText;
        public Text signalAspectText;
        public Text journeyProgressText;
        public Text timetableStatusText;
        public Text stopGuidanceText;

        [Header("Interactive Controls")]
        public Slider throttleSlider;
        public Slider brakeSlider;

        private bool _isPaused;
        private bool _updatingSliders;

        public bool IsPaused => _isPaused;

        private void OnEnable()
        {
            if (inputController != null)
                inputController.OnPausePressed += OnTogglePause;
        }

        private void OnDisable()
        {
            if (inputController != null)
                inputController.OnPausePressed -= OnTogglePause;
        }

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (overspeedWarningObject != null) overspeedWarningObject.SetActive(false);

            if (throttleSlider != null)
            {
                throttleSlider.onValueChanged.AddListener(v =>
                {
                    if (!_updatingSliders && trainController != null)
                        trainController.SetThrottle(v);
                });
            }

            if (brakeSlider != null)
            {
                brakeSlider.onValueChanged.AddListener(v =>
                {
                    if (!_updatingSliders && trainController != null)
                        trainController.SetBrake(v);
                });
            }

            RefreshHUD();
        }

        private void Update()
        {
            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (trainController == null || trainController.physicsController == null) return;

            float speed = Mathf.Abs(trainController.physicsController.SpeedKmh);
            float limit = trainController.movementController != null ? trainController.movementController.CurrentSpeedLimitKmh : 130f;
            if (missionManager != null && missionManager.journeyController != null && missionManager.journeyController.progressTracker != null)
                limit = missionManager.journeyController.progressTracker.CurrentPermittedSpeedKmh;
            bool overspeed = trainController.IsOverspeed || speed > limit;

            if (speedText != null)
            {
                speedText.text = $"{speed:0} km/h";
                speedText.color = overspeed ? new Color(1f, 0.28f, 0.25f) : Color.white;
            }

            if (speedLimitText != null)
                speedLimitText.text = $"LIMIT: {limit:0} km/h";

            if (throttleNotchText != null)
                throttleNotchText.text = $"NOTCH: {trainController.throttleNotch} / {TrainController.MaxThrottleNotch}";

            float bp = trainController.brakeController != null ? trainController.brakeController.BrakePipePressureKgCm2 : 5.0f;
            float bc = trainController.brakeController != null ? trainController.brakeController.BrakeCylinderPressureKgCm2 : 0.0f;
            bool emerg = trainController.brakeController != null && trainController.brakeController.EmergencyBrakeActive;
            float brakePct = trainController.brake01 * 100f;

            if (brakeText != null)
            {
                brakeText.text = emerg ? "BRAKE: EMERGENCY (100%)" : $"BRAKE: {brakePct:0}%";
                brakeText.color = emerg ? new Color(1f, 0.28f, 0.25f) : new Color(0.95f, 0.85f, 0.45f);
            }

            if (brakePipeText != null)
                brakePipeText.text = $"BP: {bp:0.0} kg/cm²";

            if (brakeCylinderText != null)
                brakeCylinderText.text = $"BC: {bc:0.0} kg/cm²";

            if (reverserText != null)
                reverserText.text = $"REV: {trainController.reverser.ToString().ToUpperInvariant()}";

            if (statusText != null)
            {
                string panto = trainController.pantographRaised ? "UP" : "DN";
                string hl = trainController.headlightsOn ? "ON" : "OFF";
                string cab = trainController.cabLightsOn ? "ON" : "OFF";
                string wiper = trainController.wipersOn ? "ON" : "OFF";
                float massT = trainController.couplingController != null ? trainController.couplingController.TotalMassKg / 1000f : 0f;
                statusText.text = $"PANTO:{panto} | HL:{hl} | CAB:{cab} | WIPER:{wiper} | {massT:0}t";
            }

            if (cameraModeText != null && cameraController != null)
                cameraModeText.text = $"CAM: {cameraController.currentMode}";

            if (overspeedWarningObject != null)
                overspeedWarningObject.SetActive(overspeed);

            if (overspeedWarningText != null && overspeed)
                overspeedWarningText.text = $"OVERSPEED! ({speed:0} > {limit:0} km/h)";

            RefreshMissionHUD();

            _updatingSliders = true;
            if (throttleSlider != null) throttleSlider.value = trainController.throttle01;
            if (brakeSlider != null) brakeSlider.value = trainController.brake01;
            _updatingSliders = false;
        }

        private void RefreshMissionHUD()
        {
            if (missionManager == null || missionManager.journeyController == null) return;
            var jc = missionManager.journeyController;
            var pt = jc.progressTracker;
            var tt = jc.timetable;
            var sv = jc.stopValidator;

            if (trainNameText != null)
                trainNameText.text = missionManager.selectedFormation != null
                    ? missionManager.selectedFormation.formationName
                    : (trainController.formationConfig != null ? trainController.formationConfig.formationName : "WAP-7 + 8 LHB Express");

            if (routeNameText != null && missionManager.activeRoute != null)
                routeNameText.text = missionManager.activeRoute.routeName;

            if (pt != null)
            {
                if (currentStationText != null && pt.CurrentStation != null)
                    currentStationText.text = $"FROM: {pt.CurrentStation.stationName} ({pt.CurrentStation.stationCode})";

                if (nextStationText != null)
                    nextStationText.text = pt.NextStation != null
                        ? $"NEXT: {pt.NextStation.stationName} PF-{pt.NextStation.platformNumber}"
                        : "DESTINATION REACHED";

                if (distanceToStationText != null)
                    distanceToStationText.text = pt.NextStation != null
                        ? $"DIST: {Mathf.Max(0f, pt.DistanceToNextStationMeters):0}m"
                        : "DIST: 0m";

                if (journeyProgressText != null)
                    journeyProgressText.text = $"PROGRESS: {pt.Progress01 * 100f:0}% ({pt.CurrentDistanceMeters:0}/{pt.TotalRouteLengthMeters:0}m)";

                if (signalAspectText != null)
                {
                    if (pt.NextSignal != null)
                    {
                        SignalAspect asp = pt.NextSignal.CurrentAspect;
                        signalAspectText.text = $"SIG {pt.NextSignal.signalId}: {asp.ToString().ToUpperInvariant()} ({pt.DistanceToNextSignalMeters:0}m)";
                        signalAspectText.color = asp == SignalAspect.Red ? new Color(1f, 0.25f, 0.25f)
                            : (asp == SignalAspect.Green ? new Color(0.25f, 0.95f, 0.4f) : new Color(1f, 0.82f, 0.15f));
                    }
                    else
                    {
                        signalAspectText.text = "SIG: CLEAR";
                        signalAspectText.color = new Color(0.25f, 0.95f, 0.4f);
                    }
                }
            }

            if (timetableStatusText != null && tt != null && pt != null)
            {
                float delay = tt.GetCurrentDelayMinutes(pt.CurrentStopIndex);
                string delayStr = delay > 0.1f ? $"+{delay:0.0}m LATE" : "ON TIME";
                timetableStatusText.text = $"SIM {tt.CurrentSimTimeFormatted} | {delayStr}";
            }

            if (stopGuidanceText != null && sv != null)
                stopGuidanceText.text = sv.GuidanceText;

            if (missionResultPanel != null)
            {
                bool done = jc.State == JourneyState.Completed;
                missionResultPanel.SetActive(done);
                if (done && missionResultText != null)
                {
                    var r = jc.LastResult;
                    missionResultText.text =
                        $"MISSION COMPLETE\nScore: {r.finalScore} | Grade: {r.performanceGrade}\n" +
                        $"Avg Stop Error: {r.averageStopAccuracyMeters:0.00}m | Delay: {r.finalDelayMinutes:0.0}m\n" +
                        $"Overspeeds: {r.overspeedIncidents} | Red Signals: {r.redSignalViolations} | Emerg Brakes: {r.emergencyBrakeCount}";
                }
            }
        }

        public void OnHornPressed() => trainController?.SoundHorn();
        public void OnHeadlightsPressed() => trainController?.ToggleHeadlights();
        public void OnCabLightsPressed() => trainController?.ToggleCabLights();
        public void OnWipersPressed() => trainController?.ToggleWipers();
        public void OnPantographPressed() => trainController?.TogglePantograph();
        public void OnEmergencyBrakePressed() => trainController?.TriggerEmergencyBrake();
        public void OnReverserForward() => trainController?.CycleReverser(1);
        public void OnReverserReverse() => trainController?.CycleReverser(-1);
        public void OnCameraSwitchPressed() => cameraController?.CycleCameraMode();

        public void OnTogglePause()
        {
            if (PauseMenuUI.Instance != null)
            {
                PauseMenuUI.Instance.TogglePause();
                _isPaused = PauseMenuUI.Instance.IsPaused;
                return;
            }
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;
            if (pausePanel != null) pausePanel.SetActive(_isPaused);
        }

        public void OnReturnToMainMenuPressed()
        {
            Time.timeScale = 1f;
            _isPaused = false;
            if (GameSessionManager.Instance != null)
                GameSessionManager.Instance.ReturnToMainMenu();
            else if (Application.CanStreamedLevelBeLoaded("MainMenu"))
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }
}
