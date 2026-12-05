using System.Collections.Generic;
using UnityEngine;
using IndianRailSim.Track;

namespace IndianRailSim.Train
{
    /// <summary>
    /// Advances the train along a continuous route of TrackSpline segments (with TrackJunction branch support)
    /// or a fallback TrackPath, placing every coupled vehicle with bogie-aligned curve articulation.
    /// </summary>
    public class TrainMovementController : MonoBehaviour
    {
        [Header("Spline Track Route")]
        [SerializeField] private TrackSpline startingSpline;
        [SerializeField] private List<TrackSpline> routeSplines = new List<TrackSpline>();
        [SerializeField] private float splineConnectionToleranceMeters = 0.75f;
        [SerializeField] private bool autoBuildRouteOnAwake = true;

        [Header("Legacy Fallback")]
        [SerializeField] private TrackPath trackPath;

        [Header("Position State")]
        [SerializeField] private float leadDistanceMeters = 120f;

        private readonly List<float> _splineStartDistances = new List<float>();

        public float LeadDistanceMeters => leadDistanceMeters;
        public float TotalRouteLength { get; private set; }
        public float LastTravelDeltaMeters { get; private set; }
        public float CurrentGradientRadians { get; private set; }
        public float CurrentSpeedLimitKmh { get; private set; } = 130f;
        public TrackSpline CurrentLeadSpline { get; private set; }
        public IReadOnlyList<TrackSpline> RouteSplines => routeSplines;

        public bool HasStopTarget { get; private set; }
        public float TargetStopDistanceMeters { get; private set; }
        public float DistanceToStopTarget => TargetStopDistanceMeters - leadDistanceMeters;

        private void Awake()
        {
            if (autoBuildRouteOnAwake && startingSpline != null && routeSplines.Count == 0)
            {
                BuildRouteFromSpline(startingSpline);
            }
            else if (routeSplines.Count > 0)
            {
                RecalculateRouteLengths();
            }
        }

        public void SetTrack(TrackPath path, float initialLeadDistance)
        {
            trackPath = path;
            leadDistanceMeters = initialLeadDistance;
            LastTravelDeltaMeters = 0f;
        }

        public void SetTrackRoute(TrackSpline startSpline, float initialLeadDistance)
        {
            startingSpline = startSpline;
            leadDistanceMeters = initialLeadDistance;
            LastTravelDeltaMeters = 0f;
            BuildRouteFromSpline(startSpline);
        }

        public void SetTrackRoute(IEnumerable<TrackSpline> explicitRoute, float initialLeadDistance)
        {
            routeSplines.Clear();
            if (explicitRoute != null)
            {
                foreach (var s in explicitRoute)
                {
                    if (s != null) routeSplines.Add(s);
                }
            }
            startingSpline = routeSplines.Count > 0 ? routeSplines[0] : null;
            leadDistanceMeters = initialLeadDistance;
            LastTravelDeltaMeters = 0f;
            RecalculateRouteLengths();
        }

        /// <summary>
        /// Selects a branch on a TrackJunction and refreshes the active spline route.
        /// </summary>
        public void SetJunctionRoute(TrackJunction junction, TurnoutDirection direction)
        {
            if (junction == null) return;
            junction.activeRoute = direction;
            if (startingSpline != null)
                BuildRouteFromSpline(startingSpline);
        }

        /// <summary>
        /// Walks connected TrackSplines starting from startSpline using TrackJunctions and endpoint proximity.
        /// </summary>
        public void BuildRouteFromSpline(TrackSpline startSpline, int maxSegments = 256)
        {
            routeSplines.Clear();
            if (startSpline == null)
            {
                TotalRouteLength = 0f;
                return;
            }

            TrackSpline[] allSplines = FindObjectsByType<TrackSpline>(FindObjectsSortMode.None);
            var visited = new HashSet<TrackSpline>();
            TrackSpline current = startSpline;

            while (current != null && routeSplines.Count < maxSegments && !visited.Contains(current))
            {
                visited.Add(current);
                if (current.TotalLength <= 0.001f)
                    current.BakeSpline();

                routeSplines.Add(current);

                TrackSpline next = null;
                if (current.endJunction != null)
                {
                    next = current.endJunction.GetActiveBranch();
                }

                if (next == null)
                {
                    current.SampleAtDistance(current.TotalLength, out Vector3 endPos, out _, out _);
                    float bestDist = splineConnectionToleranceMeters;

                    for (int i = 0; i < allSplines.Length; i++)
                    {
                        TrackSpline candidate = allSplines[i];
                        if (candidate == null || visited.Contains(candidate)) continue;
                        if (candidate.TotalLength <= 0.001f)
                            candidate.BakeSpline();

                        candidate.SampleAtDistance(0f, out Vector3 candStart, out _, out _);
                        float d = Vector3.Distance(endPos, candStart);
                        if (d <= bestDist)
                        {
                            // If this candidate belongs to a TrackJunction, respect the junction's active branch
                            var parentJunction = candidate.GetComponentInParent<TrackJunction>();
                            if (parentJunction != null)
                            {
                                TrackSpline activeBranch = parentJunction.GetActiveBranch();
                                if (activeBranch != null && !visited.Contains(activeBranch))
                                {
                                    bestDist = d;
                                    next = activeBranch;
                                    continue;
                                }
                            }

                            bestDist = d;
                            next = candidate;
                        }
                    }
                }

                current = next;
            }

            RecalculateRouteLengths();
        }

