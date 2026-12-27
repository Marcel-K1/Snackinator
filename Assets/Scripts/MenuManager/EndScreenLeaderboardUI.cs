using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndScreenLeaderboardUI : MonoBehaviour
{
    [Header("Mode")]
    [SerializeField] private bool alwaysShowNameInput = false;

    [Header("Score & Leaderboard Display")]
    [SerializeField] private TextMeshProUGUI scoreSummaryText;
    [SerializeField] private TextMeshProUGUI leaderboardPreviewText;

    [Header("Name Entry (for Highscore / Top 5)")]
    [SerializeField] private GameObject nameEntryGroup;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private Button saveNameButton;
    [SerializeField] private TextMeshProUGUI saveStatusText;

    private int lastScore;
    private bool alreadySaved;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        RefreshDisplay();
    }

    private void Start()
    {
        lastScore = Mathf.Max(0, Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.LastScoreKey, 0f)));
        alreadySaved = PlayerPrefs.GetInt("LastRunNameSaved", 0) == 1;

        bool qualifies = alwaysShowNameInput ||
                         PlayerPrefs.GetInt("LastRunQualifiesLeaderboard", 0) == 1 ||
                         ProgressionManager.QualifiesForLeaderboard(lastScore);

        if (nameEntryGroup != null) nameEntryGroup.SetActive(qualifies);

        if (nameInputField != null)
        {
            nameInputField.characterLimit = 14;
            string savedName = PlayerPrefs.GetString("Player", string.Empty);
            if (!string.IsNullOrEmpty(savedName))
            {
                nameInputField.SetTextWithoutNotify(savedName);
            }
            nameInputField.interactable = !alreadySaved;
        }

        if (saveNameButton != null) saveNameButton.interactable = !alreadySaved;

        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        int highScore = Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f));
        string runSummary = PlayerPrefs.GetString(ProgressionManager.LastRunSummaryKey, string.Empty);

        if (scoreSummaryText != null)
        {
            var sb = new StringBuilder();
            if (alwaysShowNameInput)
            {
                sb.AppendLine(LocalizationManager.Format("end_record_fmt", highScore));
            }
            else
            {
                sb.AppendLine(LocalizationManager.Format("end_score_fmt", lastScore, highScore));
            }
            if (!string.IsNullOrEmpty(runSummary))
            {
                sb.Append($"<color=#FFF4D6>{runSummary}</color>");
            }
            scoreSummaryText.text = sb.ToString().TrimEnd();
        }

        if (saveStatusText != null)
        {
            saveStatusText.text = alreadySaved ? LocalizationManager.Get("end_saved") : string.Empty;
        }

        RefreshLeaderboardPreview();
    }

    public void SavePlayerNameAndScore()
    {
        if (alreadySaved) return;

        string rawName = nameInputField != null ? nameInputField.text : "Guest";
        int scoreToSave = alwaysShowNameInput
            ? Mathf.Max(lastScore, Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f)))
            : lastScore;

        ProgressionManager.SaveNamedScore(rawName, scoreToSave);
        PlayerPrefs.SetInt("LastRunNameSaved", 1);
        PlayerPrefs.Save();

        alreadySaved = true;

        if (nameInputField != null)
        {
            nameInputField.SetTextWithoutNotify(ProgressionManager.NormalizePlayerName(rawName));
            nameInputField.interactable = false;
        }
        if (saveNameButton != null) saveNameButton.interactable = false;
        if (saveStatusText != null)
        {
            saveStatusText.text = LocalizationManager.Get("end_saved_short");
            saveStatusText.color = SnackinatorTheme.AmberGlow;
        }

        RefreshLeaderboardPreview();
    }

    private void RefreshLeaderboardPreview()
    {
        if (leaderboardPreviewText == null) return;

        List<LeaderboardEntry> entries = ProgressionManager.GetLeaderboard();
        var sb = new StringBuilder();
        if (entries.Count == 0)
        {
            sb.Append(LocalizationManager.Get("end_enter_name"));
        }
        else
        {
            string pts = LocalizationManager.Get("lbl_pts_short");
            int count = Mathf.Min(3, entries.Count);
            for (int i = 0; i < count; i++)
            {
                string col = i == 0 ? SnackinatorTheme.HexSunGold : (i == 1 ? SnackinatorTheme.HexAmber : SnackinatorTheme.HexCobalt);
                sb.AppendLine($"<color={col}>#{i + 1} {entries[i].playerName.ToUpperInvariant()}</color> — {entries[i].score} {pts}");
            }
        }
        leaderboardPreviewText.text = sb.ToString().TrimEnd();
    }
}
