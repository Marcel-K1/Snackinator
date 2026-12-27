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

    [Header("Flying Delta Targets & Icons (Inspector)")]
    [SerializeField] private RectTransform scoreTargetRect;
    [SerializeField] private RectTransform coinsTargetRect;
    [SerializeField] private RectTransform timeTargetRect;
    [SerializeField] private RectTransform comboTargetRect;
    [SerializeField] private Sprite scoreIcon;
    [SerializeField] private Sprite coinIcon;
    [SerializeField] private Sprite clockIcon;
    [SerializeField] private Sprite comboIcon;
    [SerializeField] private Sprite magnetIcon;
    [SerializeField] private Sprite returnCatchIcon;
    [SerializeField] private Sprite shrinkIcon;
    [SerializeField] private Sprite skewIcon;

    [Header("Hybrid Feedback Colors (SnackinatorTheme)")]
    [SerializeField] private Color amberColor = new Color(1.000f, 0.690f, 0.000f, 1f);  // Amber Glow #FFB000
    [SerializeField] private Color turqColor = new Color(0.227f, 0.482f, 1.000f, 1f);   // Cobalt Halo #3A7BFF
    [SerializeField] private Color coralColor = new Color(1.000f, 0.000f, 0.498f, 1f);  // Sunset Magenta #FF007F
    [SerializeField] private Color mintColor = new Color(1.000f, 0.898f, 0.000f, 1f);   // Sun Gold #FFE500
    [SerializeField] private Color signalRed = new Color(1.000f, 0.161f, 0.290f, 1f);   // Signal Red #FF294A
    [SerializeField] private Color creamColor = new Color(0.961f, 0.969f, 1.000f, 1f);  // Ice White #F5F7FF

    private float lastDisplayedScore = float.MinValue;
    private int lastLiveCoins;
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
            int pen = Mathf.RoundToInt(snack.Points);
            scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Format("flt_hazard_fmt", pen), signalRed, 1.05f);
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, scoreIcon, pen.ToString(), signalRed, scoreTargetRect, 0.95f);
            if (snack.Config != null && Mathf.Abs(snack.Config.timeDelta) > 0.01f)
            {
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.up * 0.55f, clockIcon, $"{Mathf.RoundToInt(snack.Config.timeDelta)}s", signalRed, timeTargetRect, 1.0f);
            }
            RefreshScoreDisplay();
            return;
        }

        if (snack.ItemType == SnackItemType.ShrinkTrayMalus)
        {
            if (Mathf.Abs(snack.Points) > 0.01f) scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_shrink_2l"), signalRed, 1.05f);
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, shrinkIcon != null ? shrinkIcon : comboIcon, "SIZE -", signalRed, comboTargetRect, 0.95f);
            RefreshScoreDisplay();
            return;
        }

        if (snack.ItemType == SnackItemType.SkewTrayMalus)
        {
            if (Mathf.Abs(snack.Points) > 0.01f) scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_skew_2l"), amberColor, 1.05f);
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, skewIcon != null ? skewIcon : comboIcon, "TILT!", amberColor, comboTargetRect, 0.95f);
            RefreshScoreDisplay();
            return;
        }

        int mult = ComboSystem.Instance != null ? ComboSystem.Instance.EffectiveMultiplier : 1;
        float diffMult = snack.ItemType == SnackItemType.Regular ? activeDifficulty.scoreMultiplier : 1f;
        float gained = snack.Points * (snack.ItemType == SnackItemType.Regular ? mult : 1) * diffMult;
        int roundedGain = Mathf.RoundToInt(gained);
        scoreData.PlayerScore += gained;

        switch (snack.ItemType)
        {
            case SnackItemType.MagnetPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_magnet"), turqColor, 1.2f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, magnetIcon != null ? magnetIcon : comboIcon, "MAGNET", turqColor, comboTargetRect, 1.05f);
                break;
            case SnackItemType.ReturnCatchPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_return_catch"), mintColor, 1.2f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, returnCatchIcon != null ? returnCatchIcon : comboIcon, LocalizationManager.Get("flt_return_catch"), mintColor, comboTargetRect, 1.12f);
                if (roundedGain > 0)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.45f, scoreIcon, $"+{roundedGain}", amberColor, scoreTargetRect, 1.0f);
                }
                break;
            case SnackItemType.TimeBonusPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_time"), mintColor, 1.2f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, clockIcon, $"+{Mathf.RoundToInt(snack.Config != null ? snack.Config.timeDelta : 5f)}s", mintColor, timeTargetRect, 1.22f);
                if (roundedGain > 0)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.45f, scoreIcon, $"+{roundedGain}", amberColor, scoreTargetRect, 1.05f);
                }
                break;
            case SnackItemType.FeverPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_fever"), coralColor, 1.3f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, comboIcon, "x2!", coralColor, comboTargetRect, 1.18f);
                break;
            default:
                string msg = mult > 1
                    ? $"+{roundedGain} x{mult}"
                    : $"+{roundedGain}";
                Color col = mult >= 3 ? coralColor : amberColor;
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, msg, col, mult > 1 ? 1.12f : 0.95f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, scoreIcon, $"+{roundedGain}", col, scoreTargetRect, mult > 1 ? 1.12f : 1.02f);
                if (mult >= 2)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.up * 0.35f, comboIcon, $"x{mult}", coralColor, comboTargetRect, 0.98f);
                }
                break;
        }

        int prevCoins = lastLiveCoins;
        RefreshScoreDisplay();
        if (lastLiveCoins > prevCoins)
        {
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.right * 0.50f, coinIcon, $"+{lastLiveCoins - prevCoins}", amberColor, coinsTargetRect, 1.08f);
        }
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
        int bestCombo = ComboSystem.Instance != null ? ComboSystem.Instance.BestCombo : 0;
        int scoreCoins = Mathf.Max(0, Mathf.RoundToInt((roundedScore / 10f) * activeDifficulty.coinMultiplier));
        int comboCoins = Mathf.Max(0, bestCombo / 3);
        lastLiveCoins = scoreCoins + comboCoins;
        if (liveCoinsText != null)
        {
            liveCoinsText.text = $"+{lastLiveCoins}";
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
        bool returnCatch = pu != null && pu.IsReturnCatchActive;
        int returnCatchSec = pu != null ? Mathf.CeilToInt(pu.ReturnCatchTimeRemaining) : 0;
        bool shrink = pu != null && pu.IsShrinkMalusActive;
        int shrinkSec = pu != null ? Mathf.CeilToInt(pu.ShrinkMalusRemaining) : 0;
        bool skew = pu != null && pu.IsSkewMalusActive;
        int skewSec = pu != null ? Mathf.CeilToInt(pu.SkewMalusRemaining) : 0;

        int key = combo + mult * 31 + feverSec * 131 + magnetSec * 1009 + returnCatchSec * 2029 + shrinkSec * 4001 + skewSec * 8009
                  + (fever ? 100000 : 0) + (magnet ? 200000 : 0) + (shrink ? 400000 : 0) + (skew ? 800000 : 0) + (returnCatch ? 1600000 : 0);
        if (key == lastStatusKey) return;
        lastStatusKey = key;

        if (keypadMiniDisplayText != null)
        {
            if (shrink) { keypadMiniDisplayText.text = $"SHK\n{shrinkSec}s"; keypadMiniDisplayText.color = signalRed; }
            else if (skew) { keypadMiniDisplayText.text = $"SKW\n{skewSec}s"; keypadMiniDisplayText.color = amberColor; }
            else if (returnCatch) { keypadMiniDisplayText.text = $"RET\n{returnCatchSec}s"; keypadMiniDisplayText.color = mintColor; }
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
        else if (returnCatch)
        {
            comboStatusText.text = LocalizationManager.Format("hud_return_catch_fmt", returnCatchSec);
            comboStatusText.color = mintColor;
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
