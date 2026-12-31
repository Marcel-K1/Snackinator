using UnityEngine;
using UnityEngine.Rendering.Universal;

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
    [SerializeField] private float chaserSpeed = 0.34f;
    [Range(1, 4)] [SerializeField] private int chaserCount = 2;
    [SerializeField] private float chaserTailWidth = 0.22f;
    [SerializeField] private float chaserBoost = 0.48f;

    [Header("URP 2D Vending Lights (Mobile Budget <= 6 incl. 2 Arm Tips)")]
    [SerializeField] private Light2D globalLight2D;
    [SerializeField] private Light2D[] discoLights2D;
    [SerializeField] private float globalBaseIntensity = 0.78f;
    [SerializeField] private float globalEnergyBoost = 0.14f;
    [SerializeField] private float spotBaseIntensity = 2.3f;
    [SerializeField] private float spotEnergyBoost = 0.65f;
    [SerializeField] private float beatLightSpike = 0.25f;
    [SerializeField] private float spotSweepAngle = 9.0f;
    [SerializeField] private float spotSweepSpeed = 0.40f;

    [Header("Reactivity & Beat Detection (Bold Music-Reactive LEDs)")]
    [SerializeField] private float sensitivity = 15f;
    [SerializeField] private float smoothAttack = 14.0f;
    [SerializeField] private float smoothDecay = 4.2f;
    [SerializeField] private float beatThresholdMultiplier = 1.18f;
    [SerializeField] private float minBeatEnergy = 0.14f;
    [SerializeField] private float beatCooldown = 0.20f;
    [SerializeField] private float beatDecayRate = 3.1f;
    [SerializeField] private float colorCycleSpeed = 0.14f;
    [SerializeField] private float colorLerpRate = 4.8f;

    [Header("Brightness & Emission (Punchy Vivid Neon LED Tubes)")]
    [SerializeField] private float minAlpha = 0.34f;
    [SerializeField] private float maxAlpha = 1.00f;
    [SerializeField] private float widthPulseScale = 0.42f;
    [SerializeField] private float beatFlashBoost = 0.42f;
    [SerializeField] private float ledEmissionBase = 1.15f;
    [SerializeField] private float ledEmissionBoost = 1.65f;

    [Header("Hybrid 80s Outrun + Cobalt Palette (NO generic turquoise)")]
    [SerializeField] private Color[] discoPalette =
    {
        new Color(0.000f, 0.302f, 1.000f, 1f), // Laser Cobalt #004DFF
        new Color(1.000f, 0.000f, 0.498f, 1f), // Sunset Magenta #FF007F
        new Color(1.000f, 0.898f, 0.000f, 1f), // Sun Gold #FFE500
        new Color(0.553f, 0.000f, 1.000f, 1f), // Ultra-Violet #8D00FF
        new Color(1.000f, 0.239f, 0.353f, 1f), // Coral Neon #FF3D5A
        new Color(1.000f, 0.690f, 0.000f, 1f), // Amber Glow #FFB000
    };

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private readonly float[] spectrum = new float[128];
    private MaterialPropertyBlock ledMpb;
    private Vector3[] baseScales;
    private Vector3[] shelfBaseScales;
    private Quaternion[] spotBaseRotations;
    private int[] clockwiseOrder;
    private float runningPeak = 0.006f;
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
        ledMpb = new MaterialPropertyBlock();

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
        if (shelfLedStrips != null)
        {
            shelfBaseScales = new Vector3[shelfLedStrips.Length];
            for (int i = 0; i < shelfLedStrips.Length; i++)
            {
                if (shelfLedStrips[i] != null) shelfBaseScales[i] = shelfLedStrips[i].transform.localScale;
            }
        }

        if (discoLights2D != null)
        {
            spotBaseRotations = new Quaternion[discoLights2D.Length];
            for (int i = 0; i < discoLights2D.Length; i++)
            {
                if (discoLights2D[i] != null) spotBaseRotations[i] = discoLights2D[i].transform.localRotation;
            }
        }
    }

    private void BuildClockwisePerimeterOrder()
    {
        int n = ledStrips.Length;
        clockwiseOrder = new int[n];
        if (n >= 20 && sideSegmentCount == 6)
        {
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
        beatFlash = Mathf.Max(0f, beatFlash - dt * beatDecayRate);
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
            float bassAvg = rawBass / 6f;
            float midAvg = rawMid / 19f;
            float trebAvg = rawTreble / 39f;
            float framePeak = Mathf.Max(bassAvg, midAvg * 1.4f, trebAvg * 1.9f, 0.002f);
            runningPeak = framePeak > runningPeak ? framePeak : Mathf.Max(0.002f, runningPeak - dt * runningPeak * 0.35f);
            float gain = Mathf.Clamp(1f / runningPeak, 1.0f, sensitivity * 2.4f);
            rawBass = Mathf.Clamp01(bassAvg * gain * 1.15f);
            rawMid = Mathf.Clamp01(midAvg * gain * 1.75f);
            rawTreble = Mathf.Clamp01(trebAvg * gain * 2.45f);
        }
        else
        {
            rawBass = 0.30f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 1.8f)), 3f);
            rawMid = 0.26f + 0.32f * Mathf.Abs(Mathf.Sin(t * 1.25f + 0.5f));
            rawTreble = 0.22f + 0.26f * Mathf.Abs(Mathf.Sin(t * 2.1f + 1.1f));
        }

        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * (rawBass > smoothedBass ? smoothAttack : smoothDecay)));
        smoothedMid = Mathf.Lerp(smoothedMid, rawMid, Mathf.Clamp01(dt * (rawMid > smoothedMid ? smoothAttack : smoothDecay)));
        smoothedTreble = Mathf.Lerp(smoothedTreble, rawTreble, Mathf.Clamp01(dt * (rawTreble > smoothedTreble ? smoothAttack : smoothDecay)));
        float comb = Mathf.Clamp01(smoothedBass * 0.50f + smoothedMid * 0.32f + smoothedTreble * 0.18f);
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, comb, Mathf.Clamp01(dt * (comb > smoothedEnergy ? smoothAttack : smoothDecay)));
        averageEnergy = Mathf.Lerp(averageEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.0f));

        if (beatTimer <= 0f && smoothedBass > minBeatEnergy && smoothedBass > averageEnergy * beatThresholdMultiplier)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 0.85f;
            fallbackBeatTimer = 0f;
            if (discoPalette != null && discoPalette.Length > 0)
            {
                beatColorIndex = (beatColorIndex + 1) % discoPalette.Length;
            }
        }
        else if (!hasLive)
        {
            fallbackBeatTimer += dt;
            if (fallbackBeatTimer >= 1.65f)
            {
                fallbackBeatTimer = 0f;
                beatFlash = 0.55f;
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
            float blend = Mathf.Clamp01(dt * colorLerpRate);
            currentBeatColor = Color.Lerp(currentBeatColor, targetA, blend);
            complementaryBeatColor = Color.Lerp(complementaryBeatColor, targetB, blend);
        }

        bool isFever = ComboSystem.Instance != null && ComboSystem.Instance.IsFeverActive;
        float speedMult = isFever ? 1.55f : 1.0f;
        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedMid * 0.12f) * speedMult) % 1f;
        chaserPhase = (chaserPhase + dt * (chaserSpeed + smoothedEnergy * 0.22f) * speedMult) % 1f;

        float emission = ledEmissionBase + smoothedEnergy * ledEmissionBoost + beatFlash * 0.25f + (isFever ? 0.35f : 0f);
        ledMpb.SetFloat(EmissionBoostId, emission);

        // 1. Thick bright clockwise LED Chaser tubes around the glass bezel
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
                    float dist = Mathf.Repeat(head - norm, 1f);
                    float tail = Mathf.Clamp01(1f - dist / Mathf.Max(0.05f, chaserTailWidth));
                    comet = Mathf.Max(comet, tail * tail);
                }

                Color zoneCol = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + norm * 0.85f, 1f));
                float brightness = Mathf.Clamp01(0.38f + smoothedBass * 0.20f + comet * chaserBoost + beatFlash * 0.14f + (isFever ? 0.14f : 0f));
                Color finalCol = Color.Lerp(zoneCol, Color.white, comet * 0.14f + beatFlash * beatFlashBoost);
                finalCol.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, brightness));
                sr.color = finalCol;
                sr.SetPropertyBlock(ledMpb);

                if (baseScales != null && idx < baseScales.Length)
                {
                    Vector3 bs = baseScales[idx];
                    float pulse = 1f + (smoothedBass * 0.26f + comet * 0.34f + beatFlash * 0.18f) * widthPulseScale;
                    sr.transform.localScale = new Vector3(bs.x, bs.y * pulse, bs.z);
                }
            }
        }

        // 2. Bold 5-band equalizer glow strips beneath all 5 shelves
        if (shelfLedStrips != null && shelfLedStrips.Length > 0)
        {
            for (int i = 0; i < shelfLedStrips.Length; i++)
            {
                SpriteRenderer sr = shelfLedStrips[i];
                if (sr == null) continue;
                float bandVal = (i == 0) ? smoothedTreble : (i == 1 ? Mathf.Lerp(smoothedTreble, smoothedMid, 0.5f) : (i == 2 ? smoothedMid : (i == 3 ? Mathf.Lerp(smoothedMid, smoothedBass, 0.5f) : smoothedBass)));
                float cascade = 0.5f + 0.5f * Mathf.Sin((i * 1.05f) - t * 3.8f * speedMult);
                Color col = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + i * 0.20f, 1f));
                col = Color.Lerp(col, Color.white, Mathf.Clamp01(bandVal * 0.26f + beatFlash * 0.28f));
                col.a = Mathf.Clamp01(Mathf.Lerp(0.28f, 1.00f, bandVal * 0.72f + cascade * 0.22f + beatFlash * 0.34f));
                sr.color = col;
                sr.SetPropertyBlock(ledMpb);
                if (shelfBaseScales != null && i < shelfBaseScales.Length)
                {
                    Vector3 bs = shelfBaseScales[i];
                    float punchY = 1f + bandVal * 0.30f + beatFlash * 0.26f;
                    sr.transform.localScale = new Vector3(bs.x, bs.y * punchY, bs.z);
                }
            }
        }

        // 3. Calm URP 2D global ambient breathing
        float energyDrive = Mathf.Clamp01(smoothedEnergy * 0.72f + beatFlash * 0.28f + (isFever ? 0.22f : 0f));
        if (globalLight2D != null)
        {
            globalLight2D.intensity = globalBaseIntensity + energyDrive * globalEnergyBoost;
        }

        // 4. Calm URP 2D vending canopy spotlights & chute accent (rotate Z for 2D XY sweep!)
        if (discoLights2D != null && discoLights2D.Length > 0)
        {
            for (int i = 0; i < discoLights2D.Length; i++)
            {
                Light2D sp = discoLights2D[i];
                if (sp == null) continue;
                float lt = Mathf.Repeat(colorPhase + themePhaseBias + 0.18f + i * 0.33f, 1f);
                Color targetCol = Color.Lerp(EvaluateDisco(lt), Color.white, beatFlash * 0.10f);
                sp.color = Color.Lerp(sp.color, targetCol, Mathf.Clamp01(dt * 3.5f));
                float targetInt = spotBaseIntensity + energyDrive * spotEnergyBoost + beatFlash * beatLightSpike;
                sp.intensity = Mathf.Lerp(sp.intensity, targetInt, Mathf.Clamp01(dt * 5.0f));
                if (spotBaseRotations != null && i < spotBaseRotations.Length && sp.lightType == Light2D.LightType.Point && sp.pointLightOuterAngle < 180f)
                {
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    float sweep = Mathf.Sin(t * spotSweepSpeed * (isFever ? 1.4f : 1f) + i * 1.6f) * spotSweepAngle * dir;
                    sp.transform.localRotation = spotBaseRotations[i] * Quaternion.Euler(0f, 0f, sweep);
                }
            }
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
