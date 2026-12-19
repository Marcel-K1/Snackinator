using TMPro;
using UnityEngine;

public class KeepPlayerScore : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI currentScore;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private TextMeshProUGUI comboStatusText;
    [SerializeField] private ScoreData scoreData;

    private float lastDisplayedScore = float.MinValue;
    private int lastStatusKey = int.MinValue;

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
        RefreshStatusText();
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (scoreData == null || snack == null)
        {
            return;
        }

        Vector3 popupPos = snack.transform.position;

        if (snack.IsHazard)
        {
            scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, $"{Mathf.RoundToInt(snack.Points)}  -3s!", new Color(1f, 0.28f, 0.28f), 1.15f);
            RefreshScoreDisplay();
            return;
        }

        int mult = ComboSystem.Instance != null ? ComboSystem.Instance.EffectiveMultiplier : 1;
        float gained = snack.Points * (snack.ItemType == SnackItemType.Regular ? mult : 1);
        scoreData.PlayerScore += gained;

        switch (snack.ItemType)
        {
            case SnackItemType.MagnetPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, "MAGNET!", new Color(0.25f, 0.96f, 1f), 1.2f);
                break;
            case SnackItemType.TimeBonusPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, "+5s!", new Color(1f, 0.92f, 0.25f), 1.2f);
                break;
            case SnackItemType.FeverPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, "FEVER x2!", new Color(1f, 0.42f, 0.92f), 1.3f);
                break;
            default:
                string msg = mult > 1
                    ? $"+{Mathf.RoundToInt(gained)} x{mult}"
                    : $"+{Mathf.RoundToInt(gained)}";
                Color col = mult >= 3 ? new Color(1f, 0.48f, 0.9f) : new Color(1f, 0.88f, 0.25f);
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, msg, col, mult > 1 ? 1.12f : 0.95f);
                break;
        }

        RefreshScoreDisplay();
    }

    private void Update()
    {
        if (scoreData != null && !Mathf.Approximately(scoreData.PlayerScore, lastDisplayedScore))
        {
            RefreshScoreDisplay();
        }
        RefreshStatusText();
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

    private void RefreshStatusText()
    {
        if (comboStatusText == null)
        {
            return;
        }

        ComboSystem cs = ComboSystem.Instance;
        PowerUpController pu = PowerUpController.Instance;

        int combo = cs != null ? cs.CurrentCombo : 0;
        int mult = cs != null ? cs.EffectiveMultiplier : 1;
        bool fever = cs != null && cs.IsFeverActive;
        int feverSec = cs != null ? Mathf.CeilToInt(cs.FeverTimeRemaining) : 0;
        bool magnet = pu != null && pu.IsMagnetActive;
        int magnetSec = pu != null ? Mathf.CeilToInt(pu.MagnetTimeRemaining) : 0;

        int key = combo + mult * 100 + feverSec * 1000 + magnetSec * 10000 + (fever ? 100000 : 0) + (magnet ? 200000 : 0);
        if (key == lastStatusKey)
        {
            return;
        }
        lastStatusKey = key;

        if (fever)
        {
            comboStatusText.text = $"FEVER x{mult}  ({feverSec}s)";
            comboStatusText.color = new Color(1f, 0.45f, 0.95f);
        }
        else if (magnet)
        {
            comboStatusText.text = $"MAGNET  ({magnetSec}s)";
            comboStatusText.color = new Color(0.25f, 0.96f, 1f);
        }
        else if (combo >= 3)
        {
            comboStatusText.text = $"COMBO {combo}  (x{mult})";
            comboStatusText.color = new Color(1f, 0.88f, 0.25f);
        }
        else
        {
            comboStatusText.text = string.Empty;
        }
    }
}
