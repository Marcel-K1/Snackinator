using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KeepPlayerScore : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI currentScore;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private TextMeshProUGUI comboStatusText;
    [SerializeField] private TextMeshProUGUI comboHintSubText;
    [SerializeField] private Image comboDecayFillBar;
    [SerializeField] private TextMeshProUGUI[] comboTierBadges;
    [SerializeField] private TextMeshProUGUI liveCoinsText;
    [SerializeField] private TextMeshProUGUI difficultyBadgeText;
    [SerializeField] private TextMeshProUGUI keypadMiniDisplayText;
    [SerializeField] private ScoreData scoreData;

    [Header("Flying Delta Targets & Icons (Inspector)")]
    [SerializeField] private RectTransform scoreTargetRect;
    [SerializeField] private RectTransform coinsTargetRect;
    [SerializeField] private RectTransform timeTargetRect;
    [SerializeField] private RectTransform comboTargetRect;
    [SerializeField] private Transform coinSlotWorldTarget;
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
    private int coinsInsertedThisRun;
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

        if (scoreTargetRect == null && currentScore != null) scoreTargetRect = currentScore.rectTransform;
        if (coinsTargetRect == null && liveCoinsText != null) coinsTargetRect = liveCoinsText.rectTransform;
        if (comboTargetRect == null && comboStatusText != null) comboTargetRect = comboStatusText.rectTransform;
        if (coinSlotWorldTarget == null)
        {
            var slotObj = GameObject.Find("CoinSlotGlow");
            if (slotObj != null) coinSlotWorldTarget = slotObj.transform;
        }

        if (highScoreText != null)
        {
            highScoreText.text = $"{ProgressionManager.GetSyncedBestKilojoules()} KJ";
        }
        if (difficultyBadgeText != null)
        {
            difficultyBadgeText.text = $"{activeDifficulty.displayName.ToUpperInvariant()} x{activeDifficulty.scoreMultiplier:0.##}";
            if (activeDifficulty.mode == GameDifficultyMode.Normal) difficultyBadgeText.color = turqColor;
            else if (activeDifficulty.mode == GameDifficultyMode.Turbo) difficultyBadgeText.color = amberColor;
            else difficultyBadgeText.color = coralColor;
        }

        coinsInsertedThisRun = 0;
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
        Color bonusGreen = SnackinatorTheme.SemanticBonusGreen;
        Color malusRed = SnackinatorTheme.SignalRed;

        if (snack.IsHazard)
        {
            int pen = Mathf.RoundToInt(snack.Points);
            scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Format("flt_hazard_fmt", pen), malusRed, 1.05f);
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, scoreIcon, pen.ToString(), malusRed, scoreTargetRect, 0.98f);
            if (snack.Config != null && Mathf.Abs(snack.Config.timeDelta) > 0.01f)
            {
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.up * 0.55f, clockIcon, $"{Mathf.RoundToInt(snack.Config.timeDelta)}s", malusRed, timeTargetRect, 1.0f);
            }
            RefreshScoreDisplay();
            return;
        }

        if (snack.ItemType == SnackItemType.ShrinkTrayMalus)
        {
            int pen = Mathf.RoundToInt(snack.Points);
            if (Mathf.Abs(snack.Points) > 0.01f)
            {
                scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.35f, scoreIcon, pen.ToString(), malusRed, scoreTargetRect, 0.98f);
            }
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_shrink_2l"), malusRed, 1.05f);
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, shrinkIcon != null ? shrinkIcon : comboIcon, "SIZE -", malusRed, comboTargetRect, 0.95f);
            RefreshScoreDisplay();
            return;
        }

        if (snack.ItemType == SnackItemType.SkewTrayMalus)
        {
            int pen = Mathf.RoundToInt(snack.Points);
            if (Mathf.Abs(snack.Points) > 0.01f)
            {
                scoreData.PlayerScore = Mathf.Max(0f, scoreData.PlayerScore + snack.Points);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.35f, scoreIcon, pen.ToString(), malusRed, scoreTargetRect, 0.98f);
            }
            FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_skew_2l"), malusRed, 1.05f);
            FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, skewIcon != null ? skewIcon : comboIcon, "TILT!", malusRed, comboTargetRect, 0.95f);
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
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_magnet"), bonusGreen, 1.2f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, magnetIcon != null ? magnetIcon : comboIcon, "MAGNET", bonusGreen, comboTargetRect, 1.05f);
                if (roundedGain > 0)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.45f, scoreIcon, $"+{roundedGain}", bonusGreen, scoreTargetRect, 1.02f);
                }
                break;
            case SnackItemType.ReturnCatchPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_return_catch"), bonusGreen, 1.2f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, returnCatchIcon != null ? returnCatchIcon : comboIcon, LocalizationManager.Get("flt_return_catch"), bonusGreen, comboTargetRect, 1.12f);
                if (roundedGain > 0)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.45f, scoreIcon, $"+{roundedGain}", bonusGreen, scoreTargetRect, 1.02f);
                }
                break;
            case SnackItemType.TimeBonusPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_time"), bonusGreen, 1.2f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, clockIcon, $"+{Mathf.RoundToInt(snack.Config != null ? snack.Config.timeDelta : 5f)}s", bonusGreen, timeTargetRect, 1.22f);
                if (roundedGain > 0)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.45f, scoreIcon, $"+{roundedGain}", bonusGreen, scoreTargetRect, 1.05f);
                }
                break;
            case SnackItemType.FeverPowerUp:
                FloatingTextPool.Instance?.SpawnAtWorld(popupPos, LocalizationManager.Get("flt_fever"), bonusGreen, 1.3f);
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, comboIcon, "x2!", bonusGreen, comboTargetRect, 1.18f);
                if (roundedGain > 0)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.down * 0.45f, scoreIcon, $"+{roundedGain}", bonusGreen, scoreTargetRect, 1.05f);
                }
                break;
            default:
                string scoreLabel = mult > 1 ? $"+{roundedGain} KJ x{mult}" : $"+{roundedGain} KJ";
                FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos, scoreIcon, scoreLabel, bonusGreen, scoreTargetRect, mult > 1 ? 1.12f : 1.02f);
                if (mult >= 2)
                {
                    FlyingDeltaPool.Instance?.SpawnWorldToTarget(popupPos + Vector3.up * 0.35f, comboIcon, $"x{mult}", bonusGreen, comboTargetRect, 0.98f);
                }

                // EXACTLY 1 Coin inserted from the RIGHT robot arm per Regular Snack catch!
                coinsInsertedThisRun++;
                GameRobotArmsController.Instance?.TriggerRightArmCoinInsert();
                if (CoinSlotInsertPool.Instance != null)
                {
                    Vector3 coinOrigin = GameRobotArmsController.Instance != null
                        ? GameRobotArmsController.Instance.GetRightArmCoinSpawnWorldPos()
                        : (popupPos + Vector3.right * 0.5f);
                    CoinSlotInsertPool.Instance.SpawnCoinInsertFromWorld(
                        coinOrigin,
                        1,
                        coinSlotWorldTarget,
                        null,
                        coinsTargetRect,
                        () => VendingMachineDetailFX.Instance?.TriggerCoinSlotInsertFlash());
                }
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
        if (comboDecayFillBar != null)
        {
            comboDecayFillBar.fillAmount = ComboSystem.Instance != null ? ComboSystem.Instance.ComboDecayNormalized : 0f;
            comboDecayFillBar.color = (ComboSystem.Instance != null && ComboSystem.Instance.IsFeverActive)
                ? coralColor
                : (ComboSystem.Instance != null && ComboSystem.Instance.EffectiveMultiplier >= 2 ? amberColor : turqColor);
        }
        RefreshStatusText();
    }

    private void RefreshScoreDisplay()
    {
        if (scoreData == null) return;
        lastDisplayedScore = scoreData.PlayerScore;
        int roundedScore = Mathf.RoundToInt(lastDisplayedScore);
        if (currentScore != null) currentScore.text = $"{roundedScore} KJ";
        if (liveCoinsText != null)
        {
            liveCoinsText.text = $"{coinsInsertedThisRun}";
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
            comboStatusText.color = new Color(creamColor.r, creamColor.g, creamColor.b, 0.72f);
        }

        if (comboHintSubText != null)
        {
            if (combo <= 0)
            {
                comboHintSubText.text = LocalizationManager.Get("combo_hint_idle");
                comboHintSubText.color = SnackinatorTheme.MutedLavender;
            }
            else if (cs != null && combo < cs.Tier2Combo)
            {
                comboHintSubText.text = LocalizationManager.Format("combo_hint_next_fmt", cs.Tier2Combo - combo, 2);
                comboHintSubText.color = amberColor;
            }
            else if (cs != null && combo < cs.Tier3Combo)
            {
                comboHintSubText.text = LocalizationManager.Format("combo_hint_next_fmt", cs.Tier3Combo - combo, 3);
                comboHintSubText.color = amberColor;
            }
            else if (cs != null && combo < cs.FeverComboStep)
            {
                comboHintSubText.text = LocalizationManager.Format("combo_hint_fever_fmt", cs.FeverComboStep - combo);
                comboHintSubText.color = coralColor;
            }
            else if (cs != null && combo < cs.Tier4Combo)
            {
                comboHintSubText.text = LocalizationManager.Format("combo_hint_next_fmt", cs.Tier4Combo - combo, 4);
                comboHintSubText.color = mintColor;
            }
            else if (cs != null && combo < cs.Tier5Combo)
            {
                comboHintSubText.text = LocalizationManager.Format("combo_hint_next_fmt", cs.Tier5Combo - combo, 5);
                comboHintSubText.color = mintColor;
            }
            else
            {
                comboHintSubText.text = LocalizationManager.Get("combo_hint_max");
                comboHintSubText.color = mintColor;
            }
        }

        if (comboTierBadges != null && comboTierBadges.Length > 0)
        {
            int[] thresholds = { 3, 6, 8, 10 };
            for (int i = 0; i < comboTierBadges.Length && i < thresholds.Length; i++)
            {
                if (comboTierBadges[i] == null) continue;
                bool reached = combo >= thresholds[i] || (i == 2 && fever);
                comboTierBadges[i].color = reached
                    ? (i == 2 ? coralColor : (i == 3 ? mintColor : amberColor))
                    : new Color(creamColor.r, creamColor.g, creamColor.b, 0.34f);
            }
        }
    }
}
