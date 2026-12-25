using UnityEngine;

public class MusicReactiveVendingLEDs : MonoBehaviour
{
    public static MusicReactiveVendingLEDs Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("LED Rail Renderers (Left/Right Rails, Top/Bottom Trim)")]
    [SerializeField] private SpriteRenderer[] ledStrips;
    [SerializeField] private int sideSegmentCount = 6;

    [Header("80s Disco Primary Lighting (Real Point Lights + Glass Wash)")]
    [SerializeField] private Light[] discoPointLights;
    [SerializeField] private SpriteRenderer interiorDiscoWash;
    [SerializeField] private float minLightIntensity = 3.2f;
    [SerializeField] private float maxLightIntensity = 9.0f;
    [SerializeField] private float washMinAlpha = 0.08f;
    [SerializeField] private float washMaxAlpha = 0.24f;

    [Header("Reactivity & Beat Detection")]
    [SerializeField] private float sensitivity = 14f;
    [SerializeField] private float smoothAttack = 16f;
    [SerializeField] private float smoothDecay = 5.8f;
    [SerializeField] private float beatThresholdMultiplier = 1.24f;
    [SerializeField] private float minBeatEnergy = 0.14f;
    [SerializeField] private float beatCooldown = 0.25f;
    [SerializeField] private float colorCycleSpeed = 0.24f;
    [SerializeField] private float chaseSpeed = 2.1f;

    [Header("Brightness & Pulse")]
    [SerializeField] private float minAlpha = 0.56f;
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private float widthPulseScale = 0.50f;
    [SerializeField] private float beatFlashBoost = 0.42f;

    [Header("Vibrant 80s Disco Palette (No Blue/Purple Monotony!)")]
    [SerializeField] private Color[] discoPalette =
    {
        new Color(1.000f, 0.353f, 0.306f, 1f), // Coral #FF5A4E
        new Color(1.000f, 0.722f, 0.180f, 1f), // Amber Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Mint / Turq #28E5C0
        new Color(1.000f, 0.957f, 0.839f, 1f), // Warm White #FFF4D6
        new Color(1.000f, 0.200f, 0.267f, 1f), // Signal Red #FF3344
    };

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
    private float themePhaseBias;

    public float BassEnergy => smoothedBass;
    public float MidEnergy => smoothedMid;
    public float TrebleEnergy => smoothedTreble;
    public float NormalizedEnergy => smoothedEnergy;
    public float BeatFlash => beatFlash;
    public bool IsBeatPeak { get; private set; }
    public bool HasLiveAudioSpectrum { get; private set; }
    public Color PrimaryColor => discoPalette != null && discoPalette.Length > 2 ? discoPalette[2] : Color.cyan;
    public Color SecondaryColor => discoPalette != null && discoPalette.Length > 1 ? discoPalette[1] : Color.yellow;
    public Color FeverColor => discoPalette != null && discoPalette.Length > 4 ? discoPalette[4] : Color.red;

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
                if (ledStrips[i] != null) baseScales[i] = ledStrips[i].transform.localScale;
            }
        }
    }

    private void Start()
    {
        // Bias disco palette phase slightly per purchased Vending Machine Theme so themes stay distinct!
        int themeIdx = ProgressionManager.GetSelectedMachineTheme().index;
        themePhaseBias = themeIdx * 0.22f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        beatTimer = Mathf.Max(0f, beatTimer - dt);
        beatFlash = Mathf.Max(0f, beatFlash - dt * 4.5f);
        IsBeatPeak = false;

        float rawBass = 0f;
        float rawMid = 0f;
        float rawTreble = 0f;

        bool hasLiveSpectrum = false;
        if (musicSource != null && musicSource.isPlaying && !AudioListener.pause && AudioListener.volume > 0.001f && musicSource.volume > 0.001f)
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
            hasLiveSpectrum = total > 0.00022f;
        }
        HasLiveAudioSpectrum = hasLiveSpectrum;

        if (hasLiveSpectrum)
        {
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.5f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.4f);
            rawTreble = Mathf.Clamp01((rawTreble / 39f) * sensitivity * 3.2f);
        }
        else
        {
            float t = Time.unscaledTime;
            rawBass = 0.30f + 0.48f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.55f)), 4f);
            rawMid = 0.26f + 0.34f * Mathf.Abs(Mathf.Sin(t * 1.75f + 0.5f));
            rawTreble = 0.22f + 0.28f * Mathf.Abs(Mathf.Sin(t * 3.4f + 1.1f));
        }

        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * (rawBass > smoothedBass ? smoothAttack : smoothDecay)));
        smoothedMid = Mathf.Lerp(smoothedMid, rawMid, Mathf.Clamp01(dt * (rawMid > smoothedMid ? smoothAttack : smoothDecay)));
        smoothedTreble = Mathf.Lerp(smoothedTreble, rawTreble, Mathf.Clamp01(dt * (rawTreble > smoothedTreble ? smoothAttack : smoothDecay)));

        float combined = Mathf.Clamp01(smoothedBass * 0.52f + smoothedMid * 0.30f + smoothedTreble * 0.18f);
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, combined, Mathf.Clamp01(dt * (combined > smoothedEnergy ? smoothAttack : smoothDecay)));

        averageEnergy = Mathf.Lerp(averageEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.3f));
        if (beatTimer <= 0f && smoothedBass > minBeatEnergy && smoothedBass > averageEnergy * beatThresholdMultiplier)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 1.0f;
        }

        bool isFever = ComboSystem.Instance != null && ComboSystem.Instance.IsFeverActive;
        float speedMult = isFever ? 1.85f : 1.0f;
        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedMid * 0.32f) * speedMult) % 1f;
        chasePhase += dt * (chaseSpeed + smoothedBass * 2.8f) * speedMult;

        // 1. Update 20 LED Rail Strips in vibrant 80s disco wave
        if (ledStrips != null && ledStrips.Length > 0)
        {
            int totalSegs = ledStrips.Length;
            for (int i = 0; i < totalSegs; i++)
            {
                SpriteRenderer sr = ledStrips[i];
                if (sr == null) continue;

                float segNorm = i / (float)Mathf.Max(1, totalSegs);
                float hueT = Mathf.Repeat(colorPhase + themePhaseBias + segNorm * 0.90f, 1f);
                Color zoneCol = EvaluateDisco(hueT);

                float wave = 0.5f + 0.5f * Mathf.Sin(segNorm * Mathf.PI * 4f + chasePhase);
                float brightness = Mathf.Clamp01(0.50f + smoothedBass * 0.35f + wave * 0.25f + beatFlash * 0.30f);

                bool isSideRail = sideSegmentCount > 0 && i < sideSegmentCount * 2;
                if (isSideRail)
                {
                    int localIdx = i % sideSegmentCount;
                    float heightFrac = localIdx / (float)Mathf.Max(1, sideSegmentCount - 1);
                    float vuLevel = Mathf.Clamp01(smoothedBass * 1.15f + smoothedMid * 0.38f + (isFever ? 0.35f : 0f));
                    brightness *= heightFrac <= vuLevel + 0.26f ? 1.12f : 0.62f;
                }

                float whiteLift = Mathf.Clamp01(beatFlash * beatFlashBoost + (isFever ? 0.14f : 0f));
                Color finalCol = Color.Lerp(zoneCol, Color.white, whiteLift);
                finalCol.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, brightness));
                sr.color = finalCol;

                if (baseScales != null && i < baseScales.Length)
                {
                    Vector3 bs = baseScales[i];
                    float pulse = 1f + (smoothedBass * 0.52f + beatFlash * 0.40f) * widthPulseScale;
                    sr.transform.localScale = bs.x <= bs.y
                        ? new Vector3(bs.x * pulse, bs.y, bs.z)
                        : new Vector3(bs.x, bs.y * pulse, bs.z);
                }
            }
        }

        // 2. Drive real Unity Point Lights so the LEDs truly illuminate the vending machine!
        if (discoPointLights != null && discoPointLights.Length > 0)
        {
            float energyDrive = Mathf.Clamp01(smoothedEnergy * 0.72f + beatFlash * 0.45f + (isFever ? 0.28f : 0f));
            for (int i = 0; i < discoPointLights.Length; i++)
            {
                Light l = discoPointLights[i];
                if (l == null) continue;
                float lt = Mathf.Repeat(colorPhase + themePhaseBias + i / (float)discoPointLights.Length, 1f);
                l.color = Color.Lerp(EvaluateDisco(lt), Color.white, beatFlash * 0.15f);
                l.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, energyDrive);
            }
        }

        // 3. Subtle additive disco wash inside glass window
        if (interiorDiscoWash != null)
        {
            Color wc = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + 0.15f, 1f));
            float wa = Mathf.Lerp(washMinAlpha, washMaxAlpha, Mathf.Clamp01(smoothedEnergy * 0.75f + beatFlash * 0.35f + (isFever ? 0.25f : 0f)));
            wc.a = wa;
            interiorDiscoWash.color = wc;
        }
    }

    public Color EvaluateDisco(float t)
    {
        if (discoPalette == null || discoPalette.Length == 0) return Color.white;
        if (discoPalette.Length == 1) return discoPalette[0];
        float seg = Mathf.Repeat(t, 1f) * discoPalette.Length;
        int i0 = Mathf.FloorToInt(seg) % discoPalette.Length;
        int i1 = (i0 + 1) % discoPalette.Length;
        return Color.Lerp(discoPalette[i0], discoPalette[i1], seg - Mathf.Floor(seg));
    }
}
