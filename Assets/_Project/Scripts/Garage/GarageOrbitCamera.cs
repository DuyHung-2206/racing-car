using UnityEngine;
using UnityEngine.InputSystem;

namespace NextSpeed.Garage
{
    /// <summary>
    /// Smooth 360-degree mouse-drag and idle orbit camera for 02_Garage showroom.
    /// </summary>
    public sealed class GarageOrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform targetPivot;
        [SerializeField] private float distance = 6.2f;
        [SerializeField] private float height = 1.65f;
        [SerializeField] private float dragSensitivity = 0.25f;
        [SerializeField] private float idleYawSpeed = 12f;

        private float _yaw = 145f;
        private float _pitch = 12f;

        public void SetTarget(Transform target)
        {
            targetPivot = target;
        }

        private void LateUpdate()
        {
            if (targetPivot == null) return;

            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _yaw += delta.x * dragSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * dragSensitivity * 0.6f, 4f, 34f);
            }
            else
            {
                _yaw += idleYawSpeed * Time.deltaTime;
            }

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredPos = targetPivot.position + Vector3.up * 0.65f + rot * new Vector3(0f, 0f, -distance);
            desiredPos.y = Mathf.Max(targetPivot.position.y + 0.65f, desiredPos.y + (height - 1.5f) * 0.25f);

            transform.position = Vector3.Lerp(transform.position, desiredPos, 10f * Time.deltaTime);
            transform.LookAt(targetPivot.position + Vector3.up * 0.65f);
        }
    }
}
