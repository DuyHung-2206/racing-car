using System;
using System.Collections.Generic;
using UnityEngine;

namespace NextSpeed.Track
{
    /// <summary>
    /// Aggregates track metadata, waypoint path, ordered checkpoints, and starting grid slots.
    /// </summary>
    public sealed class TrackManager : MonoBehaviour
    {
        [SerializeField] private TrackData trackData;
        [SerializeField] private TrackWaypointPath waypointPath;
        [SerializeField] private CheckpointTrigger[] checkpoints;
        [SerializeField] private Transform[] startGridSlots;

        public TrackData TrackData => trackData;
        public TrackWaypointPath WaypointPath => waypointPath;
        public IReadOnlyList<CheckpointTrigger> Checkpoints => checkpoints;
        public IReadOnlyList<Transform> StartGridSlots => startGridSlots;
        public int CheckpointCount => checkpoints != null ? checkpoints.Length : 0;

        public event Action<int, Collider> OnAnyCheckpointTriggered;

        private void OnEnable()
        {
            if (checkpoints == null) return;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] != null)
                {
                    checkpoints[i].OnCheckpointTriggered += HandleCheckpointTriggered;
                }
            }
        }

        private void OnDisable()
        {
            if (checkpoints == null) return;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] != null)
                {
                    checkpoints[i].OnCheckpointTriggered -= HandleCheckpointTriggered;
                }
            }
        }

        public void Configure(
            TrackData data,
            TrackWaypointPath path,
            CheckpointTrigger[] orderedCheckpoints,
            Transform[] gridSlots)
        {
            trackData = data;
            waypointPath = path;
            checkpoints = orderedCheckpoints;
            startGridSlots = gridSlots;
        }

        private void HandleCheckpointTriggered(int index, Collider other)
        {
            OnAnyCheckpointTriggered?.Invoke(index, other);
        }
    }
}
