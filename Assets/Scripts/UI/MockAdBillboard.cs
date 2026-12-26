using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Purely local retro 1980s Snackinator Mock-Ad Billboard for the free top/bottom
/// margins of Game.unity. Contains NO Ad SDK and NO network calls.
/// </summary>
public class MockAdBillboard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI adText;
    [SerializeField] private Image bannerImage;
    [SerializeField] private Image accentStrip;

    [Header("Billboard Settings (Inspector)")]
    [SerializeField] private bool isBottomTicker = false;
    [Min(2f)] [SerializeField] private float cycleInterval = 5.5f;
    [SerializeField] private Color[] accentPalette =
    {
        new Color(1.000f, 0.176f, 0.584f, 1f), // Hot Pink #FF2D95
        new Color(0.118f, 0.784f, 1.000f, 1f), // Cyan #1EC8FF
        new Color(1.000f, 0.722f, 0.180f, 1f), // Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Mint #28E5C0
        new Color(1.000f, 0.420f, 0.208f, 1f), // Coral #FF6B35
    };

    private static readonly string[] TopKeys = { "ad_top_0", "ad_top_1", "ad_top_2", "ad_top_3" };
    private static readonly string[] BotKeys = { "ad_bot_0", "ad_bot_1", "ad_bot_2" };

    private float timer;
    private int currentIndex;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        ApplyAd(currentIndex);
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        ApplyAd(currentIndex);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        timer += dt;
        if (timer >= cycleInterval)
        {
            timer = 0f;
            string[] keys = isBottomTicker ? BotKeys : TopKeys;
            currentIndex = (currentIndex + 1) % keys.Length;
            ApplyAd(currentIndex);
        }

        if (accentPalette != null && accentPalette.Length > 0)
        {
            float energy = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.NormalizedEnergy : 0.45f;
            float beat = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.BeatFlash : 0f;
            Color ac = accentPalette[currentIndex % accentPalette.Length];
            if (accentStrip != null)
            {
                ac.a = Mathf.Clamp01(0.45f + energy * 0.35f + beat * 0.35f);
                accentStrip.color = ac;
            }
            if (adText != null)
            {
                Color tc = Color.Lerp(new Color(0.96f, 0.98f, 1f, 1f), ac, 0.22f + beat * 0.25f);
                adText.color = tc;
            }
            if (bannerImage != null)
            {
                bannerImage.color = Color.Lerp(new Color(0.88f, 0.90f, 1f, 1f), Color.white, 0.45f + beat * 0.35f);
            }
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
