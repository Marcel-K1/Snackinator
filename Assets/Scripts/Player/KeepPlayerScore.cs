using TMPro;
using UnityEngine;

public class KeepPlayerScore : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI currentScore;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private ScoreData scoreData;

    private float lastDisplayedScore = float.MinValue;

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
    }

    private void Start()
    {
        if (highScoreText != null)
        {
            highScoreText.text = Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f)).ToString();
        }
        RefreshScoreDisplay();
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (scoreData == null || snack == null)
        {
            return;
        }

        if (!snack.IsHazard)
        {
            scoreData.PlayerScore += snack.Points;
        }
        RefreshScoreDisplay();
    }

    private void Update()
    {
        if (scoreData != null && !Mathf.Approximately(scoreData.PlayerScore, lastDisplayedScore))
        {
            RefreshScoreDisplay();
        }
    }

    private void RefreshScoreDisplay()
    {
        if (scoreData == null || currentScore == null)
        {
            return;
        }
        lastDisplayedScore = scoreData.PlayerScore;
        currentScore.text = Mathf.RoundToInt(lastDisplayedScore).ToString();
    }
}
