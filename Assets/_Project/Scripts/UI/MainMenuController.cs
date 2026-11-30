using System.Collections.Generic;
using NextSpeed.Core;
using NextSpeed.Progression;
using NextSpeed.Save;
using NextSpeed.Track;
using NextSpeed.Vehicle.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Full Main Menu controller supporting Quick Race / Time Trial / Elimination setup,
    /// interactive Career event list, Garage navigation, Settings, and Exit.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string LogCategory = "MainMenuController";

        [Header("Primary Navigation")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button careerButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        [Header("Header Status")]
        [SerializeField] private TMP_Text creditsText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text selectedCarTitleText;
        [SerializeField] private TMP_Text selectedCarStatsText;

        [Header("Quick Race / Mode Setup Panel")]
        [SerializeField] private GameObject quickRacePanel;
        [SerializeField] private TMP_Dropdown modeDropdown;
        [SerializeField] private TMP_Dropdown trackDropdown;
        [SerializeField] private TMP_Dropdown difficultyDropdown;
        [SerializeField] private TMP_Dropdown lapsDropdown;
        [SerializeField] private TMP_Text trackDescriptionText;
        [SerializeField] private Button startQuickRaceButton;
        [SerializeField] private Button quickRaceBackButton;

        [Header("Career Panel")]
        [SerializeField] private GameObject careerPlaceholderPanel;
        [SerializeField] private Transform careerListContainer;
        [SerializeField] private Button careerBackButton;

        [Header("Settings")]
        [SerializeField] private SettingsPanelController settingsPanelController;

        private readonly List<CareerEventData> _careerEvents = new List<CareerEventData>();
        private readonly List<GameObject> _spawnedCareerRows = new List<GameObject>();

        private void Awake()
        {
            if (quickRacePanel != null) quickRacePanel.SetActive(false);
            if (careerPlaceholderPanel != null) careerPlaceholderPanel.SetActive(false);
            if (settingsPanelController != null) settingsPanelController.Close();
        }

        private void OnEnable()
        {
            if (playButton != null) playButton.onClick.AddListener(HandlePlayClicked);
            if (garageButton != null) garageButton.onClick.AddListener(HandleGarageClicked);
            if (careerButton != null) careerButton.onClick.AddListener(HandleCareerClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(HandleSettingsClicked);
            if (exitButton != null) exitButton.onClick.AddListener(HandleExitClicked);
            if (careerBackButton != null) careerBackButton.onClick.AddListener(HandleCareerBackClicked);
            if (startQuickRaceButton != null) startQuickRaceButton.onClick.AddListener(HandleStartQuickRaceClicked);
            if (quickRaceBackButton != null) quickRaceBackButton.onClick.AddListener(HandleQuickRaceBackClicked);
            if (trackDropdown != null) trackDropdown.onValueChanged.AddListener(HandleTrackSelectionChanged);

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.OnProgressionUpdated += RefreshMenuSummary;
            }

            PopulateQuickRaceDropdowns();
            RefreshMenuSummary();
        }

        private void OnDisable()
        {
            if (playButton != null) playButton.onClick.RemoveListener(HandlePlayClicked);
            if (garageButton != null) garageButton.onClick.RemoveListener(HandleGarageClicked);
            if (careerButton != null) careerButton.onClick.RemoveListener(HandleCareerClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(HandleSettingsClicked);
            if (exitButton != null) exitButton.onClick.RemoveListener(HandleExitClicked);
            if (careerBackButton != null) careerBackButton.onClick.RemoveListener(HandleCareerBackClicked);
            if (startQuickRaceButton != null) startQuickRaceButton.onClick.RemoveListener(HandleStartQuickRaceClicked);
            if (quickRaceBackButton != null) quickRaceBackButton.onClick.RemoveListener(HandleQuickRaceBackClicked);
            if (trackDropdown != null) trackDropdown.onValueChanged.RemoveListener(HandleTrackSelectionChanged);

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.OnProgressionUpdated -= RefreshMenuSummary;
            }
        }

        private void RefreshMenuSummary()
        {
            ProgressionManager prog = ProgressionManager.Instance;
            if (prog == null) return;

            if (creditsText != null) creditsText.SetText("CR {0:N0}", prog.Credits);
            if (levelText != null) levelText.SetText("LVL {0}", prog.PlayerLevel);

            VehicleData car = prog.GetSelectedVehicleData();
            if (car != null)
            {
                if (selectedCarTitleText != null)
                {
                    selectedCarTitleText.text = $"{car.DisplayName}  [{car.VehicleClass}]";
                }

                if (selectedCarStatsText != null)
                {
                    int spdLv = prog.GetUpgradeLevel(car.VehicleId, UpgradeStatType.TopSpeed);
                    int accLv = prog.GetUpgradeLevel(car.VehicleId, UpgradeStatType.Acceleration);
                    float effSpeed = car.MaxSpeedKmh * (1f + spdLv * 0.045f);
                    selectedCarStatsText.text = $"Top Speed: {effSpeed:0} km/h  |  Accel Lv {accLv}/5\nReady for Career, Quick Race, Time Trial & Elimination";
                }
            }
        }

        private void PopulateQuickRaceDropdowns()
        {
            if (modeDropdown != null)
            {
                modeDropdown.ClearOptions();
                modeDropdown.AddOptions(new List<string> { "Quick Race", "Time Trial", "Elimination" });
            }

            if (difficultyDropdown != null)
            {
                difficultyDropdown.ClearOptions();
                difficultyDropdown.AddOptions(new List<string> { "Easy", "Normal", "Hard" });
                difficultyDropdown.value = 1;
                difficultyDropdown.RefreshShownValue();
            }

            if (lapsDropdown != null)
            {
                lapsDropdown.ClearOptions();
                lapsDropdown.AddOptions(new List<string> { "1 Lap", "2 Laps", "3 Laps" });
                lapsDropdown.value = 1;
                lapsDropdown.RefreshShownValue();
            }

            if (trackDropdown != null)
            {
                trackDropdown.ClearOptions();
                var trackNames = new List<string>();
                var catalog = ProgressionManager.Instance?.Catalog;
                if (catalog != null && catalog.Tracks != null && catalog.Tracks.Count > 0)
                {
                    for (int i = 0; i < catalog.Tracks.Count; i++)
                    {
                        if (catalog.Tracks[i] != null)
                        {
                            trackNames.Add(catalog.Tracks[i].DisplayName);
                        }
                    }
                }
                else
                {
                    trackNames.Add("Neo Harbor City");
                }

                trackDropdown.AddOptions(trackNames);
                UpdateTrackDescription(trackDropdown.value);
            }
        }

        private void HandleTrackSelectionChanged(int index)
        {
            UpdateTrackDescription(index);
        }

        private void UpdateTrackDescription(int index)
        {
            if (trackDescriptionText == null) return;
            var catalog = ProgressionManager.Instance?.Catalog;
            if (catalog == null || catalog.Tracks == null || catalog.Tracks.Count == 0)
            {
                trackDescriptionText.text = "Urban night circuit with twin barrel-roll ramps.";
                return;
            }

            TrackData td = catalog.Tracks[Mathf.Clamp(index, 0, catalog.Tracks.Count - 1)];
            TrackBestTimeEntry best = ProgressionManager.Instance.GetBestTime(td.TrackId);
            string bestStr = best != null && best.bestTotalTimeSec > 0f
                ? $"Best Time: {FormatTime(best.bestTotalTimeSec)}"
                : "Best Time: --:--.--";

            trackDescriptionText.text = $"{td.ThemeDescription}\nRecommended: {td.RecommendedClass}  |  {bestStr}";
        }

        private void HandlePlayClicked()
        {
            if (careerPlaceholderPanel != null) careerPlaceholderPanel.SetActive(false);
            if (settingsPanelController != null) settingsPanelController.Close();

            if (quickRacePanel != null)
            {
                quickRacePanel.SetActive(true);
                UpdateTrackDescription(trackDropdown != null ? trackDropdown.value : 0);
                return;
            }

            if (SceneLoader.Instance == null)
            {
                DebugLogger.LogError(LogCategory, "SceneLoader is unavailable. Start from 00_Bootstrap.", this);
                return;
            }

            RaceLaunchContext.ResetToDefault();
            SceneLoader.Instance.LoadScene(SceneNames.RaceCity, GameState.Countdown);
        }

        private void HandleStartQuickRaceClicked()
        {
            if (SceneLoader.Instance == null)
            {
                DebugLogger.LogError(LogCategory, "SceneLoader is unavailable. Start from 00_Bootstrap.", this);
                return;
            }

            RaceModeType mode = RaceModeType.QuickRace;
            if (modeDropdown != null)
            {
                mode = modeDropdown.value switch
                {
                    1 => RaceModeType.TimeTrial,
                    2 => RaceModeType.Elimination,
                    _ => RaceModeType.QuickRace
                };
            }

            AIDifficulty diff = difficultyDropdown != null ? (AIDifficulty)Mathf.Clamp(difficultyDropdown.value, 0, 2) : AIDifficulty.Normal;
            int laps = lapsDropdown != null ? lapsDropdown.value + 1 : 2;
            int aiCount = mode == RaceModeType.TimeTrial ? 0 : (mode == RaceModeType.Elimination ? 4 : 3);

            string trackId = "track_city";
            string sceneName = SceneNames.RaceCity;
            string title = "NEO HARBOR CITY";

            var catalog = ProgressionManager.Instance?.Catalog;
            if (catalog != null && catalog.Tracks != null && catalog.Tracks.Count > 0 && trackDropdown != null)
            {
                TrackData td = catalog.Tracks[Mathf.Clamp(trackDropdown.value, 0, catalog.Tracks.Count - 1)];
                if (td != null)
                {
                    trackId = td.TrackId;
                    sceneName = td.SceneName;
                    title = td.DisplayName;
                }
            }

            RaceLaunchContext.SetQuickRace(mode, trackId, sceneName, diff, laps, aiCount, title);
            SceneLoader.Instance.LoadScene(sceneName, GameState.Countdown);
        }

        private void HandleQuickRaceBackClicked()
        {
            if (quickRacePanel != null) quickRacePanel.SetActive(false);
        }

        private void HandleGarageClicked()
        {
            if (SceneLoader.Instance == null)
            {
                DebugLogger.LogError(LogCategory, "SceneLoader is unavailable. Start from 00_Bootstrap.", this);
                return;
            }

            SceneLoader.Instance.LoadScene(SceneNames.Garage, GameState.Garage);
        }

        private void HandleCareerClicked()
        {
            if (settingsPanelController != null) settingsPanelController.Close();
            if (quickRacePanel != null) quickRacePanel.SetActive(false);

            if (careerPlaceholderPanel != null)
            {
                careerPlaceholderPanel.SetActive(true);
                RebuildCareerList();
            }
        }

        private void HandleCareerBackClicked()
        {
            if (careerPlaceholderPanel != null) careerPlaceholderPanel.SetActive(false);
        }

        private void HandleSettingsClicked()
        {
            if (careerPlaceholderPanel != null) careerPlaceholderPanel.SetActive(false);
            if (quickRacePanel != null) quickRacePanel.SetActive(false);
            if (settingsPanelController != null) settingsPanelController.Open();
        }

        private void HandleExitClicked()
        {
            if (ApplicationManager.Instance != null)
            {
                ApplicationManager.Instance.QuitApplication();
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RebuildCareerList()
        {
            for (int i = 0; i < _spawnedCareerRows.Count; i++)
            {
                if (_spawnedCareerRows[i] != null) Destroy(_spawnedCareerRows[i]);
            }

            _spawnedCareerRows.Clear();
            _careerEvents.Clear();

            ProgressionManager prog = ProgressionManager.Instance;
            if (careerListContainer == null || prog == null || prog.Catalog == null || prog.Catalog.CareerEvents == null)
            {
                return;
            }

            var events = prog.Catalog.CareerEvents;
            for (int i = 0; i < events.Count; i++)
            {
                CareerEventData evt = events[i];
                if (evt == null) continue;
                _careerEvents.Add(evt);

                bool unlocked = prog.IsCareerEventUnlocked(evt);
                bool completed = prog.IsCareerEventCompleted(evt.EventId);
                CreateCareerRow(evt, unlocked, completed);
            }
        }

        private void CreateCareerRow(CareerEventData evt, bool unlocked, bool completed)
        {
            var rowGo = new GameObject($"CareerRow_{evt.EventId}", typeof(RectTransform), typeof(Image));
            rowGo.transform.SetParent(careerListContainer, false);

            Image bg = rowGo.GetComponent<Image>();
            bg.color = unlocked ? new Color(0.086f, 0.118f, 0.18f, 0.96f) : new Color(0.05f, 0.065f, 0.1f, 0.85f);

            LayoutElement le = rowGo.AddComponent<LayoutElement>();
            le.preferredHeight = 76f;
            le.minHeight = 76f;

            string trackName = evt.Track != null ? evt.Track.DisplayName : "City";
            string statusTag = completed ? "<color=#39FF14>[CLEARED]</color>" : (unlocked ? "<color=#00E5FF>[OPEN]</color>" : "<color=#FF2A55>[LOCKED]</color>");

            var labelGo = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(rowGo.transform, false);
            RectTransform lblRect = labelGo.GetComponent<RectTransform>();
            lblRect.anchorMin = new Vector2(0f, 0f);
            lblRect.anchorMax = new Vector2(0.76f, 1f);
            lblRect.offsetMin = new Vector2(18f, 6f);
            lblRect.offsetMax = new Vector2(-10f, -6f);

            TextMeshProUGUI infoTxt = labelGo.GetComponent<TextMeshProUGUI>();
            infoTxt.text = $"<b>CH.{evt.Chapter} — {evt.EventTitle}</b> {statusTag}\n<size=15><color=#8E9BB0>{evt.Mode} | {trackName} | Target: Top {evt.TargetRank} | Reward: +{evt.RewardCredits} CR</color></size>";
            infoTxt.fontSize = 18;
            infoTxt.color = new Color(0.957f, 0.969f, 0.98f, 1f);
            infoTxt.alignment = TextAlignmentOptions.Left;

            var btnGo = new GameObject("Btn_Race", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(rowGo.transform, false);
            RectTransform btnRect = btnGo.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.78f, 0.15f);
            btnRect.anchorMax = new Vector2(0.98f, 0.85f);
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;

            btnGo.GetComponent<Image>().color = unlocked ? new Color(0f, 0.65f, 0.8f, 1f) : new Color(0.2f, 0.22f, 0.26f, 0.8f);
            Button btn = btnGo.GetComponent<Button>();
            btn.interactable = unlocked;

            var btnLblGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnLblGo.transform.SetParent(btnGo.transform, false);
            RectTransform bLblRect = btnLblGo.GetComponent<RectTransform>();
            bLblRect.anchorMin = Vector2.zero;
            bLblRect.anchorMax = Vector2.one;
            bLblRect.offsetMin = Vector2.zero;
            bLblRect.offsetMax = Vector2.zero;

            TextMeshProUGUI bTxt = btnLblGo.GetComponent<TextMeshProUGUI>();
            bTxt.text = unlocked ? "RACE" : "LOCKED";
            bTxt.fontSize = 18;
            bTxt.fontStyle = FontStyles.Bold;
            bTxt.color = Color.white;
            bTxt.alignment = TextAlignmentOptions.Center;

            if (unlocked)
            {
                CareerEventData captured = evt;
                btn.onClick.AddListener(() => LaunchCareerEvent(captured));
            }

            _spawnedCareerRows.Add(rowGo);
        }

        private static void LaunchCareerEvent(CareerEventData evt)
        {
            if (evt == null || SceneLoader.Instance == null) return;
            string trackId = evt.Track != null ? evt.Track.TrackId : "track_city";
            string sceneName = evt.Track != null ? evt.Track.SceneName : SceneNames.RaceCity;

            RaceLaunchContext.SetCareerEvent(
                evt.EventId,
                evt.EventTitle,
                evt.Mode,
                trackId,
                sceneName,
                evt.Difficulty,
                evt.LapCount,
                evt.AICount);

            SceneLoader.Instance.LoadScene(sceneName, GameState.Countdown);
        }

        private static string FormatTime(float seconds)
        {
            int mins = Mathf.FloorToInt(seconds / 60f);
            float secs = seconds - mins * 60f;
            return $"{mins:00}:{secs:00.00}";
        }
    }
}
