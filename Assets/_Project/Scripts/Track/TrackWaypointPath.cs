using System.Collections.Generic;
using UnityEngine;

namespace NextSpeed.Track
{
    /// <summary>
    /// Closed-loop waypoint spline providing arc-length progress, look-ahead targets,
    /// curvature preview, and safe respawn poses along the centerline.
    /// </summary>
    public sealed class TrackWaypointPath : MonoBehaviour
    {
        [SerializeField] private Vector3[] waypoints;
        [SerializeField] private float trackHalfWidth = 10f;

        private float[] _cumulativeDistances;
        private float _totalLength;

        public int WaypointCount => waypoints != null ? waypoints.Length : 0;
        public float TotalLength => _totalLength;
        public float TrackHalfWidth => trackHalfWidth;

        private void Awake()
        {
            RebuildLookup();
        }

        public void SetWaypoints(List<Vector3> points, float halfWidth = 10f)
        {
            waypoints = points != null ? points.ToArray() : new Vector3[0];
            trackHalfWidth = Mathf.Max(4f, halfWidth);
            RebuildLookup();
        }

        public void RebuildLookup()
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                _cumulativeDistances = new float[0];
                _totalLength = 1f;
                return;
            }

            _cumulativeDistances = new float[waypoints.Length + 1];
            _cumulativeDistances[0] = 0f;
            float sum = 0f;

            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector3 a = waypoints[i];
                Vector3 b = waypoints[(i + 1) % waypoints.Length];
                sum += Vector3.Distance(a, b);
                _cumulativeDistances[i + 1] = sum;
            }

            _totalLength = Mathf.Max(1f, sum);
        }

        public Vector3 GetWaypoint(int index)
        {
            if (waypoints == null || waypoints.Length == 0) return Vector3.zero;
            int wrapped = ((index % waypoints.Length) + waypoints.Length) % waypoints.Length;
            return waypoints[wrapped];
        }

        public Vector3 GetTangent(int index)
        {
            if (waypoints == null || waypoints.Length < 2) return Vector3.forward;
            Vector3 a = GetWaypoint(index);
            Vector3 b = GetWaypoint(index + 1);
            Vector3 dir = b - a;
            return dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
        }

        public int FindClosestWaypointIndex(Vector3 worldPos)
        {
            if (waypoints == null || waypoints.Length == 0) return 0;

            int bestIndex = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                float sqr = (waypoints[i] - worldPos).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        /// <summary>
        /// Computes normalized distance [0..1) along the closed loop based on nearest segment projection.
        /// </summary>
        public float ComputeNormalizedProgress(Vector3 worldPos, out int nearestSegmentIndex)
        {
            if (_cumulativeDistances == null || _cumulativeDistances.Length < 2)
            {
                RebuildLookup();
            }

            nearestSegmentIndex = 0;
            if (waypoints == null || waypoints.Length < 2)
            {
                return 0f;
            }

            float bestDistSqr = float.MaxValue;
            float bestArcDist = 0f;

            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector3 a = waypoints[i];
                Vector3 b = waypoints[(i + 1) % waypoints.Length];
                Vector3 ab = b - a;
                float lenSqr = ab.sqrMagnitude;
                float t = lenSqr > 0.0001f ? Mathf.Clamp01(Vector3.Dot(worldPos - a, ab) / lenSqr) : 0f;
                Vector3 proj = a + ab * t;
                float distSqr = (worldPos - proj).sqrMagnitude;

                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    nearestSegmentIndex = i;
                    float segLen = Mathf.Sqrt(lenSqr);
                    bestArcDist = _cumulativeDistances[i] + segLen * t;
                }
            }

            return Mathf.Clamp01(bestArcDist / _totalLength);
        }

        public Vector3 GetLookAheadTarget(Vector3 worldPos, float lookAheadMeters, float lateralOffset, out float upcomingTurnAngleDeg)
        {
            upcomingTurnAngleDeg = 0f;
            if (waypoints == null || waypoints.Length < 2)
            {
                return worldPos + Vector3.forward * lookAheadMeters;
            }

            ComputeNormalizedProgress(worldPos, out int segIdx);

            float remaining = lookAheadMeters;
            int idx = segIdx;
            Vector3 cursor = worldPos;

            for (int safety = 0; safety < waypoints.Length; safety++)
            {
                Vector3 next = GetWaypoint(idx + 1);
                float dist = Vector3.Distance(cursor, next);
                if (dist >= remaining)
                {
                    Vector3 tangent = GetTangent(idx);
                    Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                    Vector3 pointOnLine = Vector3.MoveTowards(cursor, next, remaining);

                    // Preview corner sharpness 2-3 segments further ahead
                    Vector3 aheadTangent = GetTangent(idx + 2);
                    upcomingTurnAngleDeg = Vector3.Angle(tangent, aheadTangent);

                    float clampedLat = Mathf.Clamp(lateralOffset, -(trackHalfWidth - 2.5f), trackHalfWidth - 2.5f);
                    return pointOnLine + right * clampedLat;
                }

                remaining -= dist;
                cursor = next;
                idx = (idx + 1) % waypoints.Length;
            }

            return GetWaypoint(segIdx + 1);
        }

        public void GetSafeRespawnPose(Vector3 worldPos, out Vector3 respawnPos, out Quaternion respawnRot)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                respawnPos = worldPos + Vector3.up * 0.5f;
                respawnRot = Quaternion.identity;
                return;
            }

            ComputeNormalizedProgress(worldPos, out int segIdx);
            Vector3 a = GetWaypoint(segIdx);
            Vector3 tangent = GetTangent(segIdx);

            respawnPos = a + Vector3.up * 0.35f;
            respawnRot = Quaternion.LookRotation(new Vector3(tangent.x, 0f, tangent.z).normalized, Vector3.up);
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null || waypoints.Length < 2) return;
            Gizmos.color = Color.green;
            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector3 a = waypoints[i];
                Vector3 b = waypoints[(i + 1) % waypoints.Length];
                Gizmos.DrawLine(a + Vector3.up * 0.5f, b + Vector3.up * 0.5f);
            }
        }
    }
}
