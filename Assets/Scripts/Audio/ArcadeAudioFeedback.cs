using UnityEngine;

public class ArcadeAudioFeedback : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;

    [Header("Optional Clip Overrides (drop Unity AI audio clips here)")]
    [SerializeField] private AudioClip catchClip;
    [SerializeField] private AudioClip hazardClip;
    [SerializeField] private AudioClip powerUpClip;
    [SerializeField] private AudioClip feverClip;

    private AudioClip generatedHazard;
    private AudioClip generatedPowerUp;
    private AudioClip generatedFever;

    private void Awake()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
        }

        if (hazardClip == null) generatedHazard = BuildToneClip("SynthHazard", 220f, 88f, 0.22f, true);
        if (powerUpClip == null) generatedPowerUp = BuildToneClip("SynthPowerUp", 440f, 990f, 0.24f, false);
        if (feverClip == null) generatedFever = BuildChordClip("SynthFever", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.34f);
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged += HandleFeverChanged;
        }
    }

    private void Start()
    {
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged -= HandleFeverChanged;
            ComboSystem.Instance.OnFeverChanged += HandleFeverChanged;
        }
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged -= HandleFeverChanged;
        }
    }

    private void HandleFeverChanged(bool active, float remaining)
    {
        if (active && sfxSource != null)
        {
            sfxSource.pitch = 1f;
            AudioClip clip = feverClip != null ? feverClip : generatedFever;
            if (clip != null) sfxSource.PlayOneShot(clip, 0.9f);
        }
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null || sfxSource == null)
        {
            return;
        }

        if (snack.IsHazard || snack.ItemType == SnackItemType.ShrinkTrayMalus || snack.ItemType == SnackItemType.SkewTrayMalus)
        {
            sfxSource.pitch = snack.IsHazard ? 1f : 1.18f;
            AudioClip clip = hazardClip != null ? hazardClip : generatedHazard;
            if (clip != null) sfxSource.PlayOneShot(clip, 0.85f);
            return;
        }

        if (snack.ItemType == SnackItemType.MagnetPowerUp ||
            snack.ItemType == SnackItemType.TimeBonusPowerUp ||
            snack.ItemType == SnackItemType.FeverPowerUp)
        {
            sfxSource.pitch = 1f;
            AudioClip clip = powerUpClip != null ? powerUpClip : generatedPowerUp;
            if (clip != null) sfxSource.PlayOneShot(clip, 0.85f);
            return;
        }

        int combo = ComboSystem.Instance != null ? ComboSystem.Instance.CurrentCombo : 0;
        sfxSource.pitch = Mathf.Clamp(0.95f + combo * 0.045f, 0.95f, 1.55f);
        if (catchClip != null)
        {
            sfxSource.PlayOneShot(catchClip, 0.9f);
        }
    }

    private static AudioClip BuildToneClip(string name, float startFreq, float endFreq, float duration, bool buzz)
    {
        const int sampleRate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += freq / sampleRate;
            float wave = buzz
                ? (Mathf.Repeat(phase, 1f) < 0.5f ? 0.45f : -0.45f)
                : Mathf.Sin(phase * Mathf.PI * 2f) * 0.5f;
            float env = (1f - t) * Mathf.Clamp01(t * 25f);
            data[i] = wave * env;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildChordClip(string name, float[] freqs, float duration)
    {
        const int sampleRate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float sum = 0f;
            for (int f = 0; f < freqs.Length; f++)
            {
                sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * (i / (float)sampleRate));
            }
            float env = (1f - t) * Mathf.Clamp01(t * 30f);
            data[i] = (sum / freqs.Length) * 0.55f * env;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
