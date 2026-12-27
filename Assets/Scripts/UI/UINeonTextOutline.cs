using TMPro;
using UnityEngine;

/// <summary>
/// Drives a crisp Outrun neon glass-tube outline directly along TextMeshPro SDF letters
/// (Hybrid palette: Sunset Magenta, Coral Neon, Amber Glow — NO overexposure or box frame).
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class UINeonTextOutline : MonoBehaviour
{
    [Header("Neon Glass-Tube Outline (Hybrid Concept 1 + 2)")]
    [SerializeField] private Color coreFaceColor = new Color(1.000f, 0.945f, 0.922f, 1f); // Warm Neon-Tube Cream #FFF1EB
    [SerializeField] private Color[] neonPalette =
    {
        new Color(1.000f, 0.000f, 0.498f, 1f), // Sunset Magenta #FF007F
        new Color(1.000f, 0.239f, 0.353f, 1f), // Coral Neon #FF3D5A
        new Color(1.000f, 0.690f, 0.000f, 1f), // Amber Glow #FFB000
        new Color(1.000f, 0.239f, 0.353f, 1f), // Coral Neon #FF3D5A
    };
    [SerializeField] private float cycleSpeed = 0.16f;
    [Range(0.05f, 0.55f)] [SerializeField] private float outlineWidth = 0.22f;
    [Range(0.0f, 1.0f)] [SerializeField] private float glowPowerMin = 0.24f;
    [Range(0.0f, 1.0f)] [SerializeField] private float glowPowerMax = 0.38f;
    [Range(0.05f, 1.0f)] [SerializeField] private float glowOuter = 0.22f;
    [SerializeField] private float beatPulseBoost = 0.08f;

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
        float energy = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.NormalizedEnergy : 0.40f;

        Color c = Evaluate(t);
        Color glowC = Color.Lerp(c, SnackinatorTheme.AmberGlow, 0.14f + beat * 0.12f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float power = Mathf.Clamp01(Mathf.Lerp(glowPowerMin, glowPowerMax, energy * 0.55f + pulse * 0.45f) + beat * beatPulseBoost);

        runtimeMat.SetColor(OutlineColorId, c);
        runtimeMat.SetFloat(OutlineWidthId, outlineWidth);
        runtimeMat.SetColor(GlowColorId, glowC);
        runtimeMat.SetFloat(GlowOuterId, glowOuter);
        runtimeMat.SetFloat(GlowInnerId, 0.06f);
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
