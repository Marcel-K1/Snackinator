using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class OptionMenu : MonoBehaviour
{
    [Header("Audio Mixer & Controls")]
    [SerializeField] private AudioMixer m_masterMixer;
    [SerializeField] private Slider m_masterVolumeSlider;
    [SerializeField] private Slider m_musicVolumeSlider;
    [SerializeField] private Slider m_effectsVolumeSlider;
    [SerializeField] private Toggle m_muteToggle;

    [Header("Live Percentage Readouts (Same Row as Icon & Label)")]
    [SerializeField] private TextMeshProUGUI m_masterPercentText;
    [SerializeField] private TextMeshProUGUI m_musicPercentText;
    [SerializeField] private TextMeshProUGUI m_effectsPercentText;
    [SerializeField] private Image m_mutePillBg;
    [SerializeField] private TextMeshProUGUI m_mutePillLabel;

    [Header("Language Toggle (Compact Segmented EN | DE + Legacy Fallback)")]
    [SerializeField] private Button m_languageButton;
    [SerializeField] private TextMeshProUGUI m_languageButtonLabel;
    [SerializeField] private Button m_langEnButton;
    [SerializeField] private Button m_langDeButton;
    [SerializeField] private Image m_langEnBg;
    [SerializeField] private Image m_langDeBg;
    [SerializeField] private TextMeshProUGUI m_langEnLabel;
    [SerializeField] private TextMeshProUGUI m_langDeLabel;

    [Header("Reliable Back Navigation")]
    [SerializeField] private Button m_backButton;
    [SerializeField] private MenuManager m_menuManager;
    [SerializeField] private GameObject m_fallbackReturnPanel;

    [Header("Bonus & Malus Item Guide (Legacy Optional)")]
    [SerializeField] private Button m_itemGuideButton;
    [SerializeField] private ItemGuidePanelUI m_itemGuidePanel;

    [Header("Unlocked Difficulty Mode Selector")]
    [SerializeField] private GameObject m_modeSelectorRow;
    [SerializeField] private Button m_modeCycleButton;
    [SerializeField] private TextMeshProUGUI m_modeValueLabel;
    [SerializeField] private TextMeshProUGUI m_modeRowTitleLabel;

    [Header("SFX Slider Preview")]
    [SerializeField] private float sfxPreviewCooldown = 0.16f;

    private float lastSfxPreviewTime = -10f;
    private bool runtimeListenersBound;

    public TextMeshProUGUI MasterPercentText => m_masterPercentText;
    public TextMeshProUGUI MusicPercentText => m_musicPercentText;
    public TextMeshProUGUI EffectsPercentText => m_effectsPercentText;
    public Button LangEnButton => m_langEnButton;
    public Button LangDeButton => m_langDeButton;
    public Button BackButton => m_backButton;

    private void Awake()
    {
        if (m_masterMixer != null)
        {
            AudioSettingsManager.RegisterMixer(m_masterMixer);
        }
        BindRuntimeListenersOnce();
    }

    private void OnEnable()
    {
        if (m_masterMixer != null)
        {
            AudioSettingsManager.RegisterMixer(m_masterMixer);
        }
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        SyncControlsFromSettings();
    }

    private void Start()
    {
        SyncControlsFromSettings();
        AudioSettingsManager.ApplyAllToMixer();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void BindRuntimeListenersOnce()
    {
        if (runtimeListenersBound)
        {
            return;
        }
        runtimeListenersBound = true;

        // Clear duplicate persistent/runtime sync safely by adding idempotent wrappers
        if (m_masterVolumeSlider != null)
        {
            EnsureSliderGeometryCalibrated(m_masterVolumeSlider);
            m_masterVolumeSlider.minValue = 0.0001f;
            m_masterVolumeSlider.maxValue = 1f;
            m_masterVolumeSlider.onValueChanged.AddListener(ChangeMasterVolume);
        }
        if (m_musicVolumeSlider != null)
        {
            EnsureSliderGeometryCalibrated(m_musicVolumeSlider);
            m_musicVolumeSlider.minValue = 0.0001f;
            m_musicVolumeSlider.maxValue = 1f;
            m_musicVolumeSlider.onValueChanged.AddListener(ChangeMusicVolume);
        }
        if (m_effectsVolumeSlider != null)
        {
            EnsureSliderGeometryCalibrated(m_effectsVolumeSlider);
            m_effectsVolumeSlider.minValue = 0.0001f;
            m_effectsVolumeSlider.maxValue = 1f;
            m_effectsVolumeSlider.onValueChanged.AddListener(ChangeEffectVolume);
        }
        if (m_muteToggle != null)
        {
            m_muteToggle.transition = Selectable.Transition.None;
            m_muteToggle.onValueChanged.AddListener(MuteMaster);
        }
        if (m_itemGuideButton != null)
        {
            m_itemGuideButton.onClick.AddListener(OpenItemGuide);
        }
        if (m_modeCycleButton != null)
        {
            m_modeCycleButton.onClick.AddListener(CycleUnlockedDifficulty);
        }
        if (m_langEnButton != null)
        {
            m_langEnButton.onClick.AddListener(SelectEnglish);
        }
        if (m_langDeButton != null)
        {
            m_langDeButton.onClick.AddListener(SelectGerman);
        }
        if (m_backButton != null)
        {
            m_backButton.onClick.AddListener(CloseSettings);
        }
    }

    public void CloseSettings()
    {
        if (m_menuManager != null)
        {
            m_menuManager.CloseCurrentOrReturnHome(transform);
            return;
        }
        var foundMm = GetComponentInParent<MenuManager>();
        if (foundMm != null)
        {
            foundMm.CloseCurrentOrReturnHome(transform);
            return;
        }
        gameObject.SetActive(false);
        if (m_fallbackReturnPanel != null)
        {
            m_fallbackReturnPanel.SetActive(true);
        }
        UINeonButtonStyle.ResetFocusState();
    }

    public void OpenItemGuide()
    {
        if (m_itemGuidePanel != null)
        {
            m_itemGuidePanel.Open();
        }
    }

    /// <summary>
    /// Safeguards against misaligned Handle Slide Area / Fill Area anchors
    /// (e.g., MusicVolumeSlider historically having a broken top-left anchor!).
    /// </summary>
    public static void EnsureSliderGeometryCalibrated(Slider slider)
    {
        if (slider == null) return;
        slider.direction = Slider.Direction.LeftToRight;
        slider.wholeNumbers = false;
        // Disable ColorTint transition so Unity NEVER dims or fades sliders during select/drag!
        slider.transition = Selectable.Transition.None;
        var cb = slider.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.pressedColor = Color.white;
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.75f, 0.78f, 0.85f, 1f);
        cb.fadeDuration = 0f;
        slider.colors = cb;

        if (slider.handleRect != null)
        {
            if (slider.handleRect.TryGetComponent(out Image hi))
            {
                Color hc = hi.color;
                hc.a = 1f;
                hi.color = hc;
            }
            if (slider.handleRect.parent is RectTransform handleArea)
            {
                handleArea.anchorMin = new Vector2(0f, 0f);
                handleArea.anchorMax = new Vector2(1f, 1f);
                handleArea.offsetMin = new Vector2(10f, 0f);
                handleArea.offsetMax = new Vector2(-10f, 0f);
            }
        }
        if (slider.fillRect != null)
        {
            if (slider.fillRect.TryGetComponent(out Image fi))
            {
                Color fc = fi.color;
                fc.a = 1f;
                fi.color = fc;
            }
            if (slider.fillRect.parent is RectTransform fillArea)
            {
                fillArea.anchorMin = new Vector2(0f, 0.2f);
                fillArea.anchorMax = new Vector2(1f, 0.8f);
                fillArea.offsetMin = new Vector2(2f, 0f);
                fillArea.offsetMax = new Vector2(-2f, 0f);
            }
        }
        var bg = slider.transform.Find("Background")?.GetComponent<Image>();
        if (bg != null)
        {
            Color bc = bg.color;
            bc.a = 1f;
            bg.color = bc;
        }
    }

    public void SyncControlsFromSettings()
    {
        SetupSlider(m_masterVolumeSlider, AudioSettingsManager.MasterVolume);
        SetupSlider(m_musicVolumeSlider, AudioSettingsManager.MusicVolume);
        SetupSlider(m_effectsVolumeSlider, AudioSettingsManager.EffectsVolume);
        if (m_muteToggle != null)
        {
            m_muteToggle.SetIsOnWithoutNotify(AudioSettingsManager.IsMuted);
        }
        RefreshVolumeReadouts();
        RefreshLanguageLabel();
        RefreshModeSelector();
    }

    public void CycleUnlockedDifficulty()
    {
        if (!ProgressionManager.HasMultipleDifficultiesUnlocked())
        {
            RefreshModeSelector();
            return;
        }
        int current = (int)ProgressionManager.GetSelectedDifficulty();
        int len = ProgressionManager.Difficulties.Length;
        for (int step = 1; step <= len; step++)
        {
            int candidate = (current + step) % len;
            GameDifficultyMode mode = (GameDifficultyMode)candidate;
            if (ProgressionManager.IsDifficultyUnlocked(mode))
            {
                ProgressionManager.TrySelectDifficulty(mode);
                break;
            }
        }
        RefreshModeSelector();
        FindAnyObjectByType<ShopAndMetaUI>()?.RefreshAll();
    }

    public void RefreshModeSelector()
    {
        bool show = ProgressionManager.HasMultipleDifficultiesUnlocked();
        if (m_modeSelectorRow != null)
        {
            m_modeSelectorRow.SetActive(show);
        }
        if (!show) return;

        if (m_modeRowTitleLabel != null)
        {
            m_modeRowTitleLabel.text = LocalizationManager.Get("lbl_mode");
        }
        if (m_modeValueLabel != null)
        {
            DifficultyDefinition def = ProgressionManager.GetSelectedDifficultyDefinition();
            string tagKey = def.mode == GameDifficultyMode.Normal ? "tier_easy" : (def.mode == GameDifficultyMode.Turbo ? "tier_medium" : "tier_hard");
            m_modeValueLabel.text = $"{def.displayName.ToUpperInvariant()} ({LocalizationManager.Get(tagKey)})";
            m_modeValueLabel.color = def.mode == GameDifficultyMode.Normal
                ? SnackinatorTheme.CobaltHalo
                : (def.mode == GameDifficultyMode.Turbo ? SnackinatorTheme.AmberGlow : SnackinatorTheme.SunsetMagenta);
        }
    }

    private void RefreshVolumeReadouts()
    {
        bool muted = AudioSettingsManager.IsMuted;
        SetPercentText(m_masterPercentText, AudioSettingsManager.MasterVolume, muted);
        SetPercentText(m_musicPercentText, AudioSettingsManager.MusicVolume, muted);
        SetPercentText(m_effectsPercentText, AudioSettingsManager.EffectsVolume, muted);
        if (m_mutePillBg != null)
        {
            m_mutePillBg.color = muted ? SnackinatorTheme.SunsetMagenta : SnackinatorTheme.DeepIndigo;
        }
        if (m_mutePillLabel != null)
        {
            m_mutePillLabel.text = LocalizationManager.Get("lbl_mute_short");
            m_mutePillLabel.color = muted ? SnackinatorTheme.IceWhite : SnackinatorTheme.MutedLavender;
        }
    }

    private static void SetPercentText(TextMeshProUGUI target, float linear, bool muted)
    {
        if (target == null) return;
        int pct = Mathf.Clamp(Mathf.RoundToInt(linear * 100f), 0, 100);
        target.text = muted ? "0%" : $"{pct}%";
        target.color = muted ? SnackinatorTheme.SunsetMagenta : SnackinatorTheme.IceWhite;
    }

    private static void SetupSlider(Slider slider, float linearValue)
    {
        if (slider == null)
        {
            return;
        }
        slider.minValue = 0.0001f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(Mathf.Clamp(linearValue, 0.0001f, 1f));
    }

    private float ToLinear(float value, Slider slider)
    {
        if (slider != null && slider.minValue < 0f)
        {
            return Mathf.Pow(10f, value / 20f);
        }
        return Mathf.Clamp(value, 0.0001f, 1f);
    }

    public void ChangeMasterVolume(float value)
    {
        AudioSettingsManager.SetMasterVolume(ToLinear(value, m_masterVolumeSlider));
        RefreshVolumeReadouts();
    }

    public void SetMasterVolumeSlider()
    {
        SetupSlider(m_masterVolumeSlider, AudioSettingsManager.MasterVolume);
        RefreshVolumeReadouts();
    }

    public void ChangeMusicVolume(float value)
    {
        AudioSettingsManager.SetMusicVolume(ToLinear(value, m_musicVolumeSlider));
        RefreshVolumeReadouts();
    }

    public void SetMusicVolumeSlider()
    {
        SetupSlider(m_musicVolumeSlider, AudioSettingsManager.MusicVolume);
        RefreshVolumeReadouts();
    }

    public void ChangeEffectVolume(float value)
    {
        AudioSettingsManager.SetEffectsVolume(ToLinear(value, m_effectsVolumeSlider));
        RefreshVolumeReadouts();

        if (Time.unscaledTime - lastSfxPreviewTime >= sfxPreviewCooldown)
        {
            lastSfxPreviewTime = Time.unscaledTime;
            if (TryGetComponent(out AudioSource snackEffect) && snackEffect.clip != null)
            {
                snackEffect.PlayOneShot(snackEffect.clip, 0.65f);
            }
        }
    }

    public void SetEffectsVolumeSlider()
    {
        SetupSlider(m_effectsVolumeSlider, AudioSettingsManager.EffectsVolume);
        RefreshVolumeReadouts();
    }

    public void MuteMaster(bool mute)
    {
        AudioSettingsManager.SetMuted(mute);
        RefreshVolumeReadouts();
    }

    public void MuteMusic(bool mute)
    {
        AudioSettingsManager.SetMusicVolume(mute ? 0.0001f : AudioSettingsManager.DefaultMusic);
        SetupSlider(m_musicVolumeSlider, AudioSettingsManager.MusicVolume);
        RefreshVolumeReadouts();
    }

    public void MuteEffects(bool mute)
    {
        AudioSettingsManager.SetEffectsVolume(mute ? 0.0001f : AudioSettingsManager.DefaultEffects);
        SetupSlider(m_effectsVolumeSlider, AudioSettingsManager.EffectsVolume);
        RefreshVolumeReadouts();
    }

    public void SelectEnglish()
    {
        LocalizationManager.SetLanguage(GameLanguage.English);
        RefreshLanguageLabel();
    }

    public void SelectGerman()
    {
        LocalizationManager.SetLanguage(GameLanguage.German);
        RefreshLanguageLabel();
    }

    public void ToggleLanguage()
    {
        LocalizationManager.ToggleLanguage();
        RefreshLanguageLabel();
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        RefreshVolumeReadouts();
        RefreshLanguageLabel();
        RefreshModeSelector();
    }

    private void RefreshLanguageLabel()
    {
        if (m_languageButtonLabel != null)
        {
            m_languageButtonLabel.text = LocalizationManager.Get("lbl_lang_btn");
        }

        bool isEn = LocalizationManager.CurrentLanguage == GameLanguage.English;
        ApplySegmentStyle(m_langEnBg, m_langEnLabel, isEn);
        ApplySegmentStyle(m_langDeBg, m_langDeLabel, !isEn);
    }

    private static void ApplySegmentStyle(Image bg, TextMeshProUGUI lbl, bool active)
    {
        Color fill = active ? SnackinatorTheme.SunsetMagenta : SnackinatorTheme.DeepIndigo;
        if (bg != null)
        {
            if (bg.TryGetComponent(out UINeonButtonStyle style)) style.SetBaseFillColor(fill);
            else bg.color = fill;
        }
        if (lbl != null)
        {
            lbl.color = active ? SnackinatorTheme.IceWhite : SnackinatorTheme.MutedLavender;
        }
    }
}
