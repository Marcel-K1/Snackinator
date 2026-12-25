using TMPro;
using UnityEngine;

public class KeepPlayerScore : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI currentScore;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private TextMeshProUGUI comboStatusText;
    [SerializeField] private TextMeshProUGUI liveCoinsText;
    [SerializeField] private TextMeshProUGUI difficultyBadgeText;
    [SerializeField] private TextMeshProUGUI keypadMiniDisplayText;
    [SerializeField] private ScoreData scoreData;

    [Header("Feedback Colors (80s Palette)")]
    [SerializeField] private Color amberColor = new Color(0.961f, 0.651f, 0.137f, 1f);  // #F5A623
    [SerializeField] private Color turqColor = new Color(0.180f, 0.769f, 0.714f, 1f);   // #2EC4B6
    [SerializeField] private Color coralColor = new Color(0.910f, 0.365f, 0.290f, 1f);  // #E85D4A
    [SerializeField] private Color creamColor = new Color(0.949f, 0.914f, 0.847f, 1f);  // #F2E9D8

    private float lastDisplayedScore = float.MinValue;
    private int lastStatusKey = int.MinValue;
    private DifficultyDefinition activeDifficulty;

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
        activeDifficulty = ProgressionManager.GetSelectedDifficultyDefinition();

        if (highScoreText != null)
        {
            highScoreText.text = Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f)).ToString();
        }
        if (difficultyBadgeText != null)
        {
            if (activeDifficulty.mode == GameDifficultyMode.Normal)
            {
                difficultyBadgeText.text = "NORMAL";
                difficultyBadgeText.color = turqColor;
            }
            else if (activeDifficulty.mode == GameDifficultyMode.Turbo)
            {
                difficultyBadgeText.text = $"TURBO x{activeDifficulty.scoreMultiplier:0.##}";
                difficultyBadgeText.color = amberColor;
            }
            else
            {
                difficultyBadgeText.text = $"CHAOS x{activeDifficulty.scoreMultiplier:0.##}";
                difficultyBadgeText.color = coralColor;
            }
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
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, $"{Mathf.RoundToInt(snack.Points)}  -3s!", coralColor, 1.15f);
            RefreshScoreDisplay();
            return;
        }

        int mult = ComboSystem.Instance != null ? ComboSystem.Instance.EffectiveMultiplier : 1;
        float diffMult = snack.ItemType == SnackItemType.Regular ? activeDifficulty.scoreMultiplier : 1f;
        float gained = snack.Points * (snack.ItemType == SnackItemType.Regular ? mult : 1) * diffMult;
        scoreData.PlayerScore += gained;

        switch (snack.ItemType)
        {
            case SnackItemType.MagnetPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, "MAGNET!", turqColor, 1.2f);
                break;
            case SnackItemType.TimeBonusPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, "+5s!", amberColor, 1.2f);
                break;
            case SnackItemType.FeverPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, "FEVER x2!", coralColor, 1.3f);
                break;
            default:
                string msg = mult > 1
                    ? $"+{Mathf.RoundToInt(gained)} x{mult}"
                    : $"+{Mathf.RoundToInt(gained)}";
                Color col = mult >= 3 ? coralColor : amberColor;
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
        if (scoreData == null)
        {
            return;
        }
        lastDisplayedScore = scoreData.PlayerScore;
        int roundedScore = Mathf.RoundToInt(lastDisplayedScore);
        if (currentScore != null)
        {
            currentScore.text = roundedScore.ToString();
        }
        if (liveCoinsText != null)
        {
            int estCoins = Mathf.Max(0, Mathf.RoundToInt((roundedScore / 10f) * activeDifficulty.coinMultiplier));
            liveCoinsText.text = $"{ProgressionManager.Data.coins + estCoins}";
        }
    }

    private void RefreshStatusText()
    {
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

        if (keypadMiniDisplayText != null)
        {
            if (fever)
            {
                keypadMiniDisplayText.text = $"FVR\nx{mult}";
                keypadMiniDisplayText.color = coralColor;
            }
            else if (magnet)
            {
                keypadMiniDisplayText.text = $"MAG\n{magnetSec}s";
                keypadMiniDisplayText.color = turqColor;
            }
            else
            {
                keypadMiniDisplayText.text = $"x{mult}";
                keypadMiniDisplayText.color = mult >= 2 ? amberColor : turqColor;
            }
        }

        if (comboStatusText == null)
        {
            return;
        }

        if (fever)
        {
            comboStatusText.text = $"OVERDRIVE x{mult}  ({feverSec}s)";
            comboStatusText.color = coralColor;
        }
        else if (magnet)
        {
            comboStatusText.text = $"MAGNET AKTIV  ({magnetSec}s)";
            comboStatusText.color = turqColor;
        }
        else if (combo >= 2)
        {
            comboStatusText.text = $"COMBO {combo}  •  x{mult}";
            comboStatusText.color = amberColor;
        }
        else
        {
            comboStatusText.text = "BEREIT";
            comboStatusText.color = new Color(creamColor.r, creamColor.g, creamColor.b, 0.42f);
        }
    }
}
