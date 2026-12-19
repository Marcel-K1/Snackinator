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
        highscoreText.text = $"Neue Höchstpunktzahl: {highScore}";
    }
}
