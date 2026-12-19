using TMPro;
using UnityEngine;

public class Score : MonoBehaviour
{
    private const string HighScoreKey = GameManager.HighScoreKey;
    private const string LastScoreKey = GameManager.LastScoreKey;
    private const string NameKey = "Player";

    [SerializeField] public TextMeshProUGUI highscoreText;

    private void Start()
    {
        if (highscoreText == null)
        {
            return;
        }

        int highScore = Mathf.RoundToInt(PlayerPrefs.GetFloat(HighScoreKey, 300f));
        int lastScore = Mathf.RoundToInt(PlayerPrefs.GetFloat(LastScoreKey, 0f));
        string nameWinner = PlayerPrefs.GetString(NameKey, "Standard");
        string summary = PlayerPrefs.GetString(ProgressionManager.LastRunSummaryKey, string.Empty);

        if (lastScore > 0)
        {
            highscoreText.text = string.IsNullOrEmpty(summary)
                ? $"Punkte: {lastScore}\nHöchstpunktzahl: {highScore} ({nameWinner})"
                : $"Punkte: {lastScore}\nHöchstpunktzahl: {highScore} ({nameWinner})\n{summary}";
        }
        else
        {
            highscoreText.text = $"Name: {nameWinner}   Höchstpunktzahl: {highScore}";
        }
    }
}
