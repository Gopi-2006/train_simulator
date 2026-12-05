using UnityEngine;
using Unity.Cinemachine;
using IndianRailSim.Core;
using IndianRailSim.Train;
using IndianRailSim.Input;

namespace IndianRailSim.Camera
{
    /// <summary>
    /// 7-mode smooth camera controller:
    /// DriverCabin, LocomotiveFront, LocomotiveRear, ExteriorSide, FrontChase, RearChase, and Free.
    /// Supports smooth transitions, anti-clipping, configurable sensitivity, and mobile touch hooks.
    /// </summary>
    public class TrainCameraController : MonoBehaviour
    {
        public TrainController trainController;
        public TrainInputController inputController;
        public CinemachineCamera activeCinemachineCam;
        public CameraViewMode currentMode = CameraViewMode.DriverCabin;

        [Header("Offsets (Local to Lead/Tail Vehicle)")]
        [SerializeField] private Vector3 locoFrontOffset = new Vector3(0f, 2.35f, 11.4f);
        [SerializeField] private Vector3 locoRearOffset = new Vector3(0f, 3.25f, -11.5f);
        [SerializeField] private Vector3 exteriorSideOffset = new Vector3(16.0f, 3.5f, -2.0f);
        [SerializeField] private Vector3 frontChaseOffset = new Vector3(6.5f, 4.5f, 20.0f);
        [SerializeField] private Vector3 rearChaseOffset = new Vector3(-6.5f, 5.0f, -20.0f);

        [Header("Smoothing & Sensitivity")]
        [SerializeField] private float cameraSensitivity = 1.0f;
        [SerializeField] private float positionSmoothSpeed = 10f;
        [SerializeField] private float rotationSmoothSpeed = 12f;
        [SerializeField] private float freeCamSpeed = 25f;
        [SerializeField] private float collisionRadius = 0.35f;

        private Transform _rigTarget;
        private Vector3 _freeCamPos;
        private float _yawOffset;
        private float _pitchOffset = 8f;
        private bool _snapNextFrame = true;

        public float CameraSensitivity
        {
            get => cameraSensitivity;
            set => cameraSensitivity = Mathf.Clamp(value, 0.1f, 5f);
        }

        private void Start()
        {
            EnsureRigTarget();
            if (activeCinemachineCam == null)
                activeCinemachineCam = FindFirstObjectByType<CinemachineCamera>();

            ApplyCameraMode(currentMode);
            _snapNextFrame = true;
        }

        private void EnsureRigTarget()
        {
            if (_rigTarget != null) return;
            GameObject go = new GameObject("TrainCameraRigTarget");
            _rigTarget = go.transform;
        }

        public void CycleCameraMode()
        {
            int count = System.Enum.GetValues(typeof(CameraViewMode)).Length;
            int next = ((int)currentMode + 1) % count;
            ApplyCameraMode((CameraViewMode)next);
        }

        public void ApplyCameraMode(CameraViewMode mode)
        {
            EnsureRigTarget();
            currentMode = mode;

            if (mode == CameraViewMode.Free && _rigTarget != null)
                _freeCamPos = _rigTarget.position;

            if (mode == CameraViewMode.DriverCabin)
            {
                _yawOffset = 0f;
                _pitchOffset = 2f;
            }
        }

        /// <summary>
        /// Feeds touch drag delta (for future mobile camera controls).
        /// </summary>
        public void AddTouchLook(Vector2 delta)
        {
            _yawOffset += delta.x * cameraSensitivity;
            _pitchOffset = Mathf.Clamp(_pitchOffset - delta.y * cameraSensitivity, -35f, 60f);
        }

        public void SnapNow()
        {
            _snapNextFrame = true;
            StepCamera(0.02f);
        }

        private void LateUpdate()
        {
            StepCamera(Time.unscaledDeltaTime);
        }

