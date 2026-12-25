using UnityEngine;
using UnityEngine.UI;

public class MenuMusicReactiveLights : MonoBehaviour
{
    public static MenuMusicReactiveLights Instance { get; private set; }

    [Header("Audio Source")]
    [SerializeField] private AudioSource musicSource;

    [Header("City / Street / Vending Machine Glows")]
    [SerializeField] private Graphic[] uiGlowLights;
    [SerializeField] private SpriteRenderer[] worldGlowLights;

    [Header("80s Disco Palette (No Blue/Purple Monotony!)")]
    [SerializeField] private Color[] discoPalette =
    {
        new Color(1.000f, 0.353f, 0.306f, 1f), // Coral #FF5A4E
        new Color(1.000f, 0.722f, 0.180f, 1f), // Amber Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Mint / Turq #28E5C0
        new Color(1.000f, 0.957f, 0.839f, 1f), // Warm White #FFF4D6
        new Color(1.000f, 0.200f, 0.267f, 1f), // Signal Red #FF3344
    };

    [Header("Beat & Pulse Tuning")]
    [SerializeField] private float sensitivity = 14f;
    [SerializeField] private float minAlpha = 0.26f;
    [SerializeField] private float maxAlpha = 0.86f;
    [SerializeField] private float scalePulse = 0.28f;
    [SerializeField] private float colorCycleSpeed = 0.22f;
    [SerializeField] private float beatCooldown = 0.26f;

    private readonly float[] spectrum = new float[128];
    private Vector3[] baseUiScales;
    private Vector3[] baseWorldScales;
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
            for (int i = 0; i < uiGlowLights.Length; i++)
            {
                if (uiGlowLights[i] != null) baseUiScales[i] = uiGlowLights[i].transform.localScale;
            }
        }
        if (worldGlowLights != null)
        {
            baseWorldScales = new Vector3[worldGlowLights.Length];
            for (int i = 0; i < worldGlowLights.Length; i++)
            {
                if (worldGlowLights[i] != null) baseWorldScales[i] = worldGlowLights[i].transform.localScale;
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
        beatFlash = Mathf.Max(0f, beatFlash - dt * 4.4f);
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
            rawBass = Mathf.Clamp01((rawBass / 6f) * sensitivity * 1.45f);
            rawMid = Mathf.Clamp01((rawMid / 19f) * sensitivity * 2.25f);
        }
        else
        {
            float t = Time.unscaledTime;
            rawBass = 0.26f + 0.48f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 2.65f)), 4f);
            rawMid = 0.24f + 0.34f * Mathf.Abs(Mathf.Sin(t * 1.85f + 0.7f));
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

        colorPhase = (colorPhase + dt * (colorCycleSpeed + smoothedEnergy * 0.35f)) % 1f;

        if (uiGlowLights != null)
        {
            for (int i = 0; i < uiGlowLights.Length; i++)
            {
                Graphic g = uiGlowLights[i];
                if (g == null) continue;
                ApplyLight(i, uiGlowLights.Length, out Color c, out float p);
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
                ApplyLight(i, worldGlowLights.Length, out Color c, out float p);
                sr.color = c;
                if (baseWorldScales != null && i < baseWorldScales.Length)
                {
                    sr.transform.localScale = baseWorldScales[i] * p;
                }
            }
        }
    }

    private void ApplyLight(int idx, int count, out Color outColor, out float outScale)
    {
        float t = Mathf.Repeat(colorPhase + idx / (float)Mathf.Max(1, count), 1f);
        Color baseCol = EvaluatePalette(t);
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f + idx * 1.15f);
        float intensity = Mathf.Clamp01(smoothedEnergy * 0.65f + beatFlash * 0.45f + wave * 0.25f);
        outColor = Color.Lerp(baseCol, Color.white, beatFlash * 0.22f);
        outColor.a = Mathf.Lerp(minAlpha, maxAlpha, intensity);
        outScale = 1f + (smoothedBass * 0.55f + beatFlash * 0.45f) * scalePulse;
    }

    public Color EvaluatePalette(float t)
    {
        if (discoPalette == null || discoPalette.Length == 0)
        {
            return Color.white;
        }
        if (discoPalette.Length == 1)
        {
            return discoPalette[0];
        }
        float seg = Mathf.Repeat(t, 1f) * discoPalette.Length;
        int i0 = Mathf.FloorToInt(seg) % discoPalette.Length;
        int i1 = (i0 + 1) % discoPalette.Length;
        return Color.Lerp(discoPalette[i0], discoPalette[i1], seg - Mathf.Floor(seg));
    }
}
