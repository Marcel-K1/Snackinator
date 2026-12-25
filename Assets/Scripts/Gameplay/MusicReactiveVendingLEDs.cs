using UnityEngine;

public class MusicReactiveVendingLEDs : MonoBehaviour
{
    public static MusicReactiveVendingLEDs Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("LED Rail Renderers (Left/Right Rails, Top/Bottom Trim, Shelf Strips)")]
    [SerializeField] private SpriteRenderer[] ledStrips;
    [SerializeField] private SpriteRenderer[] shelfLedStrips;
    [SerializeField] private int sideSegmentCount = 6;

    [Header("Music-Reactive 80s Neon Lighting (Point Lights + Sweeping Spots)")]
    [SerializeField] private Light[] discoPointLights;
    [SerializeField] private Light[] discoSpotLights;
    [SerializeField] private SpriteRenderer interiorDiscoWash;
    [SerializeField] private float minLightIntensity = 3.6f;
    [SerializeField] private float maxLightIntensity = 13.5f;
    [SerializeField] private float spotMinIntensity = 6.0f;
    [SerializeField] private float spotMaxIntensity = 26.0f;
    [SerializeField] private float beatLightSpike = 4.5f;
    [SerializeField] private float spotSweepAngle = 22f;
    [SerializeField] private float spotSweepSpeed = 1.15f;
    [SerializeField] private float washMinAlpha = 0.08f;
    [SerializeField] private float washMaxAlpha = 0.30f;

    [Header("Reactivity & Beat Detection")]
    [SerializeField] private float sensitivity = 15f;
    [SerializeField] private float smoothAttack = 18f;
    [SerializeField] private float smoothDecay = 6.0f;
    [SerializeField] private float beatThresholdMultiplier = 1.22f;
    [SerializeField] private float minBeatEnergy = 0.13f;
    [SerializeField] private float beatCooldown = 0.23f;
    [SerializeField] private float colorCycleSpeed = 0.28f;
    [SerializeField] private float chaseSpeed = 2.4f;

    [Header("Brightness & Pulse")]
    [SerializeField] private float minAlpha = 0.58f;
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private float widthPulseScale = 0.55f;
    [SerializeField] private float beatFlashBoost = 0.45f;

    [Header("80s Neon Palette (Red, Purple, Blue + Warm Amber & Mint)")]
    [SerializeField] private Color[] discoPalette =
    {
        new Color(1.000f, 0.180f, 0.333f, 1f), // Signal Red #FF2E55
        new Color(0.710f, 0.216f, 0.949f, 1f), // Electric Purple #B537F2
        new Color(0.180f, 0.545f, 1.000f, 1f), // Retro Neon Blue #2E8BFF
        new Color(1.000f, 0.722f, 0.180f, 1f), // Warm Amber #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Crisp Mint #28E5C0
    };

    private readonly float[] spectrum = new float[128];
    private Vector3[] baseScales;
    private Quaternion[] spotBaseRotations;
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
    public Color PrimaryColor => discoPalette != null && discoPalette.Length > 2 ? discoPalette[2] : Color.blue;
    public Color SecondaryColor => discoPalette != null && discoPalette.Length > 3 ? discoPalette[3] : Color.yellow;
    public Color FeverColor => discoPalette != null && discoPalette.Length > 0 ? discoPalette[0] : Color.red;

    private void Awake()
    {
        Instance = this;
        if (QualitySettings.pixelLightCount < 6)
        {
            QualitySettings.pixelLightCount = 6;
        }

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

        if (discoSpotLights != null)
        {
            spotBaseRotations = new Quaternion[discoSpotLights.Length];
            for (int i = 0; i < discoSpotLights.Length; i++)
            {
                if (discoSpotLights[i] != null) spotBaseRotations[i] = discoSpotLights[i].transform.localRotation;
            }
        }
    }

    private void Start()
    {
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
        float t = Time.unscaledTime;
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
        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedMid * 0.38f) * speedMult) % 1f;
        chasePhase += dt * (chaseSpeed + smoothedBass * 3.2f) * speedMult;

        // 1. Side & top/bottom LED rails
        if (ledStrips != null && ledStrips.Length > 0)
        {
            int totalSegs = ledStrips.Length;
            for (int i = 0; i < totalSegs; i++)
            {
                SpriteRenderer sr = ledStrips[i];
                if (sr == null) continue;

                float segNorm = i / (float)Mathf.Max(1, totalSegs);
                Color zoneCol = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + segNorm * 0.95f, 1f));
                float wave = 0.5f + 0.5f * Mathf.Sin(segNorm * Mathf.PI * 4f + chasePhase);
                float brightness = Mathf.Clamp01(0.48f + smoothedBass * 0.38f + wave * 0.25f + beatFlash * 0.34f);

                bool isSideRail = sideSegmentCount > 0 && i < sideSegmentCount * 2;
                if (isSideRail)
                {
                    int localIdx = i % sideSegmentCount;
                    float heightFrac = localIdx / (float)Mathf.Max(1, sideSegmentCount - 1);
                    float vuLevel = Mathf.Clamp01(smoothedBass * 1.15f + smoothedMid * 0.42f + (isFever ? 0.35f : 0f));
                    brightness *= heightFrac <= vuLevel + 0.24f ? 1.15f : 0.55f;
                }

                float whiteLift = Mathf.Clamp01(beatFlash * beatFlashBoost + (isFever ? 0.16f : 0f));
                Color finalCol = Color.Lerp(zoneCol, Color.white, whiteLift);
                finalCol.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, brightness));
                sr.color = finalCol;

                if (baseScales != null && i < baseScales.Length)
                {
                    Vector3 bs = baseScales[i];
                    float pulse = 1f + (smoothedBass * 0.55f + beatFlash * 0.44f) * widthPulseScale;
                    sr.transform.localScale = bs.x <= bs.y
                        ? new Vector3(bs.x * pulse, bs.y, bs.z)
                        : new Vector3(bs.x, bs.y * pulse, bs.z);
                }
            }
        }

        // 2. 5 Shelf Lip LED Strips (5-band audio spectrum feel across shelves!)
        if (shelfLedStrips != null && shelfLedStrips.Length > 0)
        {
            for (int i = 0; i < shelfLedStrips.Length; i++)
            {
                SpriteRenderer sr = shelfLedStrips[i];
                if (sr == null) continue;
                float bandVal = (i <= 1) ? smoothedTreble : (i == 2 ? smoothedMid : smoothedBass);
                Color col = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + i * 0.20f, 1f));
                col = Color.Lerp(col, Color.white, beatFlash * 0.25f);
                col.a = Mathf.Clamp01(0.24f + bandVal * 0.58f + beatFlash * 0.26f + (isFever ? 0.15f : 0f));
                sr.color = col;
            }
        }

        // 3. Point Lights illuminating the dark machine
        float energyDrive = Mathf.Clamp01(smoothedEnergy * 0.78f + beatFlash * 0.48f + (isFever ? 0.30f : 0f));
        if (discoPointLights != null && discoPointLights.Length > 0)
        {
            for (int i = 0; i < discoPointLights.Length; i++)
            {
                Light l = discoPointLights[i];
                if (l == null) continue;
                float lt = Mathf.Repeat(colorPhase + themePhaseBias + i / (float)discoPointLights.Length, 1f);
                l.color = Color.Lerp(EvaluateDisco(lt), Color.white, beatFlash * 0.18f);
                l.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, energyDrive) + beatFlash * beatLightSpike;
            }
        }

        // 4. Sweeping Music-Reactive Spotlights
        if (discoSpotLights != null && discoSpotLights.Length > 0)
        {
            for (int i = 0; i < discoSpotLights.Length; i++)
            {
                Light sp = discoSpotLights[i];
                if (sp == null) continue;
                float lt = Mathf.Repeat(colorPhase + themePhaseBias + 0.35f + i * 0.45f, 1f);
                sp.color = Color.Lerp(EvaluateDisco(lt), Color.white, beatFlash * 0.22f);
                sp.intensity = Mathf.Lerp(spotMinIntensity, spotMaxIntensity, energyDrive) + beatFlash * beatLightSpike * 1.4f;
                if (spotBaseRotations != null && i < spotBaseRotations.Length)
                {
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    float sweep = Mathf.Sin(t * spotSweepSpeed * (isFever ? 1.6f : 1f) + i * 1.4f) * spotSweepAngle * dir;
                    sp.transform.localRotation = spotBaseRotations[i] * Quaternion.Euler(sweep * 0.4f, sweep, 0f);
                }
            }
        }

        // 5. Additive interior glass wash
        if (interiorDiscoWash != null)
        {
            Color wc = EvaluateDisco(Mathf.Repeat(colorPhase + themePhaseBias + 0.15f, 1f));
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