        public void StepCamera(float dt)
        {
            EnsureRigTarget();
            if (trainController == null || trainController.couplingController == null ||
                trainController.couplingController.Vehicles.Count == 0 || _rigTarget == null)
                return;

            TrainVehicle lead = trainController.couplingController.Vehicles[0];
            TrainVehicle tail = trainController.couplingController.Vehicles[trainController.couplingController.Vehicles.Count - 1];

            if (inputController != null && inputController.LookDelta.sqrMagnitude > 0.0001f)
            {
                _yawOffset += inputController.LookDelta.x * cameraSensitivity;
                _pitchOffset = Mathf.Clamp(_pitchOffset - inputController.LookDelta.y * cameraSensitivity, -35f, 60f);
            }

            Vector3 desiredPos = _rigTarget.position;
            Quaternion desiredRot = _rigTarget.rotation;
            bool allowCollisionAvoidance = false;
            Vector3 pivotOrigin = lead.transform.position + Vector3.up * 2.2f;

            switch (currentMode)
            {
                case CameraViewMode.DriverCabin:
                    if (lead.cockpitCameraAnchor != null)
                    {
                        desiredPos = lead.cockpitCameraAnchor.position;
                        desiredRot = lead.cockpitCameraAnchor.rotation *
                            Quaternion.Euler(Mathf.Clamp(_pitchOffset, -20f, 25f) * 0.4f, Mathf.Clamp(_yawOffset, -75f, 75f) * 0.6f, 0f);
                    }
                    else
                    {
                        desiredPos = lead.transform.TransformPoint(new Vector3(-0.62f, 2.75f, 8.20f));
                        desiredRot = lead.transform.rotation;
                    }
                    break;

                case CameraViewMode.LocomotiveFront:
                    desiredPos = lead.transform.TransformPoint(locoFrontOffset);
                    desiredRot = lead.transform.rotation * Quaternion.Euler(4f, 0f, 0f);
                    break;

                case CameraViewMode.LocomotiveRear:
                    desiredPos = lead.transform.TransformPoint(locoRearOffset);
                    desiredRot = lead.transform.rotation * Quaternion.Euler(8f, 180f, 0f);
                    break;

                case CameraViewMode.ExteriorSide:
                    desiredPos = lead.transform.TransformPoint(exteriorSideOffset);
                    desiredRot = Quaternion.LookRotation((pivotOrigin - desiredPos).normalized, Vector3.up);
                    allowCollisionAvoidance = true;
                    break;

                case CameraViewMode.FrontChase:
                    {
                        Quaternion orbit = Quaternion.Euler(_pitchOffset * 0.5f, _yawOffset, 0f);
                        desiredPos = lead.transform.position + lead.transform.rotation * (orbit * frontChaseOffset);
                        desiredRot = Quaternion.LookRotation((pivotOrigin - desiredPos).normalized, Vector3.up);
                        allowCollisionAvoidance = true;
                        break;
                    }

                case CameraViewMode.RearChase:
                    {
                        Vector3 tailPivot = tail.transform.position + Vector3.up * 2.2f;
                        pivotOrigin = tailPivot;
                        Quaternion orbit = Quaternion.Euler(_pitchOffset * 0.5f, _yawOffset, 0f);
                        desiredPos = tail.transform.position + tail.transform.rotation * (orbit * rearChaseOffset);
                        desiredRot = Quaternion.LookRotation((tailPivot - desiredPos).normalized, Vector3.up);
                        allowCollisionAvoidance = true;
                        break;
                    }

                case CameraViewMode.Free:
                    if (inputController != null)
                    {
                        Vector3 move = (_rigTarget.forward * inputController.FreeMoveInput.y +
                                        _rigTarget.right * inputController.FreeMoveInput.x) * (freeCamSpeed * Mathf.Max(0.001f, dt));
                        _freeCamPos += move;
                    }
                    if (_freeCamPos.sqrMagnitude < 0.01f)
                        _freeCamPos = lead.transform.TransformPoint(new Vector3(12f, 6f, 12f));
                    desiredPos = _freeCamPos;
                    desiredRot = Quaternion.Euler(_pitchOffset, _yawOffset, 0f);
                    break;
            }

            if (allowCollisionAvoidance)
            {
                Vector3 dir = desiredPos - pivotOrigin;
                float dist = dir.magnitude;
                if (dist > 0.5f && Physics.SphereCast(pivotOrigin, collisionRadius, dir / dist, out RaycastHit hit, dist))
                {
                    if (!hit.collider.transform.IsChildOf(trainController.transform))
                        desiredPos = hit.point + hit.normal * collisionRadius;
                }
            }

            if (_snapNextFrame || currentMode == CameraViewMode.DriverCabin ||
                currentMode == CameraViewMode.LocomotiveFront || currentMode == CameraViewMode.LocomotiveRear)
            {
                _rigTarget.SetPositionAndRotation(desiredPos, desiredRot);
                _snapNextFrame = false;
            }
            else
            {
                float posT = 1f - Mathf.Exp(-positionSmoothSpeed * Mathf.Max(0.001f, dt));
                float rotT = 1f - Mathf.Exp(-rotationSmoothSpeed * Mathf.Max(0.001f, dt));
                _rigTarget.position = Vector3.Lerp(_rigTarget.position, desiredPos, posT);
                _rigTarget.rotation = Quaternion.Slerp(_rigTarget.rotation, desiredRot, rotT);
            }

            if (activeCinemachineCam != null)
                activeCinemachineCam.transform.SetPositionAndRotation(_rigTarget.position, _rigTarget.rotation);
            else if (UnityEngine.Camera.main != null)
                UnityEngine.Camera.main.transform.SetPositionAndRotation(_rigTarget.position, _rigTarget.rotation);
        }
    }
}
