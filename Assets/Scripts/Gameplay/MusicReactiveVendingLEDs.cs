using UnityEngine;

public class MusicReactiveVendingLEDs : MonoBehaviour
{
    public static MusicReactiveVendingLEDs Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("Clean 2-Zone LED Renderers (Left/Right Rails, Top/Bottom Trim)")]
    [SerializeField] private SpriteRenderer[] ledStrips;
    [SerializeField] private int sideSegmentCount = 6;

    [Header("Reactivity & Beat Detection")]
    [SerializeField] private float sensitivity = 12f;
    [SerializeField] private float smoothAttack = 14f;
    [SerializeField] private float smoothDecay = 5.5f;
    [SerializeField] private float beatThresholdMultiplier = 1.28f;
    [SerializeField] private float minBeatEnergy = 0.16f;
    [SerializeField] private float beatCooldown = 0.28f;

    [Header("Restrained 80s Brightness & Pulse")]
    [SerializeField] private float minAlpha = 0.38f;
    [SerializeField] private float maxAlpha = 0.86f;
    [SerializeField] private float widthPulseScale = 0.32f;
    [SerializeField] private float beatFlashBoost = 0.24f;

    [Header("Harmonious 80s Palette (Overridden by Active Machine Theme)")]
    [SerializeField] private Color primaryColor = new Color(0.180f, 0.769f, 0.714f, 1f);   // #2EC4B6
    [SerializeField] private Color secondaryColor = new Color(0.961f, 0.651f, 0.137f, 1f); // #F5A623
    [SerializeField] private Color feverColor = new Color(0.910f, 0.365f, 0.290f, 1f);     // #E85D4A

    private readonly float[] spectrum = new float[128];
    private Vector3[] baseScales;
    private float smoothedBass;
    private float smoothedMid;
    private float smoothedTreble;
    private float smoothedEnergy;
    private float averageEnergy = 0.14f;
    private float beatTimer;
    private float beatFlash;

    public float BassEnergy => smoothedBass;
    public float MidEnergy => smoothedMid;
    public float TrebleEnergy => smoothedTreble;
    public float NormalizedEnergy => smoothedEnergy;
    public float BeatFlash => beatFlash;
    public bool IsBeatPeak { get; private set; }
    public bool HasLiveAudioSpectrum { get; private set; }
    public Color PrimaryColor => primaryColor;
    public Color SecondaryColor => secondaryColor;
    public Color FeverColor => feverColor;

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

    private void Start()
    {
        MachineThemeDefinition theme = ProgressionManager.GetSelectedMachineTheme();
        primaryColor = theme.primaryLedColor;
        secondaryColor = theme.secondaryLedColor;
        feverColor = theme.feverLedColor;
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
        beatFlash = Mathf.Max(0f, beatFlash - dt * 4.2f);
        IsBeatPeak = false;

        float rawBass = 0f;
        float rawMid = 0f;
        float rawTreble = 0f;

        bool hasLiveSpectrum = false;
        if (musicSource != null && musicSource.isPlaying && !AudioListener.pause && musicSource.volume > 0.001f)
        {
            musicSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            float total = 0f;
            for (int i = 0; i < 64; i++)
            {
                float v = spectrum[i];
                total += v;
                if (i <= 5) rawBass += v;
                else if (i <= 24) rawMid += v;
                else rawTreble += v;
            }
            hasLiveSpectrum = total > 0.00025f;
        }
        HasLiveAudioSpectrum = hasLiveSpectrum;

        if (hasLiveSpectrum)
        {
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.4f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.2f);
            rawTreble = Mathf.Clamp01((rawTreble / 39f) * sensitivity * 3.0f);
        }
        else
        {
            float t = Time.unscaledTime;
            rawBass = 0.25f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.4f)), 4f);
            rawMid = 0.20f + 0.28f * Mathf.Abs(Mathf.Sin(t * 1.6f + 0.5f));
            rawTreble = 0.16f + 0.22f * Mathf.Abs(Mathf.Sin(t * 3.2f + 1.1f));
        }

        float bassRate = rawBass > smoothedBass ? smoothAttack : smoothDecay;
        float midRate = rawMid > smoothedMid ? smoothAttack : smoothDecay;
        float trebleRate = rawTreble > smoothedTreble ? smoothAttack : smoothDecay;
        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * bassRate));
        smoothedMid = Mathf.Lerp(smoothedMid, rawMid, Mathf.Clamp01(dt * midRate));
        smoothedTreble = Mathf.Lerp(smoothedTreble, rawTreble, Mathf.Clamp01(dt * trebleRate));

        float combined = Mathf.Clamp01(smoothedBass * 0.55f + smoothedMid * 0.30f + smoothedTreble * 0.15f);
        float energyRate = combined > smoothedEnergy ? smoothAttack : smoothDecay;
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, combined, Mathf.Clamp01(dt * energyRate));

        averageEnergy = Mathf.Lerp(averageEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.3f));
        if (beatTimer <= 0f && smoothedBass > minBeatEnergy && smoothedBass > averageEnergy * beatThresholdMultiplier)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 1.0f;
        }

        if (ledStrips == null || ledStrips.Length == 0)
        {
            return;
        }

        bool isFever = ComboSystem.Instance != null && ComboSystem.Instance.IsFeverActive;
        int combo = ComboSystem.Instance != null ? ComboSystem.Instance.CurrentCombo : 0;
        float comboWarmth = Mathf.Clamp01((combo - 2) / 10f);
        float feverPulse = isFever ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f)) : 0f;

        Color sideBase = isFever
            ? Color.Lerp(secondaryColor, feverColor, feverPulse)
            : Color.Lerp(primaryColor, secondaryColor, comboWarmth * 0.65f);

        Color trimBase = isFever
            ? Color.Lerp(feverColor, secondaryColor, feverPulse)
            : secondaryColor;

        int totalSegs = ledStrips.Length;
        for (int i = 0; i < totalSegs; i++)
        {
            SpriteRenderer sr = ledStrips[i];
            if (sr == null)
            {
                continue;
            }

            bool isSideRail = sideSegmentCount > 0 && i < sideSegmentCount * 2;
            Color zoneCol = isSideRail ? sideBase : trimBase;
            float brightness;

            if (isSideRail)
            {
                int localIdx = i % sideSegmentCount;
                float heightFrac = localIdx / (float)Mathf.Max(1, sideSegmentCount - 1);
                float vuLevel = Mathf.Clamp01(smoothedBass * 1.1f + smoothedMid * 0.35f + (isFever ? 0.35f : 0f));
                brightness = heightFrac <= vuLevel + 0.22f ? 1.0f : 0.44f;
            }
            else
            {
                // Top & bottom trim pulse calmly on the beat
                brightness = Mathf.Clamp01(0.55f + smoothedBass * 0.35f + beatFlash * 0.35f);
            }

            float whiteLift = Mathf.Clamp01(beatFlash * beatFlashBoost * (isSideRail ? 0.6f : 1.0f));
            Color finalCol = Color.Lerp(zoneCol, Color.white, whiteLift);
            finalCol.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, brightness * (0.75f + smoothedEnergy * 0.25f)));
            sr.color = finalCol;

            if (baseScales != null && i < baseScales.Length)
            {
                Vector3 bs = baseScales[i];
                float pulse = 1f + (smoothedBass * 0.45f + beatFlash * 0.35f) * widthPulseScale;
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
}
