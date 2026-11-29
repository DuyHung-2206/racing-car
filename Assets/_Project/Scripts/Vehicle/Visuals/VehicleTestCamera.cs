using UnityEngine;

namespace NextSpeed.Vehicle.Visuals
{
    /// <summary>
    /// Minimal temporary follow camera for 99_Test_Vehicle.unity only.
    /// Will be replaced by Cinemachine 3.x Chase Camera in PLAN 04.
    /// </summary>
    public sealed class VehicleTestCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 2.6f, -6.4f);
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.0f, 4.0f);
        [Min(1f)]
        [SerializeField] private float positionSmoothing = 10f;
        [Min(1f)]
        [SerializeField] private float rotationSmoothing = 12f;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPos = target.TransformPoint(localOffset);
            transform.position = Vector3.Lerp(transform.position, desiredPos, positionSmoothing * Time.deltaTime);

            Vector3 lookPoint = target.TransformPoint(lookOffset);
            Vector3 lookDir = lookPoint - transform.position;
            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, rotationSmoothing * Time.deltaTime);
            }
        }
    }
}