        public void RecalculateRouteLengths()
        {
            _splineStartDistances.Clear();
            TotalRouteLength = 0f;

            for (int i = 0; i < routeSplines.Count; i++)
            {
                TrackSpline s = routeSplines[i];
                if (s == null) continue;
                if (s.TotalLength <= 0.001f)
                    s.BakeSpline();

                _splineStartDistances.Add(TotalRouteLength);
                TotalRouteLength += s.TotalLength;
            }
        }

        public void SetTargetStopDistance(float distanceMeters)
        {
            HasStopTarget = true;
            TargetStopDistanceMeters = Mathf.Clamp(distanceMeters, 0f, TotalRouteLength > 0f ? TotalRouteLength : distanceMeters);
        }

        public void ClearTargetStopDistance()
        {
            HasStopTarget = false;
        }

        /// <summary>
        /// Computes a smooth service-brake demand (0..1) to stop accurately at TargetStopDistanceMeters.
        /// </summary>
        public float ComputeAutoStopBrake01(float speedMs, float nominalServiceDecelMs2 = 0.75f)
        {
            if (!HasStopTarget) return 0f;

            float remaining = TargetStopDistanceMeters - leadDistanceMeters;
            float absSpeed = Mathf.Abs(speedMs);

            if (remaining <= 0.15f)
                return 1f;

            if (absSpeed < 0.05f)
                return remaining < 1.0f ? 0.6f : 0f;

            // Only brake when moving toward the target
            if (Mathf.Sign(speedMs) != Mathf.Sign(remaining))
                return 0f;

            float requiredDecel = (absSpeed * absSpeed) / (2f * Mathf.Max(0.2f, Mathf.Abs(remaining)));
            float ratio = requiredDecel / Mathf.Max(0.1f, nominalServiceDecelMs2);

            if (ratio < 0.35f) return 0f;
            return Mathf.Clamp01(ratio);
        }

        public void AdvanceAndPlace(float speedMs, float dt, IReadOnlyList<TrainVehicle> vehicles)
        {
            if (vehicles == null || vehicles.Count == 0)
            {
                LastTravelDeltaMeters = 0f;
                return;
            }

            if (routeSplines.Count > 0)
            {
                AdvanceOnSplineRoute(speedMs, dt, vehicles);
            }
            else if (trackPath != null)
            {
                AdvanceOnLegacyTrackPath(speedMs, dt, vehicles);
            }
            else
            {
                LastTravelDeltaMeters = 0f;
            }
        }

        private void AdvanceOnSplineRoute(float speedMs, float dt, IReadOnlyList<TrainVehicle> vehicles)
        {
            if (TotalRouteLength <= 0.001f)
                RecalculateRouteLengths();

            float prevDist = leadDistanceMeters;
            leadDistanceMeters = Mathf.Clamp(leadDistanceMeters + speedMs * dt, 0f, TotalRouteLength);
            LastTravelDeltaMeters = leadDistanceMeters - prevDist;

            SampleRouteAtDistance(leadDistanceMeters, out _, out _, out float grad, out float limit, out TrackSpline leadSpline);
            CurrentGradientRadians = grad;
            CurrentSpeedLimitKmh = limit;
            CurrentLeadSpline = leadSpline;

            PlaceVehiclesOnSplineRoute(vehicles);
        }

