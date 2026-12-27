using TMPro;
using UnityEngine;

/// <summary>
/// Playful MainMenu mini-animation AND live visual Demo Preview Counters beneath BEST/COINS.
/// When the menu robot catches a snack, flying icons+deltas launch straight into the
/// Demo Score & Demo Coins pills without EVER modifying persisted scores, coins, or PlayerPrefs!
/// </summary>
public class MenuEconomyMiniDemo : MonoBehaviour
{
    [Header("Left: BEST -> MODES Mini-Animation")]
    [SerializeField] private RectTransform trophyIcon;
    [SerializeField] private RectTransform modeBoltIcon;
    [SerializeField] private TextMeshProUGUI bestArrowText;
    [SerializeField] private TextMeshProUGUI bestPopupValue;
    [SerializeField] private TextMeshProUGUI modesLabel;

    [Header("Right: SNACK -> COIN -> SHOP Mini-Animation")]
    [SerializeField] private RectTransform flyingSnackIcon;
    [SerializeField] private RectTransform coinIcon;
    [SerializeField] private RectTransform shopBagIcon;
    [SerializeField] private TextMeshProUGUI coinSparkText;
    [SerializeField] private TextMeshProUGUI shopLabel;

    [Header("Live Demo Preview Counters (Visual Only — NEVER Persisted!)")]
    [SerializeField] private TextMeshProUGUI demoScoreText;
    [SerializeField] private TextMeshProUGUI demoCoinsText;
    [SerializeField] private RectTransform demoScoreTarget;
    [SerializeField] private RectTransform demoCoinsTarget;
    [SerializeField] private Sprite demoScoreIcon;
    [SerializeField] private Sprite demoCoinIcon;
    [SerializeField] private int demoScoreMaxBeforeReset = 990;
    [SerializeField] private int demoCoinsMaxBeforeReset = 99;
    [SerializeField] private Color demoScoreColor = new Color(1.000f, 0.176f, 0.584f, 1f); // Hot Pink #FF2D95
    [SerializeField] private Color demoCoinColor = new Color(1.000f, 0.722f, 0.180f, 1f);  // Gold #FFB82E

    [Header("Animation Timing (Inspector)")]
    [Min(1f)] [SerializeField] private float cycleDuration = 2.6f;
    [SerializeField] private float arcHeight = 20f;
    [SerializeField] private float flyStartX = -150f;
    [SerializeField] private float flyEndX = -16f;
    [SerializeField] private float pulseSpeed = 4.2f;

    private readonly int[] sampleScores = { 10, 25, 50 };
    private float phase;
    private int lastStep = -1;

