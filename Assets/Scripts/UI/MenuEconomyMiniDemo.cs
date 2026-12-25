using TMPro;
using UnityEngine;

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

    [Header("Animation Timing (Inspector)")]
    [Min(1f)] [SerializeField] private float cycleDuration = 2.6f;
    [SerializeField] private float arcHeight = 22f;
    [SerializeField] private float flyStartX = -150f;
    [SerializeField] private float flyEndX = -16f;
    [SerializeField] private float pulseSpeed = 4.2f;

    private readonly int[] sampleScores = { 10, 25, 50 };
    private float phase;
    private int lastStep = -1;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLangChanged;
        RefreshLabels();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLangChanged;
    }

    private void HandleLangChanged(GameLanguage lang) => RefreshLabels();

    private void RefreshLabels()
    {
        if (modesLabel != null) modesLabel.text = LocalizationManager.Get("mini_modes");
        if (shopLabel != null) shopLabel.text = LocalizationManager.Get("mini_shop");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        phase += dt;
        float t = Mathf.Repeat(phase, cycleDuration) / Mathf.Max(0.5f, cycleDuration);
        int step = Mathf.FloorToInt(phase / cycleDuration) % sampleScores.Length;

        // --- LEFT: Trophy pulse + rising score + flowing >>> -> Mode Bolt ---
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
            bestPopupValue.rectTransform.anchoredPosition = new Vector2(-100f, 14f + popT * 14f);
        }

        // --- RIGHT: Flying Snack parabolic arc -> Coin pop -> Shop Bag pop ---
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
