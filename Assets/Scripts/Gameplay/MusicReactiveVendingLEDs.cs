using UnityEngine;

public class MusicReactiveVendingLEDs : MonoBehaviour
{
    public static MusicReactiveVendingLEDs Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("LED Strip Renderers")]
    [SerializeField] private SpriteRenderer[] ledStrips;

    [Header("Reactivity Tuning")]
    [SerializeField] private float sensitivity = 12f;
    [SerializeField] private float smoothAttack = 14f;
    [SerializeField] private float smoothDecay = 5.5f;
    [SerializeField] private float beatThresholdMultiplier = 1.32f;
    [SerializeField] private float minBeatEnergy = 0.22f;
    [SerializeField] private float beatCooldown = 0.28f;
    [SerializeField] private float colorCycleSpeed = 0.16f;
    [SerializeField] private float minAlpha = 0.35f;
    [SerializeField] private float maxAlpha = 0.96f;
    [SerializeField] private float widthPulseScale = 0.55f;

    [Header("Neon Palette")]
    [SerializeField] private Color colorCyan = new Color(0.16f, 0.92f, 1f, 1f);
    [SerializeField] private Color colorMagenta = new Color(1f, 0.28f, 0.78f, 1f);
    [SerializeField] private Color colorGold = new Color(1f, 0.84f, 0.20f, 1f);
    [SerializeField] private Color colorLime = new Color(0.28f, 1f, 0.56f, 1f);

    private readonly float[] spectrum = new float[64];
    private Vector3[] baseScales;
    private float smoothedBass;
    private float smoothedMid;
    private float smoothedEnergy;
    private float averageEnergy = 0.15f;
    private float beatTimer;
    private float colorPhase;

    public float BassEnergy => smoothedBass;
    public float MidEnergy => smoothedMid;
    public float NormalizedEnergy => smoothedEnergy;
    public bool IsBeatPeak { get; private set; }

    private void Awake()
    {
        Instance = this;
        if (musicSource == null)
        {
            AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude);
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null && sources[i].loop && sources[i].clip != null)
                {
                    musicSource = sources[i];
                    break;
                }
            }
        }

        if (ledStrips != null)
        {
            baseScales = new Vector3[ledStrips.Length];
            for (int i = 0; i < ledStrips.Length; i++)
            {
                if (ledStrips[i] != null)
                {
                    baseScales[i] = ledStrips[i].transform.localScale;
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        beatTimer = Mathf.Max(0f, beatTimer - dt);
        IsBeatPeak = false;

        float rawBass = 0f;
        float rawMid = 0f;
        float rawTreble = 0f;
        int dominantBin = 0;
        float dominantVal = 0f;

        bool hasLiveSpectrum = false;
        if (musicSource != null && musicSource.isPlaying && !AudioListener.pause && musicSource.volume > 0.001f)
        {
            musicSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            float total = 0f;
            for (int i = 0; i < 36; i++)
            {
                float v = spectrum[i];
                total += v;
                if (v > dominantVal)
                {
                    dominantVal = v;
                    dominantBin = i;
                }
                if (i <= 4) rawBass += v;
                else if (i <= 16) rawMid += v;
                else rawTreble += v;
            }
            hasLiveSpectrum = total > 0.0005f;
        }

        if (hasLiveSpectrum)
        {
            rawBass = Mathf.Clamp01((rawBass / 5f) * sensitivity * 1.4f);
            rawMid = Mathf.Clamp01((rawMid / 12f) * sensitivity * 2.1f);
            rawTreble = Mathf.Clamp01((rawTreble / 19f) * sensitivity * 3.0f);
        }
        else
        {
            // Subtle breathing ambient pulse when audio is muted/silent in editor/background
            float t = Time.unscaledTime;
            rawBass = 0.25f + 0.22f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.2f)), 3f);
            rawMid = 0.20f + 0.16f * Mathf.Abs(Mathf.Sin(t * 1.5f + 0.7f));
            rawTreble = 0.14f + 0.12f * Mathf.Abs(Mathf.Sin(t * 3.1f + 1.2f));
            dominantBin = Mathf.RoundToInt(18f + 10f * Mathf.Sin(t * 0.5f));
        }

        float bassRate = rawBass > smoothedBass ? smoothAttack : smoothDecay;
        float midRate = rawMid > smoothedMid ? smoothAttack : smoothDecay;
        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * bassRate));
        smoothedMid = Mathf.Lerp(smoothedMid, rawMid, Mathf.Clamp01(dt * midRate));

        float combined = Mathf.Clamp01(smoothedBass * 0.55f + smoothedMid * 0.30f + rawTreble * 0.15f);
        float energyRate = combined > smoothedEnergy ? smoothAttack : smoothDecay;
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, combined, Mathf.Clamp01(dt * energyRate));

        averageEnergy = Mathf.Lerp(averageEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.2f));
        if (beatTimer <= 0f && smoothedBass > minBeatEnergy && smoothedBass > averageEnergy * beatThresholdMultiplier)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
        }

        float pitchShift = Mathf.Clamp01(dominantBin / 35f);
        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedMid * 0.18f)) % 1f;
        float hueCursor = (colorPhase + pitchShift * 0.22f) % 1f;

        Color baseColor = EvaluateNeonPalette(hueCursor);
        Color accentColor = EvaluateNeonPalette((hueCursor + 0.33f) % 1f);

        float alpha = Mathf.Lerp(minAlpha, maxAlpha, smoothedEnergy);
        float pulseWidth = 1f + smoothedBass * widthPulseScale;

        if (ledStrips == null)
        {
            return;
        }

        for (int i = 0; i < ledStrips.Length; i++)
        {
            SpriteRenderer sr = ledStrips[i];
            if (sr == null)
            {
                continue;
            }

            Color c = (i % 2 == 0) ? baseColor : accentColor;
            c = Color.Lerp(c, Color.white, IsBeatPeak ? 0.38f : smoothedBass * 0.18f);
            c.a = alpha;
            sr.color = c;

            if (baseScales != null && i < baseScales.Length)
            {
                Vector3 bs = baseScales[i];
                // Always pulse the thinner axis (glow thickness)
                if (bs.x <= bs.y)
                {
                    sr.transform.localScale = new Vector3(bs.x * pulseWidth, bs.y, bs.z);
                }
                else
                {
                    sr.transform.localScale = new Vector3(bs.x, bs.y * pulseWidth, bs.z);
                }
            }
        }
    }

    private Color EvaluateNeonPalette(float t)
    {
        float seg = t * 4f;
        if (seg < 1f) return Color.Lerp(colorCyan, colorMagenta, seg);
        if (seg < 2f) return Color.Lerp(colorMagenta, colorGold, seg - 1f);
        if (seg < 3f) return Color.Lerp(colorGold, colorLime, seg - 2f);
        return Color.Lerp(colorLime, colorCyan, seg - 3f);
    }
}
