using NextSpeed.Core;
using NextSpeed.Garage;
using NextSpeed.Progression;
using NextSpeed.Vehicle.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Garage UI presenter: car carousel, stats display, unlock/purchase confirmation,
    /// 4 stat upgrades (max level 5), 6 paint swatches, and Back to Main Menu.
    /// </summary>
    public sealed class GarageUIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GarageManager garageManager;

        [Header("Top & Info")]
        [SerializeField] private TMP_Text creditsText;
        [SerializeField] private TMP_Text carNameText;
        [SerializeField] private TMP_Text carClassText;
        [SerializeField] private TMP_Text ownershipStatusText;

        [Header("5 Stat Bars (0..1 normalized)")]
        [SerializeField] private Image speedBarFill;
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private Image accelBarFill;
        [SerializeField] private TMP_Text accelValueText;
        [SerializeField] private Image handlingBarFill;
        [SerializeField] private TMP_Text handlingValueText;
        [SerializeField] private Image driftBarFill;
        [SerializeField] private TMP_Text driftValueText;
        [SerializeField] private Image nitroBarFill;
        [SerializeField] private TMP_Text nitroValueText;

        [Header("Carousel & Action Buttons")]
        [SerializeField] private Button prevCarButton;
        [SerializeField] private Button nextCarButton;
        [SerializeField] private Button primaryActionButton;
        [SerializeField] private TMP_Text primaryActionLabel;
        [SerializeField] private Button backToMenuButton;

        [Header("4 Upgrade Buttons")]
        [SerializeField] private Button upgradeSpeedButton;
        [SerializeField] private TMP_Text upgradeSpeedLabel;
        [SerializeField] private Button upgradeAccelButton;
        [SerializeField] private TMP_Text upgradeAccelLabel;
        [SerializeField] private Button upgradeHandlingButton;
        [SerializeField] private TMP_Text upgradeHandlingLabel;
        [SerializeField] private Button upgradeNitroButton;
        [SerializeField] private TMP_Text upgradeNitroLabel;

        [Header("Paint Swatch Buttons")]
        [SerializeField] private Button[] paintButtons;

        [Header("Purchase Confirmation Popup")]
        [SerializeField] private GameObject confirmPopupPanel;
        [SerializeField] private TMP_Text confirmPopupText;
        [SerializeField] private Button confirmBuyButton;
        [SerializeField] private Button cancelBuyButton;

        private void Awake()
        {
            if (garageManager == null) garageManager = FindAnyObjectByType<GarageManager>();
            if (confirmPopupPanel != null) confirmPopupPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (prevCarButton != null) prevCarButton.onClick.AddListener(HandlePrev);
            if (nextCarButton != null) nextCarButton.onClick.AddListener(HandleNext);
            if (primaryActionButton != null) primaryActionButton.onClick.AddListener(HandlePrimaryAction);
            if (backToMenuButton != null) backToMenuButton.onClick.AddListener(HandleBackToMenu);

            if (upgradeSpeedButton != null) upgradeSpeedButton.onClick.AddListener(() => TryUpgrade(UpgradeStatType.TopSpeed));
            if (upgradeAccelButton != null) upgradeAccelButton.onClick.AddListener(() => TryUpgrade(UpgradeStatType.Acceleration));
            if (upgradeHandlingButton != null) upgradeHandlingButton.onClick.AddListener(() => TryUpgrade(UpgradeStatType.Handling));
            if (upgradeNitroButton != null) upgradeNitroButton.onClick.AddListener(() => TryUpgrade(UpgradeStatType.Nitro));

            if (confirmBuyButton != null) confirmBuyButton.onClick.AddListener(HandleConfirmBuy);
            if (cancelBuyButton != null) cancelBuyButton.onClick.AddListener(HandleCancelBuy);

            if (paintButtons != null)
            {
                for (int i = 0; i < paintButtons.Length; i++)
                {
                    if (paintButtons[i] == null) continue;
                    int idx = i;
                    paintButtons[i].onClick.AddListener(() => garageManager?.TrySetPreviewPaint(idx));
                }
            }

            if (garageManager != null) garageManager.OnPreviewChanged += RefreshUI;
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.OnProgressionUpdated += RefreshUI;

            RefreshUI();
        }

        private void OnDisable()
        {
            if (prevCarButton != null) prevCarButton.onClick.RemoveListener(HandlePrev);
            if (nextCarButton != null) nextCarButton.onClick.RemoveListener(HandleNext);
            if (primaryActionButton != null) primaryActionButton.onClick.RemoveListener(HandlePrimaryAction);
            if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(HandleBackToMenu);
            if (confirmBuyButton != null) confirmBuyButton.onClick.RemoveListener(HandleConfirmBuy);
            if (cancelBuyButton != null) cancelBuyButton.onClick.RemoveListener(HandleCancelBuy);

            if (garageManager != null) garageManager.OnPreviewChanged -= RefreshUI;
            if (ProgressionManager.Instance != null) ProgressionManager.Instance.OnProgressionUpdated -= RefreshUI;
        }

        private void RefreshUI()
        {
            ProgressionManager prog = ProgressionManager.Instance;
            if (prog != null && creditsText != null)
            {
                creditsText.SetText("CR {0:N0}", prog.Credits);
            }

            VehicleData car = garageManager != null ? garageManager.PreviewCarData : null;
            if (car == null) return;

            bool owned = garageManager.IsPreviewCarOwned();
            bool selected = garageManager.IsPreviewCarSelected();
            string id = car.VehicleId;

            if (carNameText != null) carNameText.text = car.DisplayName.ToUpperInvariant();
            if (carClassText != null) carClassText.text = $"{car.VehicleClass}";

            if (ownershipStatusText != null)
            {
                ownershipStatusText.text = selected
                    ? "<color=#39FF14>SELECTED</color>"
                    : (owned ? "<color=#00E5FF>OWNED</color>" : $"<color=#FF9E00>LOCKED — {car.UnlockCost:N0} CR</color>");
            }

            int spdLv = prog != null ? prog.GetUpgradeLevel(id, UpgradeStatType.TopSpeed) : 0;
            int accLv = prog != null ? prog.GetUpgradeLevel(id, UpgradeStatType.Acceleration) : 0;
            int hndLv = prog != null ? prog.GetUpgradeLevel(id, UpgradeStatType.Handling) : 0;
            int nitLv = prog != null ? prog.GetUpgradeLevel(id, UpgradeStatType.Nitro) : 0;

            float effSpeed = car.MaxSpeedKmh * (1f + spdLv * 0.045f);
            float effAccel = car.Acceleration * (1f + accLv * 0.06f);
            float effHand = car.Handling * (1f + hndLv * 0.05f);
            float effDrift = car.DriftRating;
            float effNitro = car.NitroEfficiency * (1f + nitLv * 0.07f);

            SetBar(speedBarFill, speedValueText, effSpeed / 390f, $"{effSpeed:0} km/h");
            SetBar(accelBarFill, accelValueText, effAccel / 38f, $"{effAccel:0.0}");
            SetBar(handlingBarFill, handlingValueText, effHand / 1.6f, $"{effHand:0.00}");
            SetBar(driftBarFill, driftValueText, effDrift / 1.5f, $"{effDrift:0.00}");
            SetBar(nitroBarFill, nitroValueText, effNitro / 1.6f, $"{effNitro:0.00}");

            if (primaryActionButton != null && primaryActionLabel != null)
            {
                if (selected)
                {
                    primaryActionButton.interactable = false;
                    primaryActionLabel.text = "EQUIPPED";
                }
                else if (owned)
                {
                    primaryActionButton.interactable = true;
                    primaryActionLabel.text = "SELECT CAR";
                }
                else
                {
                    bool canAfford = prog != null && prog.Credits >= car.UnlockCost;
                    primaryActionButton.interactable = canAfford;
                    primaryActionLabel.text = canAfford
                        ? $"BUY ({car.UnlockCost:N0} CR)"
                        : $"NEED {car.UnlockCost:N0} CR";
                }
            }

            UpdateUpgradeButton(upgradeSpeedButton, upgradeSpeedLabel, "TOP SPEED", id, UpgradeStatType.TopSpeed, owned, prog);
            UpdateUpgradeButton(upgradeAccelButton, upgradeAccelLabel, "ACCEL", id, UpgradeStatType.Acceleration, owned, prog);
            UpdateUpgradeButton(upgradeHandlingButton, upgradeHandlingLabel, "HANDLING", id, UpgradeStatType.Handling, owned, prog);
            UpdateUpgradeButton(upgradeNitroButton, upgradeNitroLabel, "NITRO", id, UpgradeStatType.Nitro, owned, prog);

            if (paintButtons != null)
            {
                for (int i = 0; i < paintButtons.Length; i++)
                {
                    if (paintButtons[i] != null) paintButtons[i].interactable = owned;
                }
            }
        }

        private static void SetBar(Image fill, TMP_Text label, float norm, string text)
        {
            if (fill != null) fill.fillAmount = Mathf.Clamp01(norm);
            if (label != null) label.text = text;
        }

        private static void UpdateUpgradeButton(
            Button btn,
            TMP_Text lbl,
            string title,
            string carId,
            UpgradeStatType stat,
            bool owned,
            ProgressionManager prog)
        {
            if (btn == null || lbl == null || prog == null) return;
            int lv = prog.GetUpgradeLevel(carId, stat);
            int cost = prog.GetUpgradeCost(carId, stat);

            if (!owned)
            {
                btn.interactable = false;
                lbl.text = $"{title} (LOCKED)";
                return;
            }

            if (lv >= ProgressionManager.MaxUpgradeLevel)
            {
                btn.interactable = false;
                lbl.text = $"{title} [MAX 5/5]";
                return;
            }

            btn.interactable = prog.Credits >= cost;
            lbl.text = $"{title} [{lv}/5] — {cost} CR";
        }

        private void HandlePrev() => garageManager?.PreviousCar();
        private void HandleNext() => garageManager?.NextCar();

        private void HandlePrimaryAction()
        {
            if (garageManager == null || garageManager.PreviewCarData == null) return;
            if (garageManager.IsPreviewCarOwned())
            {
                garageManager.TrySelectPreviewCar();
                return;
            }

            VehicleData car = garageManager.PreviewCarData;
            if (confirmPopupPanel != null)
            {
                confirmPopupPanel.SetActive(true);
                if (confirmPopupText != null)
                {
                    confirmPopupText.text = $"Purchase <b>{car.DisplayName}</b> ({car.VehicleClass})\nfor <b>{car.UnlockCost:N0} CR</b>?";
                }
            }
            else
            {
                garageManager.TryBuyPreviewCar();
            }
        }

        private void HandleConfirmBuy()
        {
            if (confirmPopupPanel != null) confirmPopupPanel.SetActive(false);
            garageManager?.TryBuyPreviewCar();
        }

        private void HandleCancelBuy()
        {
            if (confirmPopupPanel != null) confirmPopupPanel.SetActive(false);
        }

        private void TryUpgrade(UpgradeStatType stat)
        {
            garageManager?.TryUpgradePreviewStat(stat);
        }

        private void HandleBackToMenu()
        {
            SceneLoader.Instance?.LoadScene(SceneNames.MainMenu, GameState.MainMenu);
        }
    }
}