        public void PlaceVehiclesOnSplineRoute(IReadOnlyList<TrainVehicle> vehicles)
        {
            if (routeSplines.Count == 0 || vehicles == null) return;

            SampleRouteAtDistance(leadDistanceMeters, out _, out _, out float grad, out float limit, out TrackSpline leadSpline);
            CurrentGradientRadians = grad;
            CurrentSpeedLimitKmh = limit;
            CurrentLeadSpline = leadSpline;

            for (int i = 0; i < vehicles.Count; i++)
            {
                TrainVehicle v = vehicles[i];
                if (v == null) continue;

                float centerDist = leadDistanceMeters - v.distanceOffsetFromLead;

                if (v.bogies != null && v.bogies.Count >= 2 && v.bogieOffsetsZ != null && v.bogieOffsetsZ.Count >= 2)
                {
                    float off0 = v.bogieOffsetsZ[0];
                    float off1 = v.bogieOffsetsZ[1];
                    float frontOff = Mathf.Max(off0, off1);
                    float rearOff = Mathf.Min(off0, off1);

                    SampleRouteAtDistance(centerDist + frontOff, out Vector3 frontPos, out Quaternion frontRot, out _, out _, out _);
                    SampleRouteAtDistance(centerDist + rearOff, out Vector3 rearPos, out Quaternion rearRot, out _, out _, out _);

                    Vector3 bodyPos = (frontPos + rearPos) * 0.5f;
                    Vector3 chord = frontPos - rearPos;
                    Quaternion bodyRot = chord.sqrMagnitude > 0.001f
                        ? Quaternion.LookRotation(chord.normalized, Vector3.up)
                        : frontRot;

                    v.ApplyPlacement(bodyPos, bodyRot);
                    v.ApplyBogieRotation(0, off0 >= off1 ? frontRot : rearRot);
                    v.ApplyBogieRotation(1, off0 >= off1 ? rearRot : frontRot);
                }
                else
                {
                    SampleRouteAtDistance(centerDist, out Vector3 pos, out Quaternion rot, out _, out _, out _);
                    v.ApplyPlacement(pos, rot);
                }
            }
        }

        public void SampleRouteAtDistance(
            float distance,
            out Vector3 position,
            out Quaternion rotation,
            out float gradientRadians,
            out float speedLimitKmh,
            out TrackSpline owningSpline)
        {
            if (routeSplines.Count == 0)
            {
                position = transform.position;
                rotation = transform.rotation;
                gradientRadians = 0f;
                speedLimitKmh = 130f;
                owningSpline = null;
                return;
            }

            if (distance < 0f)
            {
                TrackSpline first = routeSplines[0];
                first.SampleAtDistance(0f, out Vector3 startPos, out Quaternion startRot, out float startGrad);
                Vector3 fwd = startRot * Vector3.forward;
                position = startPos + fwd * distance;
                rotation = startRot;
                gradientRadians = startGrad;
                speedLimitKmh = first.speedLimitKmh;
                owningSpline = first;
                return;
            }

            if (distance > TotalRouteLength)
            {
                TrackSpline last = routeSplines[routeSplines.Count - 1];
                last.SampleAtDistance(last.TotalLength, out Vector3 endPos, out Quaternion endRot, out float endGrad);
                Vector3 fwd = endRot * Vector3.forward;
                position = endPos + fwd * (distance - TotalRouteLength);
                rotation = endRot;
                gradientRadians = endGrad;
                speedLimitKmh = last.speedLimitKmh;
                owningSpline = last;
                return;
            }

            int idx = routeSplines.Count - 1;
            for (int i = 0; i < _splineStartDistances.Count; i++)
            {
                float start = _splineStartDistances[i];
                float end = start + routeSplines[i].TotalLength;
                if (distance <= end || i == routeSplines.Count - 1)
                {
                    idx = i;
                    break;
                }
            }

            owningSpline = routeSplines[idx];
            float localDist = distance - _splineStartDistances[idx];
            owningSpline.SampleAtDistance(localDist, out position, out rotation, out gradientRadians);
            speedLimitKmh = owningSpline.speedLimitKmh > 0f ? owningSpline.speedLimitKmh : 130f;
        }

        private void AdvanceOnLegacyTrackPath(float speedMs, float dt, IReadOnlyList<TrainVehicle> vehicles)
        {
            float prevDist = leadDistanceMeters;
            leadDistanceMeters = Mathf.Clamp(leadDistanceMeters + speedMs * dt, 0f, trackPath.TotalLength);
            LastTravelDeltaMeters = leadDistanceMeters - prevDist;

            trackPath.SampleAtDistance(leadDistanceMeters, out _, out _, out float grad, out float limit);
            CurrentGradientRadians = grad;
            CurrentSpeedLimitKmh = limit;

            for (int i = 0; i < vehicles.Count; i++)
            {
                TrainVehicle v = vehicles[i];
                if (v == null) continue;
                float d = Mathf.Max(0f, leadDistanceMeters - v.distanceOffsetFromLead);
                trackPath.SampleAtDistance(d, out Vector3 pos, out Quaternion rot, out _, out _);
                v.ApplyPlacement(pos, rot);
            }
        }
    }
}
