using System.Collections.Generic;
using UnityEngine;

namespace IndianRailSim.Train
{
    [System.Serializable]
    public struct TrackWaypoint
    {
        public Vector3 position;
        public float speedLimitKmh;
    }

    /// <summary>
    /// Scalable railway track path supporting straight segments, curves, gradients, and speed limits.
    /// </summary>
    public class TrackPath : MonoBehaviour
    {
        [SerializeField] private List<TrackWaypoint> waypoints = new List<TrackWaypoint>();
        [SerializeField] private float defaultSpeedLimitKmh = 130f;

        private readonly List<float> _cumulativeDistances = new List<float>();
        private float _totalLength;

        public float TotalLength => _totalLength;

        private void Awake()
        {
            RebuildLookup();
        }

        public void SetStraightTrack(Vector3 startPos, Vector3 direction, float lengthMeters, float speedLimitKmh = 130f)
        {
            waypoints.Clear();
            Vector3 dir = direction.normalized;
            waypoints.Add(new TrackWaypoint { position = startPos, speedLimitKmh = speedLimitKmh });
            waypoints.Add(new TrackWaypoint { position = startPos + dir * lengthMeters, speedLimitKmh = speedLimitKmh });
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            _cumulativeDistances.Clear();
            _totalLength = 0f;
            if (waypoints.Count == 0) return;

            _cumulativeDistances.Add(0f);
            for (int i = 1; i < waypoints.Count; i++)
            {
                _totalLength += Vector3.Distance(waypoints[i - 1].position, waypoints[i].position);
                _cumulativeDistances.Add(_totalLength);
            }
        }

        public void SampleAtDistance(float distance, out Vector3 position, out Quaternion rotation, out float gradientRadians, out float speedLimitKmh)
        {
            if (waypoints.Count < 2)
            {
                position = transform.position + Vector3.forward * distance;
                rotation = transform.rotation;
                gradientRadians = 0f;
                speedLimitKmh = defaultSpeedLimitKmh;
                return;
            }

            if (_cumulativeDistances.Count != waypoints.Count)
                RebuildLookup();

            float clamped = Mathf.Clamp(distance, 0f, _totalLength);
            int seg = 0;
            for (int i = 1; i < _cumulativeDistances.Count; i++)
            {
                if (clamped <= _cumulativeDistances[i] || i == _cumulativeDistances.Count - 1)
                {
                    seg = i - 1;
                    break;
                }
            }

            float d0 = _cumulativeDistances[seg];
            float d1 = _cumulativeDistances[seg + 1];
            float t = (d1 - d0) > 0.0001f ? (clamped - d0) / (d1 - d0) : 0f;

            Vector3 p0 = waypoints[seg].position;
            Vector3 p1 = waypoints[seg + 1].position;
            position = Vector3.Lerp(p0, p1, t);

            Vector3 tangent = (p1 - p0).normalized;
            rotation = tangent.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(tangent, Vector3.up) : Quaternion.identity;
            gradientRadians = Mathf.Asin(Mathf.Clamp(tangent.y, -1f, 1f));
            speedLimitKmh = waypoints[seg].speedLimitKmh > 0f ? waypoints[seg].speedLimitKmh : defaultSpeedLimitKmh;
        }
    }
}
