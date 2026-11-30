using System.Text;
using NextSpeed.Core;
using NextSpeed.Race;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NextSpeed.UI
{
    /// <summary>
    /// Displays final race standings, finish time, Credits/EXP rewards, and post-race navigation.
    /// </summary>
    public sealed class RaceResultsController : MonoBehaviour
    {
        [SerializeField] private RaceManager raceManager;
        [SerializeField] private GameObject resultsPanelRoot;
        [SerializeField] private TMP_Text headerRankText;
        [SerializeField] private TMP_Text standingsListText;
        [SerializeField] private TMP_Text rewardSummaryText;
        [SerializeField] private Button continueGarageButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        private void Awake()
        {
            if (raceManager == null) raceManager = FindAnyObjectByType<RaceManager>();
            if (resultsPanelRoot != null) resultsPanelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (raceManager != null) raceManager.OnRaceCompleted += HandleRaceCompleted;
            if (continueGarageButton != null) continueGarageButton.onClick.AddListener(HandleContinueGarage);
            if (retryButton != null) retryButton.onClick.AddListener(HandleRetry);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(HandleMainMenu);
        }

        private void OnDisable()
        {
            if (raceManager != null) raceManager.OnRaceCompleted -= HandleRaceCompleted;
            if (continueGarageButton != null) continueGarageButton.onClick.RemoveListener(HandleContinueGarage);
            if (retryButton != null) retryButton.onClick.RemoveListener(HandleRetry);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenu);
        }

        private void HandleRaceCompleted(RaceCompletionReport report)
        {
            if (resultsPanelRoot != null) resultsPanelRoot.SetActive(true);

            if (headerRankText != null)
            {
                string suffix = report.PlayerRank switch
                {
                    1 => "1ST PLACE",
                    2 => "2ND PLACE",
                    3 => "3RD PLACE",
                    _ => $"{report.PlayerRank}TH PLACE"
                };

                headerRankText.text = report.WasEliminated
                    ? "ELIMINATED"
                    : $"RACE COMPLETE — {suffix}";
            }

            if (standingsListText != null && report.Standings != null)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < report.Standings.Count; i++)
                {
                    RaceParticipant p = report.Standings[i];
                    string timeStr = p.IsEliminated
                        ? "ELIMINATED"
                        : (p.FinishTimeSec > 0f ? FormatTime(p.FinishTimeSec) : "RACING");
                    string row = $"{p.CurrentRank}. {p.DisplayName}  —  {timeStr}";
                    if (p.IsPlayer) sb.AppendLine($"<color=#00E5FF><b>{row}</b></color>");
                    else sb.AppendLine(row);
                }

                standingsListText.text = sb.ToString();
            }

            if (rewardSummaryText != null)
            {
                string careerLine = report.Rewards.CareerObjectiveMet
                    ? "<color=#39FF14>CAREER OBJECTIVE COMPLETED!</color>\n"
                    : string.Empty;
                string levelLine = report.Rewards.LeveledUp
                    ? $"<color=#FF9E00>LEVEL UP! -> LVL {report.Rewards.NewLevel}</color>\n"
                    : string.Empty;

                rewardSummaryText.text =
                    $"{careerLine}{levelLine}" +
                    $"FINISH TIME: <b>{FormatTime(report.FinishTimeSec)}</b>\n" +
                    $"BEST LAP: <b>{FormatTime(report.BestLapTimeSec)}</b>\n" +
                    $"KNOCKDOWNS: <b>{report.Knockdowns}</b>  |  STUNTS: <b>{report.Stunts}</b>\n\n" +
                    $"<color=#FF9E00>CREDITS EARNED: +{report.Rewards.CreditsEarned:N0} CR</color>\n" +
                    $"<color=#00E5FF>EXP EARNED: +{report.Rewards.ExpEarned:N0} EXP</color>";
            }
        }

        private void HandleContinueGarage()
        {
            SceneLoader.Instance?.LoadScene(SceneNames.Garage, GameState.Garage);
        }

        private void HandleRetry()
        {
            string current = SceneManager.GetActiveScene().name;
            SceneLoader.Instance?.LoadScene(current, GameState.Countdown);
        }

        private void HandleMainMenu()
        {
            SceneLoader.Instance?.LoadScene(SceneNames.MainMenu, GameState.MainMenu);
        }

        private static string FormatTime(float seconds)
        {
            int mins = Mathf.FloorToInt(seconds / 60f);
            float secs = seconds - mins * 60f;
            return $"{mins:00}:{secs:00.00}";
        }
    }
}
