using UnityEngine;
using UnityEngine.Rendering.Universal;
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

    [Header("URP 2D Alley Lights (Mobile Budget <= 5 incl. Robot Thruster)")]
    [SerializeField] private Light2D globalLight2D;
    [SerializeField] private Light2D[] alleySpotLights2D;
    [SerializeField] private Light2D vendingGlowLight2D;
    [SerializeField] private float globalBaseIntensity = 0.36f;
    [SerializeField] private float globalEnergyBoost = 0.08f;
    [SerializeField] private float spotBaseIntensity = 2.1f;
    [SerializeField] private float spotEnergyBoost = 1.1f;
    [SerializeField] private float spotSweepAngle = 10f;
    [SerializeField] private float spotSweepSpeed = 0.34f;
    [SerializeField] private float vendingBaseIntensity = 3.2f;
    [SerializeField] private float vendingEnergyBoost = 1.2f;
    [SerializeField] private float vendingWindowAlphaBoost = 1.65f;

    [Header("Hybrid 80s Outrun + Cobalt Palette (NO generic turquoise)")]
    [SerializeField] private Color[] discoPalette =
    {
        new Color(0.000f, 0.302f, 1.000f, 1f), // Laser Cobalt #004DFF
        new Color(0.553f, 0.000f, 1.000f, 1f), // Ultra-Violet #8D00FF
        new Color(1.000f, 0.000f, 0.498f, 1f), // Sunset Magenta #FF007F
        new Color(1.000f, 0.690f, 0.000f, 1f), // Amber Glow #FFB000
        new Color(1.000f, 0.898f, 0.000f, 1f), // Sun Gold #FFE500
    };

    [Header("Beat & Pulse Tuning (Calm, Zero Strobe)")]
    [SerializeField] private float sensitivity = 10f;
    [SerializeField] private float minAlpha = 0.16f;
    [SerializeField] private float maxAlpha = 0.48f;
    [SerializeField] private float scalePulse = 0.015f;
    [SerializeField] private float colorShiftAmount = 0.20f;
    [SerializeField] private float colorCycleSpeed = 0.07f;
    [SerializeField] private float beatCooldown = 0.55f;
    [SerializeField] private float beatDecayRate = 2.2f;
    [SerializeField] private float emissionBase = 1.25f;
    [SerializeField] private float emissionBoost = 0.65f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private readonly float[] spectrum = new float[128];
    private MaterialPropertyBlock mpb;
    private Vector3[] baseUiScales;
    private Vector3[] baseWorldScales;
    private Color[] baseUiColors;
    private Color[] baseWorldColors;
    private Quaternion[] spotBaseRotations;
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
        mpb = new MaterialPropertyBlock();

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
        if (alleySpotLights2D != null)
        {
            spotBaseRotations = new Quaternion[alleySpotLights2D.Length];
            for (int i = 0; i < alleySpotLights2D.Length; i++)
            {
                if (alleySpotLights2D[i] != null) spotBaseRotations[i] = alleySpotLights2D[i].transform.localRotation;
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
        float t = Time.unscaledTime;
        beatTimer = Mathf.Max(0f, beatTimer - dt);
        beatFlash = Mathf.Max(0f, beatFlash - dt * beatDecayRate);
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
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.4f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.1f);
        }
        else
        {
            rawBass = 0.28f + 0.40f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 1.8f)), 3f);
            rawMid = 0.24f + 0.30f * Mathf.Abs(Mathf.Sin(t * 1.3f + 0.7f));
        }

        smoothedBass = Mathf.Lerp(smoothedBass, rawBass, Mathf.Clamp01(dt * (rawBass > smoothedBass ? 8.5f : 3.2f)));
        float comb = Mathf.Clamp01(smoothedBass * 0.60f + rawMid * 0.40f);
        smoothedEnergy = Mathf.Lerp(smoothedEnergy, comb, Mathf.Clamp01(dt * 5.0f));
        avgEnergy = Mathf.Lerp(avgEnergy, smoothedEnergy, Mathf.Clamp01(dt * 1.0f));

        if (beatTimer <= 0f && smoothedBass > 0.18f && smoothedBass > avgEnergy * 1.30f)
        {
            IsBeatPeak = true;
            beatTimer = beatCooldown;
            beatFlash = 0.80f;
        }

        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedEnergy * 0.12f)) % 1f;
        mpb.SetFloat(EmissionBoostId, emissionBase + smoothedEnergy * emissionBoost + beatFlash * 0.20f);

        if (uiGlowLights != null)
        {
            for (int i = 0; i < uiGlowLights.Length; i++)
            {
                Graphic g = uiGlowLights[i];
                if (g == null) continue;
                Color baseTint = (baseUiColors != null && i < baseUiColors.Length) ? baseUiColors[i] : Color.white;
                ApplyLight(i, baseTint, out Color c, out float p);
                g.color = c;
                if (baseUiScales != null && i < baseUiScales.Length) g.transform.localScale = baseUiScales[i] * p;
            }
        }

        if (worldGlowLights != null)
        {
            for (int i = 0; i < worldGlowLights.Length; i++)
            {
                SpriteRenderer sr = worldGlowLights[i];
                if (sr == null) continue;
                Color baseTint = (baseWorldColors != null && i < baseWorldColors.Length) ? baseWorldColors[i] : Color.white;
                ApplyLight(i, baseTint, out Color c, out float p);
                if (sr.name.Contains("Vending") || sr.name.Contains("Windows"))
                {
                    c.a = Mathf.Clamp(c.a * vendingWindowAlphaBoost, 0.42f, 0.88f);
                }
                sr.color = c;
                sr.SetPropertyBlock(mpb);
                if (baseWorldScales != null && i < baseWorldScales.Length) sr.transform.localScale = baseWorldScales[i] * p;
            }
        }

        // Calm URP 2D Alley Lighting
        float drive = Mathf.Clamp01(smoothedEnergy * 0.72f + beatFlash * 0.28f);
        if (globalLight2D != null)
        {
            globalLight2D.intensity = globalBaseIntensity + drive * globalEnergyBoost;
        }
        if (alleySpotLights2D != null)
        {
            for (int i = 0; i < alleySpotLights2D.Length; i++)
            {
                Light2D sp = alleySpotLights2D[i];
                if (sp == null) continue;
                Color targetCol = EvaluatePalette(Mathf.Repeat(colorPhase + i * 0.42f, 1f));
                sp.color = Color.Lerp(sp.color, targetCol, Mathf.Clamp01(dt * 2.5f));
                sp.intensity = Mathf.Lerp(sp.intensity, spotBaseIntensity + drive * spotEnergyBoost, Mathf.Clamp01(dt * 4.5f));
                if (spotBaseRotations != null && i < spotBaseRotations.Length)
                {
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    float sweep = Mathf.Sin(t * spotSweepSpeed + i * 1.9f) * spotSweepAngle * dir;
                    sp.transform.localRotation = spotBaseRotations[i] * Quaternion.Euler(0f, 0f, sweep);
                }
            }
        }
        if (vendingGlowLight2D != null)
        {
            Color vc = EvaluatePalette(Mathf.Repeat(colorPhase + 0.16f, 1f));
            vendingGlowLight2D.color = Color.Lerp(vendingGlowLight2D.color, vc, Mathf.Clamp01(dt * 2.5f));
            vendingGlowLight2D.intensity = Mathf.Lerp(vendingGlowLight2D.intensity, vendingBaseIntensity + drive * vendingEnergyBoost, Mathf.Clamp01(dt * 4.5f));
        }
    }

    private void ApplyLight(int idx, Color originalTint, out Color outColor, out float outScale)
    {
        float t = Mathf.Repeat(colorPhase + idx * 0.25f, 1f);
        Color neonCol = EvaluatePalette(t);
        Color baseCol = preserveIndividualTint
            ? Color.Lerp(originalTint, neonCol, colorShiftAmount + beatFlash * 0.10f)
            : neonCol;
        float band = (idx % 3 == 0) ? smoothedBass : (idx % 3 == 1 ? smoothedEnergy : (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.9f + idx * 1.4f)));
        float intensity = Mathf.Clamp01(band * 0.72f + beatFlash * 0.28f);
        outColor = Color.Lerp(baseCol, Color.white, beatFlash * 0.08f);
        outColor.a = Mathf.Lerp(minAlpha, maxAlpha, intensity);
        outScale = 1f + (smoothedBass * 0.30f + beatFlash * 0.20f) * scalePulse;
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
