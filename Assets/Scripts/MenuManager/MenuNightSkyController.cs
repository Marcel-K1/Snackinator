using UnityEngine;

/// <summary>
/// Gently animates MainMenu night-sky stars (two out-of-phase twinkle layers)
/// and a subtly glowing Moon using cached shader property IDs and a reusable
/// MaterialPropertyBlock (zero GC per frame, zero strobe, zero extra Light2Ds).
/// </summary>
[DisallowMultipleComponent]
public class MenuNightSkyController : MonoBehaviour
{
    [Header("Sky Sprite Renderers (0 extra Light2D sources)")]
    [SerializeField] private SpriteRenderer moonRenderer;
    [SerializeField] private SpriteRenderer starLayerA;
    [SerializeField] private SpriteRenderer starLayerB;

    [Header("Star Twinkle Tuning (Calm, Non-Strobe)")]
    [SerializeField] private float twinkleSpeedA = 0.72f;
    [SerializeField] private float twinkleSpeedB = 1.08f;
    [Range(0f, 1f)] [SerializeField] private float starMinAlpha = 0.34f;
    [Range(0f, 1f)] [SerializeField] private float starMaxAlpha = 0.90f;

    [Header("Moon Breathing Tuning")]
    [SerializeField] private float moonBreathSpeed = 0.42f;
    [Range(0f, 1f)] [SerializeField] private float moonMinAlpha = 0.84f;
    [Range(0f, 1f)] [SerializeField] private float moonMaxAlpha = 1.00f;
    [SerializeField] private float moonScaleBreath = 0.022f;

    [Header("Emission Reactivity (Optional _EmissionBoost Shader)")]
    [SerializeField] private float emissionBase = 0.92f;
    [SerializeField] private float emissionPulse = 0.16f;
    [SerializeField] private float musicSubtleWeight = 0.10f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");

    private MaterialPropertyBlock mpb;
    private Vector3 moonBaseScale = Vector3.one;
    private Color moonBaseColor = Color.white;
    private Color starABaseColor = Color.white;
    private Color starBBaseColor = Color.white;
    private bool moonHasEmission;
    private bool starAHasEmission;
    private bool starBHasEmission;

    public SpriteRenderer MoonRenderer => moonRenderer;
    public SpriteRenderer StarLayerA => starLayerA;
    public SpriteRenderer StarLayerB => starLayerB;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        CacheRenderer(moonRenderer, ref moonBaseColor, ref moonHasEmission);
        CacheRenderer(starLayerA, ref starABaseColor, ref starAHasEmission);
        CacheRenderer(starLayerB, ref starBBaseColor, ref starBHasEmission);
        if (moonRenderer != null)
        {
            moonBaseScale = moonRenderer.transform.localScale;
        }
    }

    private static void CacheRenderer(SpriteRenderer sr, ref Color baseColor, ref bool hasEmission)
    {
        if (sr == null)
        {
            baseColor = Color.white;
            hasEmission = false;
            return;
        }
        baseColor = sr.color;
        hasEmission = sr.sharedMaterial != null && sr.sharedMaterial.HasProperty(EmissionBoostId);
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        float energy = MenuMusicReactiveLights.Instance != null
            ? MenuMusicReactiveLights.Instance.NormalizedEnergy
            : 0f;
        float calmBoost = energy * musicSubtleWeight;

        if (starLayerA != null)
        {
            float wA = 0.5f + 0.5f * Mathf.Sin(t * twinkleSpeedA);
            Color cA = starABaseColor;
            cA.a = Mathf.Clamp01(Mathf.Lerp(starMinAlpha, starMaxAlpha, wA) + calmBoost * 0.4f);
            starLayerA.color = cA;
            if (starAHasEmission)
            {
                mpb.SetFloat(EmissionBoostId, emissionBase + wA * emissionPulse + calmBoost);
                starLayerA.SetPropertyBlock(mpb);
            }
        }

        if (starLayerB != null)
        {
            float wB = 0.5f + 0.5f * Mathf.Sin(t * twinkleSpeedB + 2.1f);
            Color cB = starBBaseColor;
            cB.a = Mathf.Clamp01(Mathf.Lerp(starMinAlpha, starMaxAlpha, wB) + calmBoost * 0.4f);
            starLayerB.color = cB;
            if (starBHasEmission)
            {
                mpb.SetFloat(EmissionBoostId, emissionBase + wB * emissionPulse + calmBoost);
                starLayerB.SetPropertyBlock(mpb);
            }
        }

        if (moonRenderer != null)
        {
            float wM = 0.5f + 0.5f * Mathf.Sin(t * moonBreathSpeed + 0.7f);
            Color cM = moonBaseColor;
            cM.a = Mathf.Clamp01(Mathf.Lerp(moonMinAlpha, moonMaxAlpha, wM));
            moonRenderer.color = cM;
            moonRenderer.transform.localScale = moonBaseScale * (1f + wM * moonScaleBreath + calmBoost * 0.015f);
            if (moonHasEmission)
            {
                mpb.SetFloat(EmissionBoostId, emissionBase + wM * (emissionPulse * 0.7f) + calmBoost * 0.5f);
                moonRenderer.SetPropertyBlock(mpb);
            }
        }
    }
}
