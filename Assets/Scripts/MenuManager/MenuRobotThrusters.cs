using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Grounding air-jet foot thrusters for the MainMenu robot mascot:
/// - Pure left & right pulsing cyan/gold downward exhaust plumes locked to BOTH boot soles
///   via top-center pivot (0.5, 0.94) so they never drift in any pose or animation.
/// - Ground air-cushion ripple ring removed per V10 spec.
/// - Single URP 2D Point Light2D illuminating the wet alley floor & robot boots.
/// Uses cached Shader.PropertyToID + reusable MaterialPropertyBlock (zero GC per frame).
/// </summary>
public class MenuRobotThrusters : MonoBehaviour
{
    [Header("Thruster References")]
    [SerializeField] private SpriteRenderer leftPlume;
    [SerializeField] private SpriteRenderer rightPlume;
    [SerializeField] private Light2D thrusterLight2D;

    [Header("Colors & Pulse (Hybrid Amber Gold / Sun Gold, Zero Strobe)")]
    [SerializeField] private Color coreColor = new Color(1.000f, 0.690f, 0.000f, 1f);   // Amber Glow #FFB000
    [SerializeField] private Color accentColor = new Color(1.000f, 0.898f, 0.000f, 1f); // Sun Gold #FFE500
    [SerializeField] private Vector3 plumeBaseScale = new Vector3(0.50f, 0.66f, 1f);
    [SerializeField] private float pulseSpeed = 11.0f;
    [SerializeField] private float pulseAmplitude = 0.14f;
    [SerializeField] private float velocityStretchFactor = 0.07f;
    [SerializeField] private float velocityTiltFactor = 5.5f;
    [SerializeField] private float baseEmissionBoost = 1.25f;
    [SerializeField] private float baseLightIntensity = 1.85f;
    [SerializeField] private float musicLightBoost = 0.45f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private MaterialPropertyBlock mpb;
    private float prevX;
    private float smoothedSpeed;

    public SpriteRenderer LeftPlume => leftPlume;
    public SpriteRenderer RightPlume => rightPlume;
    public Light2D ThrusterLight2D => thrusterLight2D;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        prevX = transform.position.x;
    }

    private void LateUpdate()
    {
        if (MenuBackgroundPause.IsPaused) return;

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        float currX = transform.position.x;
        float rawSpeed = dt > 0.0001f ? (currX - prevX) / dt : 0f;
        prevX = currX;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, Mathf.Clamp01(dt * 8f));

        float speedMag = Mathf.Abs(smoothedSpeed);
        float musicEnergy = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.NormalizedEnergy : 0.35f;

        float pulseA = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmplitude;
        float pulseB = 1f + Mathf.Sin(t * pulseSpeed * 1.17f + 1.4f) * pulseAmplitude;
        float speedStretch = 1f + Mathf.Clamp(speedMag * velocityStretchFactor, 0f, 0.38f);
        float tiltDeg = Mathf.Clamp(-smoothedSpeed * velocityTiltFactor, -16f, 16f);

        Color jetCol = Color.Lerp(coreColor, accentColor, musicEnergy * 0.22f);
        mpb.SetFloat(EmissionBoostId, baseEmissionBoost + musicEnergy * 0.42f);

        if (leftPlume != null)
        {
            leftPlume.transform.localScale = new Vector3(
                plumeBaseScale.x * (0.94f + 0.06f * pulseA),
                plumeBaseScale.y * pulseA * speedStretch,
                1f);
            leftPlume.transform.localEulerAngles = new Vector3(0f, 0f, tiltDeg);
            Color c = jetCol;
            c.a = Mathf.Clamp01(0.78f + 0.14f * (pulseA - 1f) / Mathf.Max(0.01f, pulseAmplitude));
            leftPlume.color = c;
            leftPlume.SetPropertyBlock(mpb);
        }

        if (rightPlume != null)
        {
            rightPlume.transform.localScale = new Vector3(
                plumeBaseScale.x * (0.94f + 0.06f * pulseB),
                plumeBaseScale.y * pulseB * speedStretch,
                1f);
            rightPlume.transform.localEulerAngles = new Vector3(0f, 0f, tiltDeg);
            Color c = jetCol;
            c.a = Mathf.Clamp01(0.78f + 0.14f * (pulseB - 1f) / Mathf.Max(0.01f, pulseAmplitude));
            rightPlume.color = c;
            rightPlume.SetPropertyBlock(mpb);
        }

        if (thrusterLight2D != null)
        {
            thrusterLight2D.color = Color.Lerp(coreColor, accentColor, musicEnergy * 0.20f);
            thrusterLight2D.intensity = baseLightIntensity + musicEnergy * musicLightBoost + Mathf.Sin(t * 6.5f) * 0.08f;
        }
    }
}
