using UnityEngine;

public class MusicReactiveVendingLEDs : MonoBehaviour
{
    public static MusicReactiveVendingLEDs Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("LED Rail Renderers (Left 0..5, Right 6..11, Top 12..15, Bottom 16..19)")]
    [SerializeField] private SpriteRenderer[] ledStrips;
    [SerializeField] private SpriteRenderer[] shelfLedStrips;
    [SerializeField] private int sideSegmentCount = 6;

    [Header("Continuous LED Chaser (Calm Lauflicht)")]
    [SerializeField] private float chaserSpeed = 0.42f;
    [Range(1, 4)] [SerializeField] private int chaserCount = 2;
    [SerializeField] private float chaserTailWidth = 0.16f;
    [SerializeField] private float chaserBoost = 0.42f;

    [Header("Setting-Accurate Vending Spotlights & Rim Points")]
    [SerializeField] private Light[] discoPointLights;
    [SerializeField] private Light[] discoSpotLights;
    [SerializeField] private SpriteRenderer interiorDiscoWash;
    [SerializeField] private float minLightIntensity = 2.4f;
    [SerializeField] private float maxLightIntensity = 7.5f;
    [SerializeField] private float spotBaseIntensity = 6.5f;
    [SerializeField] private float spotBeatBoost = 10.5f;
    [SerializeField] private float beatLightSpike = 2.2f;
    [SerializeField] private float spotSweepAngle = 5f;
    [SerializeField] private float spotSweepSpeed = 0.55f;
    [SerializeField] private float washMinAlpha = 0.04f;
    [SerializeField] private float washMaxAlpha = 0.14f;

    [Header("Reactivity & Beat Detection")]
    [SerializeField] private float sensitivity = 12f;
    [SerializeField] private float smoothAttack = 14f;
    [SerializeField] private float smoothDecay = 5.0f;
    [SerializeField] private float beatThresholdMultiplier = 1.26f;
    [SerializeField] private float minBeatEnergy = 0.15f;
    [SerializeField] private float beatCooldown = 0.28f;
    [SerializeField] private float colorCycleSpeed = 0.16f;

    [Header("Brightness & Pulse (Calm Readable Window)")]
    [SerializeField] private float minAlpha = 0.34f;
    [SerializeField] private float maxAlpha = 0.85f;
    [SerializeField] private float widthPulseScale = 0.22f;
    [SerializeField] private float beatFlashBoost = 0.20f;

    [Header("Colorful 80s Full-Spectrum Neon Palette")]
    [SerializeField] private Color[] discoPalette =
    {
        new Color(1.000f, 0.176f, 0.584f, 1f), // Hot Pink #FF2D95
        new Color(0.118f, 0.784f, 1.000f, 1f), // Neon Cyan #1EC8FF
        new Color(1.000f, 0.722f, 0.180f, 1f), // Warm Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Emerald Mint #28E5C0
        new Color(1.000f, 0.420f, 0.208f, 1f), // Coral Orange #FF6B35
        new Color(0.616f, 0.306f, 0.867f, 1f), // Electric Violet #9D4EDD
    };

    private readonly float[] spectrum = new float[128];
    private Vector3[] baseScales;
    private Quaternion[] spotBaseRotations;
    private int[] clockwiseOrder;
    private float smoothedBass;
    private float smoothedMid;
    private float smoothedTreble;
    private float smoothedEnergy;
    private float averageEnergy = 0.14f;
    private float beatTimer;
    private float beatFlash;
    private float colorPhase;
    private float chaserPhase;
    private float themePhaseBias;

    private int beatColorIndex;
    private float fallbackBeatTimer;
    private Color currentBeatColor = new Color(0.118f, 0.784f, 1.000f, 1f);
    private Color complementaryBeatColor = new Color(1.000f, 0.176f, 0.584f, 1f);

    public float BassEnergy => smoothedBass;
    public float MidEnergy => smoothedMid;
    public float TrebleEnergy => smoothedTreble;
    public float NormalizedEnergy => smoothedEnergy;
    public float BeatFlash => beatFlash;
    public bool IsBeatPeak { get; private set; }
    public bool HasLiveAudioSpectrum { get; private set; }
    public Color CurrentBeatColor => currentBeatColor;
    public Color ComplementaryBeatColor => complementaryBeatColor;
    public Color PrimaryColor => discoPalette != null && discoPalette.Length > 2 ? discoPalette[2] : Color.cyan;
    public Color SecondaryColor => discoPalette != null && discoPalette.Length > 0 ? discoPalette[0] : Color.magenta;
    public Color FeverColor => new Color(1.000f, 0.240f, 0.420f, 1f);

    private void Awake()
    {
        Instance = this;
        if (QualitySettings.pixelLightCount < 6) QualitySettings.pixelLightCount = 6;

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
            BuildClockwisePerimeterOrder();
        }

        if (discoSpotLights != null)
        {
            spotBaseRotations = new Quaternion[discoSpotLights.Length];
            for (int i = 0; i < discoSpotLights.Length; i++)
            {
                if (discoSpotLights[i] != null) spotBaseRotations[i] = discoSpotLights[i].transform.localRotation;
            }
        }
    }

    private void BuildClockwisePerimeterOrder()
    {
        int n = ledStrips.Length;
        clockwiseOrder = new int[n];
        if (n >= 20 && sideSegmentCount == 6)
        {
            // Left 0..5 (bottom->top), Top 12..15 (L->R), Right 11..6 (top->bottom), Bottom 19..16 (R->L)
            int k = 0;
            for (int i = 0; i < 6; i++) clockwiseOrder[k++] = i;
            for (int i = 12; i < 16; i++) clockwiseOrder[k++] = i;
            for (int i = 11; i >= 6; i--) clockwiseOrder[k++] = i;
            for (int i = 19; i >= 16; i--) clockwiseOrder[k++] = i;
            for (int i = 20; i < n; i++) clockwiseOrder[k++] = i;
        }
        else
        {
            for (int i = 0; i < n; i++) clockwiseOrder[i] = i;
        }
    }

    private void Start()
    {
        themePhaseBias = ProgressionManager.GetSelectedMachineTheme().index * 0.22f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        beatTimer = Mathf.Max(0f, beatTimer - dt);
        beatFlash = Mathf.Max(0f, beatFlash - dt * 4.5f);
        IsBeatPeak = false;

        float rawBass = 0f, rawMid = 0f, rawTreble = 0f;
        bool hasLive = false;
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
            hasLive = total > 0.00022f;
        }
        HasLiveAudioSpectrum = hasLive;

        if (hasLive)
        {
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.55f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.45f);
            rawTreble = Mathf.Clamp01((rawTreble / 39f) * sensitivity * 3.30f);
        }
        else
        {
            rawBass = 0.32f + 0.50f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.6f)), 4f);
            rawMid = 0.28f + 0.36f * Mathf.Abs(Mathf.Sin(t * 1.8f + 0.5f));
            rawTreble = 0.24f + 0.30f * Mathf.Abs(Mathf.Sin(t * 3.5f + 1.1f));
        }

        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * (rawBass > smoothedBass ? smoothAttack : smoothDecay)));
        smoothedMid = Mathf.Lerp(smoothedMid, rawMid, Mathf.Clamp01(dt * (rawMid > smoothedMid ? smoothAttack : smoothDecay)));
        smoothedTreble = Mathf.Lerp(smoothedTreble, rawTreble, Mathf.Clamp01(dt * (rawTreble > smoothedTreble ? smoothAttack : smoothDecay)));
        float comb = Mathf.Clamp01(smoothedBass * 0.52f + smoothedMid * 0.30f + smoothedTreble * 0.18f);
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, comb, Mathf.Clamp01(dt * (comb > smoothedEnergy ? smoothAttack : smoothDecay)));
        averageEnergy = Mathf.Lerp(averageEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.3f));

        if (beatTimer <= 0f && smoothedBass > minBeatEnergy && smoothedBass > averageEnergy * beatThresholdMultiplier)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 1.0f;
            fallbackBeatTimer = 0f;
            if (discoPalette != null && discoPalette.Length > 0)
            {
                beatColorIndex = (beatColorIndex + 1) % discoPalette.Length;
            }
        }
        else if (!hasLive)
        {
            fallbackBeatTimer += dt;
            if (fallbackBeatTimer >= 1.15f)
            {
                fallbackBeatTimer = 0f;
                beatFlash = 0.72f;
                if (discoPalette != null && discoPalette.Length > 0)
                {
                    beatColorIndex = (beatColorIndex + 1) % discoPalette.Length;
                }
            }
        }

        if (discoPalette != null && discoPalette.Length > 0)
        {
            Color targetA = discoPalette[beatColorIndex % discoPalette.Length];
            Color targetB = discoPalette[(beatColorIndex + Mathf.Max(1, discoPalette.Length / 2)) % discoPalette.Length];
            float snap = Mathf.Clamp01(dt * 12f);
            currentBeatColor = Color.Lerp(currentBeatColor, targetA, snap);
            complementaryBeatColor = Color.Lerp(complementaryBeatColor, targetB, snap);
        }

        bool isFever = ComboSystem.Instance != null && ComboSystem.Instance.IsFeverActive;
        float speedMult = isFever ? 1.85f : 1.0f;
        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedMid * 0.25f) * speedMult) % 1f;
        chaserPhase = (chaserPhase + dt * (chaserSpeed + smoothedEnergy * 0.32f) * speedMult) % 1f;

        // 1. Continuous clockwise LED Chaser comets around the entire vending glass frame!
        if (ledStrips != null && clockwiseOrder != null && ledStrips.Length > 0)
        {
            int n = clockwiseOrder.Length;
            for (int pos = 0; pos < n; pos++)
            {
                int idx = clockwiseOrder[pos];
                SpriteRenderer sr = ledStrips[idx];
                if (sr == null) continue;

                float norm = pos / (float)n;
                float comet = 0f;
                for (int cIdx = 0; cIdx < chaserCount; cIdx++)
                {
                    float head = Mathf.Repeat(chaserPhase + cIdx / (float)Mathf.Max(1, chaserCount), 1f);
                    float dist = Mathf.Repeat(head - norm, 1f); // comet tail trails behind head
                    float tail = Mathf.Clamp01(1f - dist / Mathf.Max(0.05f, chaserTailWidth));
                    comet = Mathf.Max(comet, tail * tail);
                }

                Color zoneCol = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + norm * 0.85f, 1f));
                float brightness = Mathf.Clamp01(0.28f + smoothedBass * 0.26f + comet * chaserBoost + beatFlash * 0.28f + (isFever ? 0.20f : 0f));
                Color finalCol = Color.Lerp(zoneCol, Color.white, comet * 0.38f + beatFlash * beatFlashBoost * 0.6f);
                finalCol.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, brightness));
                sr.color = finalCol;

                if (baseScales != null && idx < baseScales.Length)
                {
                    Vector3 bs = baseScales[idx];
                    float pulse = 1f + (smoothedBass * 0.36f + comet * 0.38f + beatFlash * 0.32f) * widthPulseScale;
                    sr.transform.localScale = bs.x <= bs.y
                        ? new Vector3(bs.x * pulse, bs.y, bs.z)
                        : new Vector3(bs.x, bs.y * pulse, bs.z);
                }
            }
        }

        // 2. Cascading chaser across the 5 Shelf Lip LED Strips
        if (shelfLedStrips != null && shelfLedStrips.Length > 0)
        {
            for (int i = 0; i < shelfLedStrips.Length; i++)
            {
                SpriteRenderer sr = shelfLedStrips[i];
                if (sr == null) continue;
                float bandVal = (i <= 1) ? smoothedTreble : (i == 2 ? smoothedMid : smoothedBass);
                float cascade = 0.5f + 0.5f * Mathf.Sin((i * 0.95f) - t * 4.5f * speedMult);
                Color col = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + i * 0.18f, 1f));
                col = Color.Lerp(col, Color.white, cascade * 0.20f + beatFlash * 0.22f);
                col.a = Mathf.Clamp01(0.18f + bandVal * 0.42f + cascade * 0.28f + beatFlash * 0.22f);
                sr.color = col;
            }
        }

        // 3. Interior side Point Lights
        float energyDrive = Mathf.Clamp01(smoothedEnergy * 0.78f + beatFlash * 0.48f + (isFever ? 0.30f : 0f));
        if (discoPointLights != null && discoPointLights.Length > 0)
        {
            for (int i = 0; i < discoPointLights.Length; i++)
            {
                Light l = discoPointLights[i];
                if (l == null) continue;
                float lt = Mathf.Repeat(colorPhase + themePhaseBias + i / (float)discoPointLights.Length, 1f);
                l.color = Color.Lerp(EvaluateDisco(lt), Color.white, beatFlash * 0.16f);
                l.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, energyDrive) + beatFlash * beatLightSpike;
            }
        }

        // 4. Setting-accurate canopy & dispenser chute Spotlights (subtle sway, strong beat contrast)
        if (discoSpotLights != null && discoSpotLights.Length > 0)
        {
            for (int i = 0; i < discoSpotLights.Length; i++)
            {
                Light sp = discoSpotLights[i];
                if (sp == null) continue;
                float lt = Mathf.Repeat(colorPhase + themePhaseBias + 0.25f + i * 0.34f, 1f);
                sp.color = Color.Lerp(EvaluateDisco(lt), Color.white, beatFlash * 0.20f);
                sp.intensity = spotBaseIntensity + energyDrive * spotBeatBoost + beatFlash * beatLightSpike;
                if (spotBaseRotations != null && i < spotBaseRotations.Length && i < 2)
                {
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    float sweep = Mathf.Sin(t * spotSweepSpeed * (isFever ? 1.5f : 1f) + i * 1.6f) * spotSweepAngle * dir;
                    sp.transform.localRotation = spotBaseRotations[i] * Quaternion.Euler(sweep * 0.35f, sweep, 0f);
                }
            }
        }

        // 5. Keep interior wash disabled/minimal so sharp LED strips, displays & arm spotlights lead contrast!
        if (interiorDiscoWash != null)
        {
            Color wc = currentBeatColor;
            wc.a = Mathf.Lerp(washMinAlpha, washMaxAlpha, energyDrive);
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