    public int DemoScore { get; private set; }
    public int DemoCoins { get; private set; }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLangChanged;
        MenuRobotCatcher.OnVisualSnackCaught += HandleVisualSnackCaught;
        RefreshLabels();
        RefreshDemoCounters();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLangChanged;
        MenuRobotCatcher.OnVisualSnackCaught -= HandleVisualSnackCaught;
    }

    private void HandleLangChanged(GameLanguage lang)
    {
        RefreshLabels();
        RefreshDemoCounters();
    }

    private void HandleVisualSnackCaught(Vector3 worldPos, int pts)
    {
        RecordVisualCatch(worldPos, pts);
    }

    /// <summary>
    /// Increments the visual-only demo counters (launching flying deltas if FlyingDeltaPool is present).
    /// Guaranteed NEVER to read/write ProgressionManager.Data or PlayerPrefs.
    /// </summary>
    public void RecordVisualCatch(Vector3 worldPos, int pts)
    {
        int scoreAdd = Mathf.Max(1, pts);
        int coinAdd = pts >= 10 ? 2 : 1;

        if (FlyingDeltaPool.Instance != null && demoScoreTarget != null && demoCoinsTarget != null)
        {
            FlyingDeltaPool.Instance.SpawnWorldToTarget(
                worldPos,
                demoScoreIcon,
                $"+{scoreAdd}",
                demoScoreColor,
                demoScoreTarget,
                0.92f,
                () => AddDemoScore(scoreAdd));

            FlyingDeltaPool.Instance.SpawnWorldToTarget(
                worldPos + new Vector3(0.45f, 0.35f, 0f),
                demoCoinIcon,
                $"+{coinAdd}",
                demoCoinColor,
                demoCoinsTarget,
                0.90f,
                () => AddDemoCoins(coinAdd));
        }
        else
        {
            AddDemoScore(scoreAdd);
            AddDemoCoins(coinAdd);
        }
    }

    private void AddDemoScore(int amount)
    {
        DemoScore += amount;
        if (demoScoreMaxBeforeReset > 0 && DemoScore > demoScoreMaxBeforeReset)
        {
            DemoScore = amount;
        }
        RefreshDemoCounters();
    }

    private void AddDemoCoins(int amount)
    {
        DemoCoins += amount;
        if (demoCoinsMaxBeforeReset > 0 && DemoCoins > demoCoinsMaxBeforeReset)
        {
            DemoCoins = amount;
        }
        RefreshDemoCounters();
    }

    private void RefreshDemoCounters()
    {
        if (demoScoreText != null)
        {
            demoScoreText.text = LocalizationManager.Format("demo_score_fmt", DemoScore);
        }
        if (demoCoinsText != null)
        {
            demoCoinsText.text = LocalizationManager.Format("demo_coins_fmt", DemoCoins);
        }
    }

    private void RefreshLabels()
    {
        if (modesLabel != null) modesLabel.text = LocalizationManager.Get("mini_modes");
        if (shopLabel != null) shopLabel.text = LocalizationManager.Get("mini_shop");
    }

    private void Update()
    {
        if (MenuBackgroundPause.IsPaused) return;

        float dt = Time.unscaledDeltaTime;
        phase += dt;
        float t = Mathf.Repeat(phase, cycleDuration) / Mathf.Max(0.5f, cycleDuration);
        int step = Mathf.FloorToInt(phase / cycleDuration) % sampleScores.Length;

        float beatPulse = 0.5f + 0.5f * Mathf.Sin(phase * pulseSpeed);
        if (trophyIcon != null)
        {
            trophyIcon.localScale = Vector3.one * (0.94f + beatPulse * 0.14f);
        }
        if (modeBoltIcon != null)
        {
            float boltPop = t > 0.62f ? Mathf.Sin(Mathf.Clamp01((t - 0.62f) / 0.30f) * Mathf.PI) : 0f;
            modeBoltIcon.localScale = Vector3.one * (0.95f + boltPop * 0.24f);
        }
        if (bestArrowText != null)
        {
            int arrowPhase = Mathf.FloorToInt(phase * 4f) % 3;
            bestArrowText.text = arrowPhase == 0 ? ">  " : (arrowPhase == 1 ? ">> " : ">>>");
        }
        if (bestPopupValue != null)
        {
            if (step != lastStep)
            {
                lastStep = step;
                bestPopupValue.text = $"+{sampleScores[step]}";
            }
            float popT = Mathf.Clamp01(t / 0.65f);
            Color c = bestPopupValue.color;
            c.a = popT < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (popT - 0.7f) / 0.3f);
            bestPopupValue.color = c;
            bestPopupValue.rectTransform.anchoredPosition = new Vector2(-100f, 16f + popT * 12f);
        }

        if (flyingSnackIcon != null)
        {
            float flyT = Mathf.Clamp01(t / 0.55f);
            float sx = Mathf.Lerp(flyStartX, flyEndX, flyT);
            float sy = Mathf.Sin(flyT * Mathf.PI) * arcHeight;
            flyingSnackIcon.anchoredPosition = new Vector2(sx, sy);
            flyingSnackIcon.localEulerAngles = new Vector3(0f, 0f, flyT * 360f);
            flyingSnackIcon.localScale = Vector3.one * (flyT < 0.85f ? 1f : Mathf.Lerp(1f, 0.2f, (flyT - 0.85f) / 0.15f));
        }
        if (coinIcon != null)
        {
            float coinPop = (t >= 0.45f && t <= 0.78f) ? Mathf.Sin(((t - 0.45f) / 0.33f) * Mathf.PI) : 0f;
            coinIcon.localScale = Vector3.one * (0.95f + coinPop * 0.28f);
        }
        if (coinSparkText != null)
        {
            float spT = Mathf.Clamp01((t - 0.48f) / 0.42f);
            Color c = coinSparkText.color;
            c.a = (t >= 0.48f && t <= 0.90f) ? (1f - spT) : 0f;
            coinSparkText.color = c;
            coinSparkText.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-8f, 68f, spT), 8f + Mathf.Sin(spT * Mathf.PI) * 14f);
        }
        if (shopBagIcon != null)
        {
            float bagPop = t > 0.70f ? Mathf.Sin(Mathf.Clamp01((t - 0.70f) / 0.26f) * Mathf.PI) : 0f;
            shopBagIcon.localScale = Vector3.one * (0.95f + bagPop * 0.24f);
        }
    }
}
