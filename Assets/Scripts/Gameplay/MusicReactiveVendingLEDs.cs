using UnityEngine;

public class MusicReactiveVendingLEDs : MonoBehaviour
{
    public static MusicReactiveVendingLEDs Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("Segmented 80s LED Renderers (Left, Right, Top, Bottom)")]
    [SerializeField] private SpriteRenderer[] ledStrips;
    [SerializeField] private int sideSegmentCount = 6;

    [Header("Reactivity & Beat Detection")]
    [SerializeField] private float sensitivity = 15f;
    [SerializeField] private float smoothAttack = 18f;
    [SerializeField] private float smoothDecay = 6.2f;
    [SerializeField] private float beatThresholdMultiplier = 1.26f;
    [SerializeField] private float minBeatEnergy = 0.16f;
    [SerializeField] private float beatCooldown = 0.24f;
    [SerializeField] private float colorCycleSpeed = 0.28f;
    [SerializeField] private float chaseSpeed = 2.6f;

    [Header("80s Brightness & Pulse")]
    [SerializeField] private float minAlpha = 0.72f;
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private float widthPulseScale = 0.92f;
    [SerializeField] private float beatFlashBoost = 0.55f;

    [Header("Funky 80s Neon Palette")]
    [SerializeField] private Color hotMagenta = new Color(1.00f, 0.09f, 0.78f, 1f);
    [SerializeField] private Color electricCyan = new Color(0.00f, 0.96f, 1.00f, 1f);
    [SerializeField] private Color laserViolet = new Color(0.65f, 0.22f, 1.00f, 1f);
    [SerializeField] private Color acidYellow = new Color(1.00f, 0.91f, 0.12f, 1f);
    [SerializeField] private Color synthLime = new Color(0.22f, 1.00f, 0.47f, 1f);

    private readonly float[] spectrum = new float[128];
    private Vector3[] baseScales;
    private float smoothedBass;
    private float smoothedMid;
    private float smoothedTreble;
    private float smoothedEnergy;
    private float averageEnergy = 0.14f;
    private float beatTimer;
    private float beatFlash;
    private float colorPhase;
    private float chasePhase;
    private float chaseDirection = 1f;
    private float lastBeatTime = -10f;
    private float estimatedTempoFactor = 1.0f;

    public float BassEnergy => smoothedBass;
    public float MidEnergy => smoothedMid;
    public float TrebleEnergy => smoothedTreble;
    public float NormalizedEnergy => smoothedEnergy;
    public float DominantPitchNorm { get; private set; }
    public float RhythmTempoFactor => estimatedTempoFactor;
    public bool IsBeatPeak { get; private set; }
    public bool HasLiveAudioSpectrum { get; private set; }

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
        beatFlash = Mathf.Max(0f, beatFlash - dt * 5.2f);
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
            for (int i = 0; i < 64; i++)
            {
                float v = spectrum[i];
                total += v;
                if (v > dominantVal)
                {
                    dominantVal = v;
                    dominantBin = i;
                }
                if (i <= 5) rawBass += v;
                else if (i <= 24) rawMid += v;
                else rawTreble += v;
            }
            hasLiveSpectrum = total > 0.00025f;
        }
        HasLiveAudioSpectrum = hasLiveSpectrum;

        if (hasLiveSpectrum)
        {
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.55f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.55f);
            rawTreble = Mathf.Clamp01((rawTreble / 39f) * sensitivity * 3.85f);
            DominantPitchNorm = Mathf.Clamp01(dominantBin / 48f);
        }
        else
        {
            // Energetic 80s synthwave fallback when muted/headless
            float t = Time.unscaledTime;
            rawBass = 0.35f + 0.45f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.65f)), 4f);
            rawMid = 0.28f + 0.35f * Mathf.Abs(Mathf.Sin(t * 1.85f + 0.6f));
            rawTreble = 0.24f + 0.30f * Mathf.Abs(Mathf.Sin(t * 4.2f + 1.1f));
            DominantPitchNorm = 0.5f + 0.4f * Mathf.Sin(t * 0.7f);
        }

        float bassRate = rawBass > smoothedBass ? smoothAttack : smoothDecay;
        float midRate = rawMid > smoothedMid ? smoothAttack : smoothDecay;
        float trebleRate = rawTreble > smoothedTreble ? smoothAttack : smoothDecay;
        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * bassRate));
        smoothedMid = Mathf.Lerp(smoothedMid, rawMid, Mathf.Clamp01(dt * midRate));
        smoothedTreble = Mathf.Lerp(smoothedTreble, rawTreble, Mathf.Clamp01(dt * trebleRate));

        float combined = Mathf.Clamp01(smoothedBass * 0.50f + smoothedMid * 0.32f + smoothedTreble * 0.18f);
        float energyRate = combined > smoothedEnergy ? smoothAttack : smoothDecay;
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, combined, Mathf.Clamp01(dt * energyRate));

        averageEnergy = Mathf.Lerp(averageEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.4f));
        if (beatTimer <= 0f && smoothedBass > minBeatEnergy && smoothedBass > averageEnergy * beatThresholdMultiplier)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 1.0f;

            float now = Time.unscaledTime;
            float deltaBeat = now - lastBeatTime;
            if (deltaBeat >= 0.25f && deltaBeat <= 1.25f)
            {
                float bpm = 60f / deltaBeat;
                float targetTempo = Mathf.Clamp(bpm / 118f, 0.85f, 1.45f);
                estimatedTempoFactor = Mathf.Lerp(estimatedTempoFactor, targetTempo, 0.32f);
            }
            lastBeatTime = now;

            // Funky reversal of chase wave on strong kicks!
            if (smoothedBass > 0.58f && Random.value < 0.45f)
            {
                chaseDirection = -chaseDirection;
            }
        }

        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedMid * 0.42f + smoothedTreble * 0.18f)) % 1f;
        chasePhase += dt * chaseDirection * (chaseSpeed + smoothedBass * 3.8f);

        if (ledStrips == null || ledStrips.Length == 0)
        {
            return;
        }

        int totalSegs = ledStrips.Length;
        for (int i = 0; i < totalSegs; i++)
        {
            SpriteRenderer sr = ledStrips[i];
            if (sr == null)
            {
                continue;
            }

            float segNorm = i / (float)Mathf.Max(1, totalSegs);
            // Traveling funky 80s neon rainbow wave + pitch offset
            float wave = 0.5f + 0.5f * Mathf.Sin((segNorm * Mathf.PI * 4f) + chasePhase);
            float hue = Mathf.Repeat(colorPhase + segNorm * 0.85f + DominantPitchNorm * 0.28f, 1f);
            Color neon = Evaluate80sPalette(hue);

            // Side VU-meter effect: lower segments react strongly to bass, upper segments to mid/treble
            float vuBoost = 1f;
            if (sideSegmentCount > 0 && i < sideSegmentCount * 2)
            {
                int localIdx = i % sideSegmentCount;
                float heightFrac = localIdx / (float)Mathf.Max(1, sideSegmentCount - 1);
                float level = Mathf.Clamp01(smoothedBass * 1.15f + smoothedMid * 0.45f);
                vuBoost = heightFrac <= level + 0.18f ? 1.25f : 0.70f;
            }

            float whiteFlash = Mathf.Clamp01(beatFlash * beatFlashBoost + wave * 0.18f + smoothedTreble * 0.16f);
            Color finalCol = Color.Lerp(neon, Color.white, whiteFlash);
            finalCol.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, Mathf.Clamp01(smoothedEnergy * 0.7f + wave * 0.5f) * vuBoost));
            sr.color = finalCol;

            if (baseScales != null && i < baseScales.Length)
            {
                Vector3 bs = baseScales[i];
                float pulse = 1f + (smoothedBass * 0.65f + wave * 0.22f + beatFlash * 0.38f) * widthPulseScale;
                if (bs.x <= bs.y)
                {
                    sr.transform.localScale = new Vector3(bs.x * pulse, bs.y, bs.z);
                }
                else
                {
                    sr.transform.localScale = new Vector3(bs.x, bs.y * pulse, bs.z);
                }
            }
        }
    }

    private Color Evaluate80sPalette(float t)
    {
        float seg = t * 5f;
        if (seg < 1f) return Color.Lerp(hotMagenta, electricCyan, seg);
        if (seg < 2f) return Color.Lerp(electricCyan, acidYellow, seg - 1f);
        if (seg < 3f) return Color.Lerp(acidYellow, synthLime, seg - 2f);
        if (seg < 4f) return Color.Lerp(synthLime, laserViolet, seg - 3f);
        return Color.Lerp(laserViolet, hotMagenta, seg - 4f);
    }
}
