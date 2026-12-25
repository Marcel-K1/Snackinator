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

    [Header("Feedback Colors (80s Synth-Neon Palette)")]
    [SerializeField] private Color amberColor = new Color(1.000f, 0.176f, 0.584f, 1f);  // Hot Pink #FF2D95
    [SerializeField] private Color turqColor = new Color(0.118f, 0.784f, 1.000f, 1f);   // Cyan-Blue #1EC8FF
    [SerializeField] private Color coralColor = new Color(0.616f, 0.306f, 0.867f, 1f);  // Electric Violet #9D4EDD
    [SerializeField] private Color signalRed = new Color(1.000f, 0.180f, 0.333f, 1f);   // Signal Red #FF2E55
    [SerializeField] private Color creamColor = new Color(0.961f, 0.969f, 1.000f, 1f);  // Ice White #F5F7FF

    private float lastDisplayedScore = float.MinValue;
    private int lastStatusKey = int.MinValue;
    private DifficultyDefinition activeDifficulty;

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        lastStatusKey = int.MinValue;
        RefreshStatusText();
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
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Format("flt_hazard_fmt", Mathf.RoundToInt(snack.Points)), signalRed, 1.05f);
            RefreshScoreDisplay();
            return;
        }

        if (snack.ItemType == SnackItemType.ShrinkTrayMalus)
        {
            if (Mathf.Abs(snack.Points) > 0.01f) scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_shrink_2l"), signalRed, 1.05f);
            RefreshScoreDisplay();
            return;
        }

        if (snack.ItemType == SnackItemType.SkewTrayMalus)
        {
            if (Mathf.Abs(snack.Points) > 0.01f) scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_skew_2l"), amberColor, 1.05f);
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
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_magnet"), turqColor, 1.2f);
                break;
            case SnackItemType.TimeBonusPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_time"), amberColor, 1.2f);
                break;
            case SnackItemType.FeverPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_fever"), coralColor, 1.3f);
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
        if (scoreData == null) return;
        lastDisplayedScore = scoreData.PlayerScore;
        int roundedScore = Mathf.RoundToInt(lastDisplayedScore);
        if (currentScore != null) currentScore.text = roundedScore.ToString();
        if (liveCoinsText != null)
        {
            int bestCombo = ComboSystem.Instance != null ? ComboSystem.Instance.BestCombo : 0;
            int scoreCoins = Mathf.Max(0, Mathf.RoundToInt((roundedScore / 10f) * activeDifficulty.coinMultiplier));
            int comboCoins = Mathf.Max(0, bestCombo / 3);
            liveCoinsText.text = $"+{scoreCoins + comboCoins}";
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
        bool shrink = pu != null && pu.IsShrinkMalusActive;
        int shrinkSec = pu != null ? Mathf.CeilToInt(pu.ShrinkMalusRemaining) : 0;
        bool skew = pu != null && pu.IsSkewMalusActive;
        int skewSec = pu != null ? Mathf.CeilToInt(pu.SkewMalusRemaining) : 0;

        int key = combo + mult * 31 + feverSec * 131 + magnetSec * 1009 + shrinkSec * 4001 + skewSec * 8009
                  + (fever ? 100000 : 0) + (magnet ? 200000 : 0) + (shrink ? 400000 : 0) + (skew ? 800000 : 0);
        if (key == lastStatusKey) return;
        lastStatusKey = key;

        if (keypadMiniDisplayText != null)
        {
            if (shrink) { keypadMiniDisplayText.text = $"SHK\n{shrinkSec}s"; keypadMiniDisplayText.color = signalRed; }
            else if (skew) { keypadMiniDisplayText.text = $"SKW\n{skewSec}s"; keypadMiniDisplayText.color = amberColor; }
            else if (fever) { keypadMiniDisplayText.text = $"FVR\nx{mult}"; keypadMiniDisplayText.color = coralColor; }
            else if (magnet) { keypadMiniDisplayText.text = $"MAG\n{magnetSec}s"; keypadMiniDisplayText.color = turqColor; }
            else { keypadMiniDisplayText.text = $"x{mult}"; keypadMiniDisplayText.color = mult >= 2 ? amberColor : turqColor; }
        }

        if (comboStatusText == null) return;

        if (shrink)
        {
            comboStatusText.text = LocalizationManager.Format("hud_shrink_fmt", shrinkSec);
            comboStatusText.color = signalRed;
        }
        else if (skew)
        {
            comboStatusText.text = LocalizationManager.Format("hud_skew_fmt", skewSec);
            comboStatusText.color = amberColor;
        }
        else if (fever)
        {
            comboStatusText.text = LocalizationManager.Format("hud_overdrive_fmt", mult, feverSec);
            comboStatusText.color = coralColor;
        }
        else if (magnet)
        {
            comboStatusText.text = LocalizationManager.Format("hud_magnet_fmt", magnetSec);
            comboStatusText.color = turqColor;
        }
        else if (combo >= 2)
        {
            comboStatusText.text = LocalizationManager.Format("hud_combo_fmt", combo, mult);
            comboStatusText.color = amberColor;
        }
        else
        {
            comboStatusText.text = LocalizationManager.Get("hud_ready");
            comboStatusText.color = new Color(creamColor.r, creamColor.g, creamColor.b, 0.50f);
        }
    }
}
