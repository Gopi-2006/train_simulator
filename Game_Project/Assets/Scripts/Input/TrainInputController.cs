using System;
using UnityEngine;
using UnityEngine.InputSystem;
using IndianRailSim.Train;
using IndianRailSim.Camera;

namespace IndianRailSim.Input
{
    /// <summary>
    /// Unity Input System controller supporting Keyboard/Mouse (Windows) and Touch/HUD hooks (Android & iOS).
    /// Bindings: W/S Throttle, A/D Train Brake, Q/E Reverser, Space Emergency Brake,
    /// H Horn, L Headlights, C Camera, Escape Pause, K Cab Lights, V Wipers, P Pantograph, R Release Emergency.
    /// </summary>
    public class TrainInputController : MonoBehaviour
    {
        public TrainController trainController;
        public TrainCameraController cameraController;

        [Header("Sensitivity")]
        [SerializeField] private float mouseLookSensitivity = 0.15f;

        public float ThrottleDelta { get; private set; }
        public float BrakeDelta { get; private set; }
        public float LocoBrakeDelta { get; private set; }
        public float DynamicBrakeDelta { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public Vector2 FreeMoveInput { get; private set; }

        public event Action OnPausePressed;

        private Vector2 _touchLookDelta;
        private Vector2 _touchFreeMove;

        private InputAction _throttleUp;
        private InputAction _throttleDown;
        private InputAction _brakeApply;
        private InputAction _brakeRelease;
        private InputAction _reverserFwd;
        private InputAction _reverserRev;
        private InputAction _emergencyBrake;
        private InputAction _releaseEmergency;
        private InputAction _horn;
        private InputAction _secondaryHorn;
        private InputAction _headlight;
        private InputAction _cabLight;
        private InputAction _wiper;
        private InputAction _panto;
        private InputAction _camCycle;
        private InputAction _pause;

        private void OnEnable()
        {
            CleanupActions();

            _throttleUp = new InputAction("ThrottleUp", binding: "<Keyboard>/w");
            _throttleDown = new InputAction("ThrottleDown", binding: "<Keyboard>/s");
            _brakeApply = new InputAction("BrakeApply", binding: "<Keyboard>/d");
            _brakeRelease = new InputAction("BrakeRelease", binding: "<Keyboard>/a");
            _reverserFwd = new InputAction("ReverserFwd", binding: "<Keyboard>/e");
            _reverserRev = new InputAction("ReverserRev", binding: "<Keyboard>/q");
            _emergencyBrake = new InputAction("EmergencyBrake", binding: "<Keyboard>/space");
            _releaseEmergency = new InputAction("ReleaseEmergency", binding: "<Keyboard>/r");
            _horn = new InputAction("Horn", binding: "<Keyboard>/h");
            _secondaryHorn = new InputAction("SecondaryHorn", binding: "<Keyboard>/j");
            _headlight = new InputAction("Headlight", binding: "<Keyboard>/l");
            _cabLight = new InputAction("CabLight", binding: "<Keyboard>/k");
            _wiper = new InputAction("Wiper", binding: "<Keyboard>/v");
            _panto = new InputAction("Pantograph", binding: "<Keyboard>/p");
            _camCycle = new InputAction("CamCycle", binding: "<Keyboard>/c");
            _pause = new InputAction("Pause", binding: "<Keyboard>/escape");

            _reverserFwd.performed += HandleReverserFwd;
            _reverserRev.performed += HandleReverserRev;
            _emergencyBrake.performed += HandleEmergencyBrake;
            _releaseEmergency.performed += HandleReleaseEmergency;
            _horn.started += HandleHornStart;
            _horn.canceled += HandleHornStop;
            _secondaryHorn.started += HandleSecondaryHornStart;
            _secondaryHorn.canceled += HandleSecondaryHornStop;
            _headlight.performed += HandleHeadlight;
            _cabLight.performed += HandleCabLight;
            _wiper.performed += HandleWiper;
            _panto.performed += HandlePantograph;
            _camCycle.performed += HandleCamCycle;
            _pause.performed += HandlePause;

            _throttleUp.Enable();
            _throttleDown.Enable();
            _brakeApply.Enable();
            _brakeRelease.Enable();
            _reverserFwd.Enable();
            _reverserRev.Enable();
            _emergencyBrake.Enable();
            _releaseEmergency.Enable();
            _horn.Enable();
            _secondaryHorn.Enable();
            _headlight.Enable();
            _cabLight.Enable();
            _wiper.Enable();
            _panto.Enable();
            _camCycle.Enable();
            _pause.Enable();
        }

        private void OnDisable()
        {
            CleanupActions();
        }

        private void CleanupActions()
        {
            if (_reverserFwd != null) _reverserFwd.performed -= HandleReverserFwd;
            if (_reverserRev != null) _reverserRev.performed -= HandleReverserRev;
            if (_emergencyBrake != null) _emergencyBrake.performed -= HandleEmergencyBrake;
            if (_releaseEmergency != null) _releaseEmergency.performed -= HandleReleaseEmergency;
            if (_horn != null)
            {
                _horn.started -= HandleHornStart;
                _horn.canceled -= HandleHornStop;
            }
            if (_secondaryHorn != null)
            {
                _secondaryHorn.started -= HandleSecondaryHornStart;
                _secondaryHorn.canceled -= HandleSecondaryHornStop;
            }
            if (_headlight != null) _headlight.performed -= HandleHeadlight;
            if (_cabLight != null) _cabLight.performed -= HandleCabLight;
            if (_wiper != null) _wiper.performed -= HandleWiper;
            if (_panto != null) _panto.performed -= HandlePantograph;
            if (_camCycle != null) _camCycle.performed -= HandleCamCycle;
            if (_pause != null) _pause.performed -= HandlePause;

            DisposeAction(ref _throttleUp);
            DisposeAction(ref _throttleDown);
            DisposeAction(ref _brakeApply);
            DisposeAction(ref _brakeRelease);
            DisposeAction(ref _reverserFwd);
            DisposeAction(ref _reverserRev);
            DisposeAction(ref _emergencyBrake);
            DisposeAction(ref _releaseEmergency);
            DisposeAction(ref _horn);
            DisposeAction(ref _secondaryHorn);
            DisposeAction(ref _headlight);
            DisposeAction(ref _cabLight);
            DisposeAction(ref _wiper);
            DisposeAction(ref _panto);
            DisposeAction(ref _camCycle);
            DisposeAction(ref _pause);
        }

        private static void DisposeAction(ref InputAction action)
        {
            if (action == null) return;
            action.Disable();
            action.Dispose();
            action = null;
        }

        private void HandleReverserFwd(InputAction.CallbackContext _) { if (trainController) trainController.CycleReverser(1); }
        private void HandleReverserRev(InputAction.CallbackContext _) { if (trainController) trainController.CycleReverser(-1); }
        private void HandleEmergencyBrake(InputAction.CallbackContext _) { if (trainController) trainController.TriggerEmergencyBrake(); }
        private void HandleReleaseEmergency(InputAction.CallbackContext _) { if (trainController) trainController.ReleaseEmergencyBrake(); }
        private void HandleHornStart(InputAction.CallbackContext _) { if (trainController) trainController.StartHorn(false); }
        private void HandleHornStop(InputAction.CallbackContext _) { if (trainController) trainController.StopHorn(false); }
        private void HandleSecondaryHornStart(InputAction.CallbackContext _) { if (trainController) trainController.StartHorn(true); }
        private void HandleSecondaryHornStop(InputAction.CallbackContext _) { if (trainController) trainController.StopHorn(true); }
        private void HandleHeadlight(InputAction.CallbackContext _) { if (trainController) trainController.ToggleHeadlights(); }
        private void HandleCabLight(InputAction.CallbackContext _) { if (trainController) trainController.ToggleCabLights(); }
        private void HandleWiper(InputAction.CallbackContext _) { if (trainController) trainController.ToggleWipers(); }
        private void HandlePantograph(InputAction.CallbackContext _) { if (trainController) trainController.TogglePantograph(); }
        private void HandleCamCycle(InputAction.CallbackContext _) { if (cameraController) cameraController.CycleCameraMode(); }
        private void HandlePause(InputAction.CallbackContext _) => TriggerPause();

        /// <summary>
        /// Triggers pause (also callable by automated tests or mobile UI).
        /// </summary>
        public void TriggerPause() => OnPausePressed?.Invoke();

        /// <summary>
        /// Sets touch drag look delta for mobile camera rotation.
        /// </summary>
        public void SetTouchLookDelta(Vector2 delta) => _touchLookDelta = delta;

        /// <summary>
        /// Sets touch virtual stick input for mobile free camera movement.
        /// </summary>
        public void SetTouchFreeMove(Vector2 move) => _touchFreeMove = move;

        private void Update()
        {
            float tUp = _throttleUp != null && _throttleUp.IsPressed() ? 1f : 0f;
            float tDn = _throttleDown != null && _throttleDown.IsPressed() ? 1f : 0f;
            ThrottleDelta = tUp - tDn;

            float bApply = _brakeApply != null && _brakeApply.IsPressed() ? 1f : 0f;
            float bRel = _brakeRelease != null && _brakeRelease.IsPressed() ? 1f : 0f;
            BrakeDelta = bApply - bRel;

            Vector2 mouseLook = Vector2.zero;
            if (Mouse.current != null && Mouse.current.rightButton.isPressed)
                mouseLook = Mouse.current.delta.ReadValue() * mouseLookSensitivity;

            LookDelta = mouseLook + _touchLookDelta;
            _touchLookDelta = Vector2.zero;

            var kb = Keyboard.current;
            if (kb != null)
            {
                float fx = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                float fz = (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f);
                FreeMoveInput = new Vector2(fx, fz) + _touchFreeMove;

                float lbUp = kb.rightBracketKey.isPressed ? 1f : 0f;
                float lbDn = kb.leftBracketKey.isPressed ? 1f : 0f;
                LocoBrakeDelta = lbUp - lbDn;

                float dbUp = kb.equalsKey.isPressed ? 1f : 0f;
                float dbDn = kb.minusKey.isPressed ? 1f : 0f;
                DynamicBrakeDelta = dbUp - dbDn;
            }
            else
            {
                FreeMoveInput = _touchFreeMove;
                LocoBrakeDelta = 0f;
                DynamicBrakeDelta = 0f;
            }
        }
    }
}
