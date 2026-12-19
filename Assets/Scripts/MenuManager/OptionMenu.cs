using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class OptionMenu : MonoBehaviour
{
    private const string MasterVolKey = "PlayerMasterVolumeLinear";
    private const string MusicVolKey = "PlayerMusicVolumeLinear";
    private const string EffectsVolKey = "PlayerEffectsVolumeLinear";
    private const float DefaultLinearVolume = 0.8f;

    [SerializeField] private AudioMixer m_masterMixer;
    [SerializeField] private Slider m_masterVolumeSlider;
    [SerializeField] private Slider m_musicVolumeSlider;
    [SerializeField] private Slider m_effectsVolumeSlider;

    private float m_savedMasterDb;
    private float m_savedMusicDb;
    private float m_savedEffectsDb;

    private void Start()
    {
        float master = PlayerPrefs.GetFloat(MasterVolKey, DefaultLinearVolume);
        float music = PlayerPrefs.GetFloat(MusicVolKey, DefaultLinearVolume);
        float effects = PlayerPrefs.GetFloat(EffectsVolKey, DefaultLinearVolume);

        SetupSlider(m_masterVolumeSlider, master);
        SetupSlider(m_musicVolumeSlider, music);
        SetupSlider(m_effectsVolumeSlider, effects);

        ApplyMixerDb("MasterVolume", LinearToDb(master));
        ApplyMixerDb("MusicVolume", LinearToDb(music));
        ApplyMixerDb("EffectsVolume", LinearToDb(effects));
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

    private static float LinearToDb(float linear)
    {
        return Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;
    }

    private void ApplyMixerDb(string parameterName, float db)
    {
        if (m_masterMixer != null)
        {
            m_masterMixer.SetFloat(parameterName, db);
        }
    }

    public void ChangeMasterVolume(float value)
    {
        float linear = ToLinear(value, m_masterVolumeSlider);
        PlayerPrefs.SetFloat(MasterVolKey, linear);
        PlayerPrefs.Save();
        ApplyMixerDb("MasterVolume", LinearToDb(linear));
    }

    public void SetMasterVolumeSlider()
    {
        float linear = PlayerPrefs.GetFloat(MasterVolKey, DefaultLinearVolume);
        SetupSlider(m_masterVolumeSlider, linear);
    }

    public void ChangeMusicVolume(float value)
    {
        float linear = ToLinear(value, m_musicVolumeSlider);
        PlayerPrefs.SetFloat(MusicVolKey, linear);
        PlayerPrefs.Save();
        ApplyMixerDb("MusicVolume", LinearToDb(linear));
    }

    public void SetMusicVolumeSlider()
    {
        float linear = PlayerPrefs.GetFloat(MusicVolKey, DefaultLinearVolume);
        SetupSlider(m_musicVolumeSlider, linear);
    }

    public void ChangeEffectVolume(float value)
    {
        float linear = ToLinear(value, m_effectsVolumeSlider);
        PlayerPrefs.SetFloat(EffectsVolKey, linear);
        PlayerPrefs.Save();
        ApplyMixerDb("EffectsVolume", LinearToDb(linear));

        if (TryGetComponent(out AudioSource snackEffect))
        {
            snackEffect.Play();
        }
    }

    public void SetEffectsVolumeSlider()
    {
        float linear = PlayerPrefs.GetFloat(EffectsVolKey, DefaultLinearVolume);
        SetupSlider(m_effectsVolumeSlider, linear);
    }

    public void MuteMaster(bool mute)
    {
        if (m_masterMixer == null)
        {
            return;
        }
        if (mute)
        {
            if (m_masterMixer.GetFloat("MasterVolume", out float volume))
            {
                m_savedMasterDb = volume;
            }
            m_masterMixer.SetFloat("MasterVolume", -80f);
        }
        else
        {
            m_masterMixer.SetFloat("MasterVolume", m_savedMasterDb);
        }
    }

    public void MuteMusic(bool mute)
    {
        if (m_masterMixer == null)
        {
            return;
        }
        if (mute)
        {
            if (m_masterMixer.GetFloat("MusicVolume", out float volume))
            {
                m_savedMusicDb = volume;
            }
            m_masterMixer.SetFloat("MusicVolume", -80f);
        }
        else
        {
            m_masterMixer.SetFloat("MusicVolume", m_savedMusicDb);
        }
    }

    public void MuteEffects(bool mute)
    {
        if (m_masterMixer == null)
        {
            return;
        }
        if (mute)
        {
            if (m_masterMixer.GetFloat("EffectsVolume", out float volume))
            {
                m_savedEffectsDb = volume;
            }
            m_masterMixer.SetFloat("EffectsVolume", -80f);
        }
        else
        {
            m_masterMixer.SetFloat("EffectsVolume", m_savedEffectsDb);
        }
    }
}
