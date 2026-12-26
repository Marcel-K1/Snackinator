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

    [Header("Language Toggle")]
    [SerializeField] private Button m_languageButton;
    [SerializeField] private TextMeshProUGUI m_languageButtonLabel;

    [Header("Bonus & Malus Item Guide (Settings)")]
    [SerializeField] private Button m_itemGuideButton;
    [SerializeField] private ItemGuidePanelUI m_itemGuidePanel;

    [Header("SFX Slider Preview")]
    [SerializeField] private float sfxPreviewCooldown = 0.16f;

    private float lastSfxPreviewTime = -10f;
    private bool runtimeListenersBound;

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
            m_muteToggle.onValueChanged.AddListener(MuteMaster);
        }
        if (m_itemGuideButton != null)
        {
            m_itemGuideButton.onClick.AddListener(OpenItemGuide);
        }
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
        if (slider.handleRect != null && slider.handleRect.parent is RectTransform handleArea)
        {
            handleArea.anchorMin = new Vector2(0f, 0f);
            handleArea.anchorMax = new Vector2(1f, 1f);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
        }
        if (slider.fillRect != null && slider.fillRect.parent is RectTransform fillArea)
        {
            fillArea.anchorMin = new Vector2(0f, 0.2f);
            fillArea.anchorMax = new Vector2(1f, 0.8f);
            fillArea.offsetMin = new Vector2(2f, 0f);
            fillArea.offsetMax = new Vector2(-2f, 0f);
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
        RefreshLanguageLabel();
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
    }

    public void SetMasterVolumeSlider()
    {
        SetupSlider(m_masterVolumeSlider, AudioSettingsManager.MasterVolume);
    }

    public void ChangeMusicVolume(float value)
    {
        AudioSettingsManager.SetMusicVolume(ToLinear(value, m_musicVolumeSlider));
    }

    public void SetMusicVolumeSlider()
    {
        SetupSlider(m_musicVolumeSlider, AudioSettingsManager.MusicVolume);
    }

    public void ChangeEffectVolume(float value)
    {
        AudioSettingsManager.SetEffectsVolume(ToLinear(value, m_effectsVolumeSlider));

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
    }

    public void MuteMaster(bool mute)
    {
        AudioSettingsManager.SetMuted(mute);
    }

    public void MuteMusic(bool mute)
    {
        AudioSettingsManager.SetMusicVolume(mute ? 0.0001f : AudioSettingsManager.DefaultMusic);
        SetupSlider(m_musicVolumeSlider, AudioSettingsManager.MusicVolume);
    }

    public void MuteEffects(bool mute)
    {
        AudioSettingsManager.SetEffectsVolume(mute ? 0.0001f : AudioSettingsManager.DefaultEffects);
        SetupSlider(m_effectsVolumeSlider, AudioSettingsManager.EffectsVolume);
    }

    public void ToggleLanguage()
    {
        LocalizationManager.ToggleLanguage();
        RefreshLanguageLabel();
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        RefreshLanguageLabel();
    }

    private void RefreshLanguageLabel()
    {
        if (m_languageButtonLabel != null)
        {
            m_languageButtonLabel.text = LocalizationManager.Get("lbl_lang_btn");
        }
    }
}
