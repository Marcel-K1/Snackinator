using UnityEngine;
using UnityEngine.UI;

public class MenuMusicReactiveLights : MonoBehaviour
{
    public static MenuMusicReactiveLights Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("Shape-Matched Neon Sign / Window / Reflection Lights")]
    [SerializeField] private Graphic[] uiGlowLights;
    [SerializeField] private SpriteRenderer[] worldGlowLights;
    [SerializeField] private bool preserveIndividualTint = true;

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

    [Header("Beat & Pulse Tuning (Subtle Atmosphere)")]
    [SerializeField] private float sensitivity = 12f;
    [SerializeField] private float minAlpha = 0.12f;
    [SerializeField] private float maxAlpha = 0.36f;
    [SerializeField] private float scalePulse = 0.03f;
    [SerializeField] private float colorShiftAmount = 0.18f;
    [SerializeField] private float colorCycleSpeed = 0.14f;
    [SerializeField] private float beatCooldown = 0.28f;

    private readonly float[] spectrum = new float[128];
    private Vector3[] baseUiScales;
    private Vector3[] baseWorldScales;
    private Color[] baseUiColors;
    private Color[] baseWorldColors;
    private float smoothedBass;
    private float smoothedEnergy;
    private float avgEnergy = 0.12f;
    private float beatTimer;
    private float beatFlash;
    private float colorPhase;

    public float BassEnergy => smoothedBass;
    public float NormalizedEnergy => smoothedEnergy;
    public float BeatFlash => beatFlash;
    public bool IsBeatPeak { get; private set; }
    public Color[] DiscoPalette => discoPalette;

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

        if (uiGlowLights != null)
        {
            baseUiScales = new Vector3[uiGlowLights.Length];
            baseUiColors = new Color[uiGlowLights.Length];
            for (int i = 0; i < uiGlowLights.Length; i++)
            {
                if (uiGlowLights[i] != null)
                {
                    baseUiScales[i] = uiGlowLights[i].transform.localScale;
                    baseUiColors[i] = uiGlowLights[i].color;
                }
            }
        }
        if (worldGlowLights != null)
        {
            baseWorldScales = new Vector3[worldGlowLights.Length];
            baseWorldColors = new Color[worldGlowLights.Length];
            for (int i = 0; i < worldGlowLights.Length; i++)
            {
                if (worldGlowLights[i] != null)
                {
                    baseWorldScales[i] = worldGlowLights[i].transform.localScale;
                    baseWorldColors[i] = worldGlowLights[i].color;
                }
            }
        }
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
        bool hasLive = false;

        if (musicSource != null && musicSource.isPlaying && !AudioListener.pause && AudioListener.volume > 0.001f && musicSource.volume > 0.001f)
        {
            musicSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            float total = 0f;
            for (int i = 0; i < 48; i++)
            {
                total += spectrum[i];
                if (i <= 5) rawBass += spectrum[i];
                else if (i <= 24) rawMid += spectrum[i];
            }
            hasLive = total > 0.0002f;
        }

        if (hasLive)
        {
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.5f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.3f);
        }
        else
        {
            float t = Time.unscaledTime;
            rawBass = 0.28f + 0.50f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.65f)), 4f);
            rawMid = 0.24f + 0.36f * Mathf.Abs(Mathf.Sin(t * 1.85f + 0.7f));
        }

        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * (rawBass > smoothedBass ? 16f : 6f)));
        float comb = Mathf.Clamp01(smoothedBass * 0.62f + rawMid * 0.38f);
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, comb, Mathf.Clamp01(dt * 10f));
        avgEnergy = Mathf.Lerp(avgEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.3f));

        if (beatTimer <= 0f && smoothedBass > 0.16f && smoothedBass > avgEnergy * 1.24f)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 1.0f;
        }

        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedEnergy * 0.25f)) % 1f;

        if (uiGlowLights != null)
        {
            for (int i = 0; i < uiGlowLights.Length; i++)
            {
                Graphic g = uiGlowLights[i];
                if (g == null) continue;
                Color baseTint = (baseUiColors != null && i < baseUiColors.Length) ? baseUiColors[i] : Color.white;
                ApplyLight(i, uiGlowLights.Length, baseTint, out Color c, out float p);
                g.color = c;
                if (baseUiScales != null && i < baseUiScales.Length)
                {
                    g.transform.localScale = baseUiScales[i] * p;
                }
            }
        }

        if (worldGlowLights != null)
        {
            for (int i = 0; i < worldGlowLights.Length; i++)
            {
                SpriteRenderer sr = worldGlowLights[i];
                if (sr == null) continue;
                Color baseTint = (baseWorldColors != null && i < baseWorldColors.Length) ? baseWorldColors[i] : Color.white;
                ApplyLight(i, worldGlowLights.Length, baseTint, out Color c, out float p);
                sr.color = c;
                if (baseWorldScales != null && i < baseWorldScales.Length)
                {
                    sr.transform.localScale = baseWorldScales[i] * p;
                }
            }
        }
    }

    private void ApplyLight(int idx, int count, Color originalTint, out Color outColor, out float outScale)
    {
        // Crisp per-layer shape-matched pulsing (signs/vending/windows stay exact geometry!)
        float t = Mathf.Repeat(colorPhase + idx * 0.25f, 1f);
        Color neonCol = EvaluatePalette(t);
        Color baseCol = preserveIndividualTint
            ? Color.Lerp(originalTint, neonCol, colorShiftAmount + beatFlash * 0.14f)
            : neonCol;
        // Alternate layers subtly between bass & mid energy so city feels rhythmically alive
        float band = (idx % 3 == 0) ? smoothedBass : (idx % 3 == 1 ? smoothedEnergy : (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f + idx * 1.4f)));
        float intensity = Mathf.Clamp01(band * 0.72f + beatFlash * 0.42f);
        outColor = Color.Lerp(baseCol, Color.white, beatFlash * 0.12f);
        outColor.a = Mathf.Lerp(minAlpha, maxAlpha, intensity);
        outScale = 1f + (smoothedBass * 0.35f + beatFlash * 0.35f) * scalePulse;
    }

    public Color EvaluatePalette(float t)
    {
        if (discoPalette == null || discoPalette.Length == 0) return Color.white;
        if (discoPalette.Length == 1) return discoPalette[0];
        float seg = Mathf.Repeat(t, 1f) * discoPalette.Length;
        int i0 = Mathf.FloorToInt(seg) % discoPalette.Length;
        int i1 = (i0 + 1) % discoPalette.Length;
        return Color.Lerp(discoPalette[i0], discoPalette[i1], seg - Mathf.Floor(seg));
    }
}
