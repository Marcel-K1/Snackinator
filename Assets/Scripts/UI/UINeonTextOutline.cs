using TMPro;
using UnityEngine;

/// <summary>
/// Drives glowing neon light directly along TextMeshPro SDF letter outlines & glow halo —
/// removing the need for an outer rectangle/box frame around SNACKINATOR or End-Screen titles.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class UINeonTextOutline : MonoBehaviour
{
    [Header("Neon Letter Outline & Glow (Inspector)")]
    [SerializeField] private Color coreFaceColor = new Color(1.000f, 0.965f, 0.990f, 1f); // Soft Ice White
    [SerializeField] private Color[] neonPalette =
    {
        new Color(1.000f, 0.176f, 0.584f, 1f), // Hot Pink #FF2D95
        new Color(0.118f, 0.784f, 1.000f, 1f), // Electric Cyan #1EC8FF
        new Color(1.000f, 0.722f, 0.180f, 1f), // Warm Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Mint #28E5C0
        new Color(0.616f, 0.306f, 0.867f, 1f), // Electric Violet #9D4EDD
    };
    [SerializeField] private float cycleSpeed = 0.28f;
    [Range(0.05f, 0.55f)] [SerializeField] private float outlineWidth = 0.26f;
    [Range(0.0f, 1.0f)] [SerializeField] private float glowPowerMin = 0.45f;
    [Range(0.0f, 1.0f)] [SerializeField] private float glowPowerMax = 0.85f;
    [Range(0.05f, 1.0f)] [SerializeField] private float glowOuter = 0.40f;
    [SerializeField] private float beatPulseBoost = 0.32f;

    private TextMeshProUGUI tmp;
    private Material runtimeMat;
    private float phase;

    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
    private static readonly int GlowPowerId = Shader.PropertyToID("_GlowPower");
    private static readonly int GlowOuterId = Shader.PropertyToID("_GlowOuter");
    private static readonly int GlowInnerId = Shader.PropertyToID("_GlowInner");

    private void Awake()
    {
        tmp = GetComponent<TextMeshProUGUI>();
        SetupMaterial();
    }

    private void OnEnable()
    {
        if (tmp == null) tmp = GetComponent<TextMeshProUGUI>();
        SetupMaterial();
        ApplyNeon(0f);
    }

    private void OnDestroy()
    {
        if (runtimeMat != null)
        {
            Destroy(runtimeMat);
            runtimeMat = null;
        }
    }

    private void SetupMaterial()
    {
        if (tmp == null || tmp.fontSharedMaterial == null) return;
        if (runtimeMat == null)
        {
            runtimeMat = new Material(tmp.fontSharedMaterial);
            runtimeMat.EnableKeyword("OUTLINE_ON");
            runtimeMat.EnableKeyword("GLOW_ON");
            tmp.fontMaterial = runtimeMat;
        }
        tmp.color = coreFaceColor;
    }

    private void Update()
    {
        if (runtimeMat == null) return;
        phase = Mathf.Repeat(phase + Time.unscaledDeltaTime * cycleSpeed, 1f);
        ApplyNeon(phase);
    }

    private void ApplyNeon(float t)
    {
        if (runtimeMat == null || neonPalette == null || neonPalette.Length == 0) return;
        float beat = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.BeatFlash : 0f;
        float energy = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.NormalizedEnergy : 0.45f;

        Color c = Evaluate(t);
        Color glowC = Color.Lerp(c, Color.white, beat * 0.22f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
        float power = Mathf.Clamp01(Mathf.Lerp(glowPowerMin, glowPowerMax, energy * 0.65f + pulse * 0.35f) + beat * beatPulseBoost);

        runtimeMat.SetColor(OutlineColorId, c);
        runtimeMat.SetFloat(OutlineWidthId, outlineWidth);
        runtimeMat.SetColor(GlowColorId, glowC);
        runtimeMat.SetFloat(GlowOuterId, glowOuter);
        runtimeMat.SetFloat(GlowInnerId, 0.05f);
        runtimeMat.SetFloat(GlowPowerId, power);
    }

    private Color Evaluate(float t)
    {
        if (neonPalette.Length == 1) return neonPalette[0];
        float seg = Mathf.Repeat(t, 1f) * neonPalette.Length;
        int i0 = Mathf.FloorToInt(seg) % neonPalette.Length;
        int i1 = (i0 + 1) % neonPalette.Length;
        return Color.Lerp(neonPalette[i0], neonPalette[i1], seg - Mathf.Floor(seg));
    }
}
