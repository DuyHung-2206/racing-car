using NextSpeed.Vehicle.Core;
using NextSpeed.Vehicle.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Toggleable read-only debug telemetry HUD for 99_Test_Vehicle.unity.
    /// Reads VehicleController state without touching Rigidbody or physics.
    /// Toggle visibility with F3 or the Toggle button.
    /// </summary>
    public sealed class VehicleDebugHUD : MonoBehaviour
    {
        [Header("Target Vehicle (Read-Only Telemetry)")]
        [SerializeField] private VehicleController vehicleController;

        [Header("UI Elements")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button toggleButton;
        [SerializeField] private TMP_Text toggleButtonLabel;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text groundedText;
        [SerializeField] private TMP_Text steeringText;
        [SerializeField] private TMP_Text throttleText;
        [SerializeField] private TMP_Text brakeText;
        [SerializeField] private TMP_Text velocityText;

        private bool _isVisible = true;

        private void Awake()
        {
            if (vehicleController == null)
            {
                vehicleController = FindFirstObjectByType<VehicleController>();
            }

            ApplyVisibility();
        }

        private void OnEnable()
        {
            if (toggleButton != null)
            {
                toggleButton.onClick.AddListener(ToggleVisibility);
            }
        }

        private void OnDisable()
        {
            if (toggleButton != null)
            {
                toggleButton.onClick.RemoveListener(ToggleVisibility);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                ToggleVisibility();
            }

            if (!_isVisible || vehicleController == null)
            {
                return;
            }

            UpdateLabels();
        }

        public void SetVehicle(VehicleController controller)
        {
            vehicleController = controller;
        }

        public void ToggleVisibility()
        {
            _isVisible = !_isVisible;
            ApplyVisibility();
        }

        public void SetVisible(bool visible)
        {
            _isVisible = visible;
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(_isVisible);
            }

            if (toggleButtonLabel != null)
            {
                toggleButtonLabel.SetText(_isVisible ? "HIDE DEBUG (F3)" : "SHOW DEBUG (F3)");
            }
        }

        private void UpdateLabels()
        {
            float speedKmh = vehicleController.ForwardSpeedKmh;
            VehicleControlInput input = vehicleController.CurrentInput;
            Vector3 vel = vehicleController.LinearVelocity;

            if (speedText != null)
            {
                speedText.SetText("{0:0} KM/H", Mathf.Abs(speedKmh));
            }

            if (stateText != null)
            {
                stateText.text = $"STATE: {vehicleController.MotionState}";
            }

            if (groundedText != null)
            {
                int wheels = vehicleController.GroundedWheelCount;
                groundedText.text = vehicleController.IsGrounded
                    ? $"GROUNDED: YES ({wheels}/4)"
                    : "GROUNDED: AIRBORNE (0/4)";
            }

            if (steeringText != null)
            {
                steeringText.SetText("STEER: {0:0.00} ({1:0.0} deg)", input.Steer, vehicleController.CurrentSteerAngle);
            }

            if (throttleText != null)
            {
                throttleText.SetText("ACCEL: {0:0.00}", input.Throttle);
            }

            if (brakeText != null)
            {
                brakeText.SetText("BRAKE: {0:0.00}", input.Brake);
            }

            if (velocityText != null)
            {
                velocityText.SetText("VEL: ({0:0.0}, {1:0.0}, {2:0.0}) m/s", vel.x, vel.y, vel.z);
            }
        }
    }
}
