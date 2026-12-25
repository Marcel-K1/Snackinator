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

    private void Start()
    {
        lastScore = Mathf.Max(0, Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.LastScoreKey, 0f)));
        int highScore = Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f));
        string runSummary = PlayerPrefs.GetString(ProgressionManager.LastRunSummaryKey, string.Empty);

        if (scoreSummaryText != null)
        {
            var sb = new StringBuilder();
            if (alwaysShowNameInput)
            {
                sb.AppendLine($"<color=#F5A623>REKORD: {highScore} PKT</color>");
            }
            else
            {
                sb.AppendLine($"<color=#2EC4B6>PUNKTE: {lastScore}</color>   |   <color=#F5A623>REKORD: {highScore}</color>");
            }
            if (!string.IsNullOrEmpty(runSummary))
            {
                sb.Append($"<color=#F2E9D8>{runSummary}</color>");
            }
            scoreSummaryText.text = sb.ToString().TrimEnd();
        }

        bool qualifies = alwaysShowNameInput ||
                         PlayerPrefs.GetInt("LastRunQualifiesLeaderboard", 0) == 1 ||
                         ProgressionManager.QualifiesForLeaderboard(lastScore);

        alreadySaved = PlayerPrefs.GetInt("LastRunNameSaved", 0) == 1;

        if (nameEntryGroup != null)
        {
            nameEntryGroup.SetActive(qualifies);
        }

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

        if (saveNameButton != null)
        {
            saveNameButton.interactable = !alreadySaved;
        }

        if (saveStatusText != null)
        {
            saveStatusText.text = alreadySaved ? "IN BESTENLISTE GESPEICHERT!" : string.Empty;
        }

        RefreshLeaderboardPreview();
    }

    public void SavePlayerNameAndScore()
    {
        if (alreadySaved)
        {
            return;
        }

        string rawName = nameInputField != null ? nameInputField.text : "Gast";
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
        if (saveNameButton != null)
        {
            saveNameButton.interactable = false;
        }
        if (saveStatusText != null)
        {
            saveStatusText.text = "GESPEICHERT!";
            saveStatusText.color = new Color(0.180f, 0.769f, 0.714f, 1f);
        }

        RefreshLeaderboardPreview();
    }

    private void RefreshLeaderboardPreview()
    {
        if (leaderboardPreviewText == null)
        {
            return;
        }

        List<LeaderboardEntry> entries = ProgressionManager.GetLeaderboard();
        var sb = new StringBuilder();
        if (entries.Count == 0)
        {
            sb.Append("Trage deinen Namen für die lokale Bestenliste ein!");
        }
        else
        {
            int count = Mathf.Min(3, entries.Count);
            for (int i = 0; i < count; i++)
            {
                string col = i == 0 ? "#F5A623" : "#2EC4B6";
                sb.AppendLine($"<color={col}>#{i + 1} {entries[i].playerName.ToUpperInvariant()}</color> — {entries[i].score} PKT");
            }
        }
        leaderboardPreviewText.text = sb.ToString().TrimEnd();
    }
}
