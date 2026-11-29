using NextSpeed.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NextSpeed.Input
{
    /// <summary>
    /// Temporary PLAN 02 diagnostic overlay to verify Input Actions without connecting to a vehicle.
    /// Toggle visibility with F1; toggle Player/UI ActionMap with F2.
    /// </summary>
    public sealed class InputDebugTester : MonoBehaviour
    {
        [SerializeField] private bool showOverlay = true;

        private int _driftCount;
        private int _nitroCount;
        private int _pauseCount;
        private int _cancelCount;
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;

        private void OnEnable()
        {
            if (InputManager.Instance == null)
            {
                return;
            }

            InputManager.Instance.OnDriftPerformed += HandleDrift;
            InputManager.Instance.OnNitroPerformed += HandleNitro;
            InputManager.Instance.OnPausePerformed += HandlePause;
            InputManager.Instance.OnUICancelPerformed += HandleCancel;
        }

        private void OnDisable()
        {
            if (InputManager.Instance == null)
            {
                return;
            }

            InputManager.Instance.OnDriftPerformed -= HandleDrift;
            InputManager.Instance.OnNitroPerformed -= HandleNitro;
            InputManager.Instance.OnPausePerformed -= HandlePause;
            InputManager.Instance.OnUICancelPerformed -= HandleCancel;
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                showOverlay = !showOverlay;
            }

            if (Keyboard.current.f2Key.wasPressedThisFrame && InputManager.Instance != null)
            {
                string nextMap = InputManager.Instance.ActiveMapName == InputManager.PlayerMapName
                    ? InputManager.UIMapName
                    : InputManager.PlayerMapName;
                InputManager.Instance.SwitchActionMap(nextMap);
            }
        }

        private void OnGUI()
        {
            if (!showOverlay)
            {
                return;
            }

            EnsureStyles();

            GUILayout.BeginArea(new Rect(16f, 16f, 380f, 250f), _boxStyle);
            GUILayout.Label("<b>NEXT SPEED — INPUT TESTER (PLAN 02)</b>", _labelStyle);
            GUILayout.Label("F1: Toggle Overlay | F2: Switch Player/UI Map", _labelStyle);

            if (InputManager.Instance == null || !InputManager.Instance.IsInitialized)
            {
                GUILayout.Label("InputManager: NOT INITIALIZED (Start from 00_Bootstrap)", _labelStyle);
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Active ActionMap: <b>{InputManager.Instance.ActiveMapName}</b>", _labelStyle);
            GUILayout.Label($"Accelerate (W/Up): {InputManager.Instance.AccelerateValue:F2}", _labelStyle);
            GUILayout.Label($"Brake (S/Down):    {InputManager.Instance.BrakeValue:F2}", _labelStyle);
            GUILayout.Label($"Steering (A/D):    {InputManager.Instance.SteeringValue:F2}", _labelStyle);
            GUILayout.Label($"Drift (Space):     {InputManager.Instance.IsDriftPressed} (Count: {_driftCount})", _labelStyle);
            GUILayout.Label($"Nitro (LShift):    {InputManager.Instance.IsNitroPressed} (Count: {_nitroCount})", _labelStyle);
            GUILayout.Label($"Pause/Cancel Hits: {_pauseCount} / {_cancelCount}", _labelStyle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Enable Player Map"))
            {
                InputManager.Instance.EnablePlayerInput();
            }

            if (GUILayout.Button("Enable UI Map"))
            {
                InputManager.Instance.EnableUIInput();
            }
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null && _labelStyle != null)
            {
                return;
            }

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10)
            };
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = 13
            };
        }

        private void HandleDrift() => _driftCount++;
        private void HandleNitro() => _nitroCount++;
        private void HandlePause() => _pauseCount++;
        private void HandleCancel() => _cancelCount++;
    }
}
