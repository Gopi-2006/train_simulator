using UnityEngine;

namespace IndianRailSim.UI
{
    /// <summary>
    /// Interactive 3D preview camera for Train Selection supporting mouse drag orbit,
    /// scroll wheel zoom, touch drag/pinch zoom, and programmatic zoom/rotation for UI buttons.
    /// </summary>
    public class TrainPreviewCameraController : MonoBehaviour
    {
        public Transform targetAnchor;
        public float distance = 18f;
        public float minDistance = 7f;
        public float maxDistance = 38f;
        public float yawDeg = 32f;
        public float pitchDeg = 14f;
        public float minPitchDeg = 4f;
        public float maxPitchDeg = 45f;
        public float orbitSensitivity = 0.35f;
        public float zoomSensitivity = 4f;
        public Vector3 targetOffset = new Vector3(0f, 2.2f, 0f);

        private Vector3 _lastPointerPos;
        private bool _isDragging;

        private void LateUpdate()
        {
            HandlePointerInput();
            ApplyTransform();
        }

        private void HandlePointerInput()
        {
            // Mouse drag & scroll (legacy Input compatible, safe across platforms)
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                _isDragging = true;
                _lastPointerPos = UnityEngine.Input.mousePosition;
            }
            else if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
            }

            if (_isDragging && UnityEngine.Input.GetMouseButton(0))
            {
                Vector3 delta = UnityEngine.Input.mousePosition - _lastPointerPos;
                _lastPointerPos = UnityEngine.Input.mousePosition;
                OrbitBy(delta.x * orbitSensitivity, -delta.y * orbitSensitivity * 0.5f);
            }

            float scroll = UnityEngine.Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                ZoomBy(-scroll * zoomSensitivity);
            }

            // Touch pinch zoom
            if (UnityEngine.Input.touchCount == 2)
            {
                Touch t0 = UnityEngine.Input.GetTouch(0);
                Touch t1 = UnityEngine.Input.GetTouch(1);
                float prevDist = (t0.position - t0.deltaPosition - (t1.position - t1.deltaPosition)).magnitude;
                float currDist = (t0.position - t1.position).magnitude;
                ZoomBy((prevDist - currDist) * 0.03f);
            }
        }

        public void OrbitBy(float deltaYaw, float deltaPitch)
        {
            yawDeg += deltaYaw;
            pitchDeg = Mathf.Clamp(pitchDeg + deltaPitch, minPitchDeg, maxPitchDeg);
            ApplyTransform();
        }

        public void ZoomBy(float deltaDistance)
        {
            distance = Mathf.Clamp(distance + deltaDistance, minDistance, maxDistance);
            ApplyTransform();
        }

        public void ResetView()
        {
            yawDeg = 32f;
            pitchDeg = 14f;
            distance = 18f;
            ApplyTransform();
        }

        public void ApplyTransform()
        {
            if (targetAnchor == null) return;
            Quaternion rot = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            Vector3 focus = targetAnchor.position + targetOffset;
            transform.position = focus - (rot * Vector3.forward) * distance;
            transform.LookAt(focus);
        }
    }
}
