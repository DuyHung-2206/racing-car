using System;
using UnityEngine;

namespace NextSpeed.Track
{
    /// <summary>
    /// Sequential race checkpoint trigger preventing shortcut cheating.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private int checkpointIndex;

        public int CheckpointIndex => checkpointIndex;

        public event Action<int, Collider> OnCheckpointTriggered;

        public void Configure(int index)
        {
            checkpointIndex = index;
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            OnCheckpointTriggered?.Invoke(checkpointIndex, other);
        }
    }
}
