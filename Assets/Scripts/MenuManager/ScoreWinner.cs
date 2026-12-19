using TMPro;
using UnityEngine;

public class ScoreWinner : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI highscoreText;

    private void Start()
    {
        if (highscoreText == null)
        {
            return;
        }

        int highScore = Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f));
        string summary = PlayerPrefs.GetString(ProgressionManager.LastRunSummaryKey, string.Empty);

        highscoreText.text = string.IsNullOrEmpty(summary)
            ? $"Neue Höchstpunktzahl: {highScore}"
            : $"Neue Höchstpunktzahl: {highScore}\n{summary}";
    }
}
