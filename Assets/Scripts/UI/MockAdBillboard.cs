using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Purely local retro 80s Snackinator placeholder mock-ad banner for empty top/bottom
/// margins of Game.unity. Contains NO Ad SDK and NO network calls.
/// </summary>
public class MockAdBillboard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI adText;
    [SerializeField] private Image bannerImage;
    [SerializeField] private Image accentStrip;

    [Header("Placeholder Settings (Inspector)")]
    [SerializeField] private bool isBottomTicker = false;
    [Min(2f)] [SerializeField] private float cycleInterval = 5.5f;
    [SerializeField] private Color[] accentPalette =
    {
        new Color(1.000f, 0.176f, 0.584f, 1f),
        new Color(0.118f, 0.784f, 1.000f, 1f),
        new Color(1.000f, 0.722f, 0.180f, 1f),
        new Color(0.157f, 0.898f, 0.753f, 1f),
    };

    private static readonly string[] TopKeys = { "ad_top_0", "ad_top_1", "ad_top_2", "ad_top_3" };
    private static readonly string[] BotKeys = { "ad_bot_0", "ad_bot_1", "ad_bot_2" };

    private float timer;
    private int currentIndex;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLangChanged;
        ApplyAd(currentIndex);
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLangChanged;
    }

    private void HandleLangChanged(GameLanguage lang) => ApplyAd(currentIndex);

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer >= cycleInterval)
        {
            timer = 0f;
            string[] keys = isBottomTicker ? BotKeys : TopKeys;
            currentIndex = (currentIndex + 1) % keys.Length;
            ApplyAd(currentIndex);
        }

        if (accentPalette != null && accentPalette.Length > 0 && accentStrip != null)
        {
            float energy = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.NormalizedEnergy : 0.4f;
            Color c = accentPalette[currentIndex % accentPalette.Length];
            c.a = Mathf.Clamp01(0.35f + energy * 0.35f);
            accentStrip.color = c;
        }
    }

    private void ApplyAd(int idx)
    {
        string[] keys = isBottomTicker ? BotKeys : TopKeys;
        if (adText != null && keys.Length > 0)
        {
            adText.text = LocalizationManager.Get(keys[idx % keys.Length]);
        }
    }
}
