using NextSpeed.Core;
using NextSpeed.Nitro;
using NextSpeed.Race;
using NextSpeed.Vehicle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Modern Futuristic Race HUD displaying Speedometer, 3-tier Nitro Meter with Perfect Window,
    /// Position, Lap, Race Timer, Drift Feedback, Stunt/Knockdown/Wrong-Way Callouts, and Elimination timer.
    /// </summary>
    public sealed class RaceHUDController : MonoBehaviour
    {
        private static readonly Color AmberColor = new Color(1.00f, 0.62f, 0.00f, 1f);
        private static readonly Color CyanColor = new Color(0.00f, 0.90f, 1.00f, 1f);
        private static readonly Color MagentaColor = new Color(0.84f, 0.00f, 0.98f, 1f);
        private static readonly Color LimeColor = new Color(0.22f, 1.00f, 0.08f, 1f);
        private static readonly Color CrimsonColor = new Color(1.00f, 0.16f, 0.33f, 1f);

        [Header("Race Reference")]
        [SerializeField] private RaceManager raceManager;

        [Header("HUD Elements")]
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text positionText;
        [SerializeField] private TMP_Text lapText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text calloutText;
        [SerializeField] private TMP_Text driftFeedbackText;
        [SerializeField] private TMP_Text eliminationTimerText;
        [SerializeField] private GameObject wrongWayBanner;

        [Header("Nitro Meter")]
        [SerializeField] private Image nitroFillImage;
        [SerializeField] private RectTransform perfectWindowRect;
        [SerializeField] private TMP_Text nitroPercentText;
        [SerializeField] private Image speedLinesOverlay;

        private float _calloutTimer;
        private int _lastDisplayedSpeed = -1;

        private void Awake()
        {
            if (raceManager == null) raceManager = FindAnyObjectByType<RaceManager>();
            if (wrongWayBanner != null) wrongWayBanner.SetActive(false);
            if (calloutText != null) calloutText.text = string.Empty;
            if (driftFeedbackText != null) driftFeedbackText.gameObject.SetActive(false);
            if (perfectWindowRect != null) perfectWindowRect.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (raceManager != null)
            {
                raceManager.OnCountdownTextChanged += HandleCountdownChanged;
                raceManager.OnWrongWayChanged += HandleWrongWayChanged;
                raceManager.OnRaceCompleted += HandleRaceCompleted;
            }

            GameEvents.OnNitroTierChanged += HandleNitroTierChanged;
            GameEvents.OnStuntCompleted += HandleStuntCompleted;
            GameEvents.OnKnockdown += HandleKnockdown;
            GameEvents.OnRaceCallout += ShowCallout;
        }

        private void OnDisable()
        {
            if (raceManager != null)
            {
                raceManager.OnCountdownTextChanged -= HandleCountdownChanged;
                raceManager.OnWrongWayChanged -= HandleWrongWayChanged;
                raceManager.OnRaceCompleted -= HandleRaceCompleted;
            }

            GameEvents.OnNitroTierChanged -= HandleNitroTierChanged;
            GameEvents.OnStuntCompleted -= HandleStuntCompleted;
            GameEvents.OnKnockdown -= HandleKnockdown;
            GameEvents.OnRaceCallout -= ShowCallout;
        }

        private void Update()
        {
            if (raceManager == null) return;

            UpdateTimerAndRank();
            UpdatePlayerTelemetry();

            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.deltaTime;
                if (_calloutTimer <= 0f && calloutText != null)
                {
                    calloutText.text = string.Empty;
                }
            }
        }

        private void UpdateTimerAndRank()
        {
            if (timerText != null)
            {
                float t = raceManager.RaceTimerSec;
                int mins = Mathf.FloorToInt(t / 60f);
                float secs = t - mins * 60f;
                timerText.SetText("{0:00}:{1:00.00}", mins, secs);
            }

            RaceParticipant player = raceManager.PlayerParticipant;
            if (player != null)
            {
                if (positionText != null)
                {
                    positionText.SetText("POS {0} / {1}", (float)player.CurrentRank, (float)raceManager.Standings.Count);
                }

                if (lapText != null)
                {
                    lapText.SetText("LAP {0} / {1}", (float)player.CurrentLap, (float)player.TotalLaps);
                }
            }

            if (eliminationTimerText != null)
            {
                bool showElim = raceManager.IsEliminationMode;
                if (eliminationTimerText.gameObject.activeSelf != showElim)
                {
                    eliminationTimerText.gameObject.SetActive(showElim);
                }

                if (showElim)
                {
                    eliminationTimerText.SetText("ELIM IN {0:0.0}s", Mathf.Max(0f, raceManager.EliminationTimerSec));
                }
            }
        }

        private void UpdatePlayerTelemetry()
        {
            VehicleController player = raceManager.PlayerVehicle;
            if (player == null) return;

            int roundedSpeed = Mathf.RoundToInt(Mathf.Abs(player.ForwardSpeedKmh));
            if (speedText != null && roundedSpeed != _lastDisplayedSpeed)
            {
                _lastDisplayedSpeed = roundedSpeed;
                speedText.SetText("{0}", roundedSpeed);
            }

            NitroSystem nitro = player.Nitro;
            if (nitro != null)
            {
                if (nitroFillImage != null)
                {
                    nitroFillImage.fillAmount = nitro.NormalizedNitro;
                    nitroFillImage.color = nitro.ActiveTier switch
                    {
                        NitroTier.Perfect => CyanColor,
                        NitroTier.Shockwave => MagentaColor,
                        NitroTier.Normal => AmberColor,
                        _ => nitro.CurrentNitro >= NitroSystem.ShockwaveThreshold ? MagentaColor : AmberColor
                    };
                }

                if (nitroPercentText != null)
                {
                    nitroPercentText.SetText("{0}%", Mathf.RoundToInt(nitro.CurrentNitro));
                }

                if (perfectWindowRect != null)
                {
                    bool showWin = nitro.HasPerfectWindow;
                    if (perfectWindowRect.gameObject.activeSelf != showWin)
                    {
                        perfectWindowRect.gameObject.SetActive(showWin);
                    }

                    if (showWin)
                    {
                        perfectWindowRect.anchorMin = new Vector2(nitro.PerfectWindowMin / 100f, 0f);
                        perfectWindowRect.anchorMax = new Vector2(nitro.PerfectWindowMax / 100f, 1f);
                        perfectWindowRect.offsetMin = Vector2.zero;
                        perfectWindowRect.offsetMax = Vector2.zero;
                    }
                }
            }

            if (driftFeedbackText != null && player.Drift != null)
            {
                bool drifting = player.Drift.IsDrifting;
                if (driftFeedbackText.gameObject.activeSelf != drifting)
                {
                    driftFeedbackText.gameObject.SetActive(drifting);
                }

                if (drifting)
                {
                    driftFeedbackText.SetText("DRIFTING  {0:0}m  (+{1:0} NITRO)", player.Drift.AccumulatedDriftMeters, player.Drift.AccumulatedNitroEarned);
                }
            }

            if (speedLinesOverlay != null)
            {
                float ratio = Mathf.Clamp01((Mathf.Abs(player.ForwardSpeedKmh) - 180f) / 140f);
                float nitroAlpha = (nitro != null && nitro.IsActive) ? 0.14f : 0f;
                Color c = speedLinesOverlay.color;
                c.a = Mathf.Lerp(c.a, Mathf.Clamp01(ratio * 0.22f + nitroAlpha), 8f * Time.deltaTime);
                speedLinesOverlay.color = c;
            }
        }

        private void HandleCountdownChanged(string text)
        {
            if (countdownText == null) return;
            countdownText.text = text;
            countdownText.color = text == "GO!" ? LimeColor : CyanColor;
        }

        private void HandleWrongWayChanged(bool wrongWay)
        {
            if (wrongWayBanner != null) wrongWayBanner.SetActive(wrongWay);
        }

        private void HandleRaceCompleted(RaceCompletionReport _)
        {
            gameObject.SetActive(false);
        }

        private void HandleNitroTierChanged(int vehicleId, NitroTier tier)
        {
            if (raceManager?.PlayerVehicle == null || raceManager.PlayerVehicle.GetEntityId().GetHashCode() != vehicleId) return;
            if (tier == NitroTier.Perfect) ShowCallout("PERFECT NITRO!", CyanColor);
            else if (tier == NitroTier.Shockwave) ShowCallout("SHOCKWAVE!", MagentaColor);
        }

        private void HandleStuntCompleted(int vehicleId, StuntType stunt, float bonus)
        {
            if (raceManager?.PlayerVehicle == null || raceManager.PlayerVehicle.GetEntityId().GetHashCode() != vehicleId) return;
            switch (stunt)
            {
                case StuntType.BarrelRoll:
                    ShowCallout($"BARREL ROLL! +{bonus:0} NITRO", LimeColor);
                    break;
                case StuntType.Spin360:
                    ShowCallout($"360 SPIN! +{bonus:0} NITRO", CyanColor);
                    break;
                case StuntType.RampJump:
                    ShowCallout($"AIR JUMP +{bonus:0} NITRO", AmberColor);
                    break;
            }
        }

        private void HandleKnockdown(int attackerId, int victimId, Vector3 _)
        {
            if (raceManager?.PlayerVehicle == null) return;
            if (raceManager.PlayerVehicle.GetEntityId().GetHashCode() == attackerId)
            {
                ShowCallout("KNOCKDOWN! +30 NITRO", CrimsonColor);
            }
        }

        private void ShowCallout(string message, Color color)
        {
            if (calloutText == null) return;
            calloutText.text = message;
            calloutText.color = color;
            _calloutTimer = 1.45f;
        }
    }
}
