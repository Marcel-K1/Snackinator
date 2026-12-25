using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public static class AudioSettingsManager
{
    public const string MasterVolKey = "PlayerMasterVolumeLinear";
    public const string MusicVolKey = "PlayerMusicVolumeLinear";
    public const string EffectsVolKey = "PlayerEffectsVolumeLinear";
    public const string MasterMuteKey = "PlayerMasterMuted";

    public const float DefaultMaster = 0.85f;
    public const float DefaultMusic = 0.75f;
    public const float DefaultEffects = 0.85f;

    private static bool initialized;
    private static AudioMixer cachedMixer;
    private static AudioMixerGroup cachedEffectsGroup;
    private static AudioMixerGroup cachedMusicGroup;

    public static float MasterVolume => Mathf.Clamp(PlayerPrefs.GetFloat(MasterVolKey, DefaultMaster), 0.0001f, 1f);
    public static float MusicVolume => Mathf.Clamp(PlayerPrefs.GetFloat(MusicVolKey, DefaultMusic), 0.0001f, 1f);
    public static float EffectsVolume => Mathf.Clamp(PlayerPrefs.GetFloat(EffectsVolKey, DefaultEffects), 0.0001f, 1f);
    public static bool IsMuted => PlayerPrefs.GetInt(MasterMuteKey, 0) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (initialized)
        {
            ApplyAllToMixer();
            return;
        }
        initialized = true;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        DiscoverMixerFromScene();
        ApplyAllToMixer();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        DiscoverMixerFromScene();
        ApplyAllToMixer();
    }

    public static void RegisterMixer(AudioMixer mixer)
    {
        if (mixer == null)
        {
            return;
        }
        cachedMixer = mixer;
        CacheGroups(mixer);
        ApplyAllToMixer();
    }

    public static AudioMixerGroup GetEffectsMixerGroup()
    {
        if (cachedEffectsGroup == null)
        {
            DiscoverMixerFromScene();
        }
        return cachedEffectsGroup;
    }

    public static AudioMixerGroup GetMusicMixerGroup()
    {
        if (cachedMusicGroup == null)
        {
            DiscoverMixerFromScene();
        }
        return cachedMusicGroup;
    }

    private static void DiscoverMixerFromScene()
    {
        AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);
        for (int i = 0; i < sources.Length; i++)
        {
            AudioMixerGroup grp = sources[i] != null ? sources[i].outputAudioMixerGroup : null;
            if (grp == null) continue;
            if (cachedMixer == null && grp.audioMixer != null)
            {
                cachedMixer = grp.audioMixer;
            }
            if (grp.name == "Effects") cachedEffectsGroup = grp;
            else if (grp.name == "Music") cachedMusicGroup = grp;
        }

        if (cachedMixer != null)
        {
            CacheGroups(cachedMixer);
        }
    }

    private static void CacheGroups(AudioMixer mixer)
    {
        if (mixer == null) return;
        if (cachedEffectsGroup == null)
        {
            AudioMixerGroup[] eff = mixer.FindMatchingGroups("Effects");
            if (eff != null && eff.Length > 0) cachedEffectsGroup = eff[0];
        }
        if (cachedMusicGroup == null)
        {
            AudioMixerGroup[] mus = mixer.FindMatchingGroups("Music");
            if (mus != null && mus.Length > 0) cachedMusicGroup = mus[0];
        }
    }

    public static void SetMasterVolume(float linear)
    {
        float clamped = Mathf.Clamp(linear, 0.0001f, 1f);
        PlayerPrefs.SetFloat(MasterVolKey, clamped);
        PlayerPrefs.Save();
        ApplyAllToMixer();
    }

    public static void SetMusicVolume(float linear)
    {
        float clamped = Mathf.Clamp(linear, 0.0001f, 1f);
        PlayerPrefs.SetFloat(MusicVolKey, clamped);
        PlayerPrefs.Save();
        ApplyAllToMixer();
    }

    public static void SetEffectsVolume(float linear)
    {
        float clamped = Mathf.Clamp(linear, 0.0001f, 1f);
        PlayerPrefs.SetFloat(EffectsVolKey, clamped);
        PlayerPrefs.Save();
        ApplyAllToMixer();
    }

    public static void SetMuted(bool muted)
    {
        PlayerPrefs.SetInt(MasterMuteKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyAllToMixer();
    }

    public static void ApplyAllToMixer()
    {
        if (cachedMixer == null)
        {
            DiscoverMixerFromScene();
        }
        if (cachedMixer == null)
        {
            return;
        }

        bool muted = IsMuted;
        cachedMixer.SetFloat("MasterVolume", muted ? -80f : LinearToDb(MasterVolume));
        cachedMixer.SetFloat("MusicVolume", LinearToDb(MusicVolume));
        cachedMixer.SetFloat("EffectsVolume", LinearToDb(EffectsVolume));
        AudioListener.volume = muted ? 0f : 1f;
    }

    public static float LinearToDb(float linear)
    {
        if (linear <= 0.0002f)
        {
            return -80f;
        }
        return Mathf.Clamp(Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f, -80f, 0f);
    }
}
