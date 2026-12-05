using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Track
{
    /// <summary>
    /// Cubic Hermite / Catmull-Rom spline representing a continuous Indian Broad Gauge (1676 mm) track segment.
    /// Provides arc-length distance, tangent direction, gradient, and junction connectivity.
    /// </summary>
    public class TrackSpline : MonoBehaviour
    {
        public const float BroadGaugeMeters = 1.676f;
        public const float DoubleTrackSpacingMeters = 5.30f;

        [Header("Spline Control Points (Local Space)")]
        public List<Vector3> controlPoints = new List<Vector3>
        {
            Vector3.zero,
            new Vector3(0f, 0f, 50f),
            new Vector3(0f, 0f, 100f)
        };

        [Header("Track Metadata")]
        public float speedLimitKmh = 130f;
        public TrackJunction startJunction;
        public TrackJunction endJunction;

        private readonly List<Vector3> _bakedPoints = new List<Vector3>();
        private readonly List<float> _cumulativeDist = new List<float>();

        public float TotalLength { get; private set; }

        private void Awake()
        {
            BakeSpline();
        }

        public void BakeSpline(int samplesPerSegment = 20)
        {
            _bakedPoints.Clear();
            _cumulativeDist.Clear();
            TotalLength = 0f;

            if (controlPoints == null || controlPoints.Count < 2) return;

            for (int i = 0; i < controlPoints.Count - 1; i++)
            {
                Vector3 p0 = controlPoints[Mathf.Max(0, i - 1)];
                Vector3 p1 = controlPoints[i];
                Vector3 p2 = controlPoints[i + 1];
                Vector3 p3 = controlPoints[Mathf.Min(controlPoints.Count - 1, i + 2)];

                int steps = (i == controlPoints.Count - 2) ? samplesPerSegment + 1 : samplesPerSegment;
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)samplesPerSegment;
                    Vector3 localPos = CatmullRom(p0, p1, p2, p3, t);
                    Vector3 worldPos = transform.TransformPoint(localPos);

                    if (_bakedPoints.Count > 0)
                        TotalLength += Vector3.Distance(_bakedPoints[_bakedPoints.Count - 1], worldPos);

                    _bakedPoints.Add(worldPos);
                    _cumulativeDist.Add(TotalLength);
                }
            }
        }

        public void SampleAtDistance(float distance, out Vector3 position, out Quaternion rotation, out float gradientRadians)
        {
            if (_bakedPoints.Count < 2)
                BakeSpline();

            if (_bakedPoints.Count < 2)
            {
                position = transform.position;
                rotation = transform.rotation;
                gradientRadians = 0f;
                return;
            }

            float clamped = Mathf.Clamp(distance, 0f, TotalLength);
            int idx = 0;
            for (int i = 1; i < _cumulativeDist.Count; i++)
            {
                if (clamped <= _cumulativeDist[i] || i == _cumulativeDist.Count - 1)
                {
                    idx = i - 1;
                    break;
                }
            }

            float d0 = _cumulativeDist[idx];
            float d1 = _cumulativeDist[idx + 1];
            float t = (d1 - d0) > 0.0001f ? (clamped - d0) / (d1 - d0) : 0f;

            position = Vector3.Lerp(_bakedPoints[idx], _bakedPoints[idx + 1], t);
            Vector3 dir = (_bakedPoints[idx + 1] - _bakedPoints[idx]).normalized;
            rotation = dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir, Vector3.up) : transform.rotation;
            gradientRadians = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f));
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }
    }
}
