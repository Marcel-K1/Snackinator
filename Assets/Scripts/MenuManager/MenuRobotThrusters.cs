using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Grounding air-jet foot thrusters for the MainMenu robot mascot:
/// - Left & right pulsing cyan/gold downward exhaust plumes beneath the boots.
/// - Ground air-cushion ripple ring locked to groundWorldY directly under the robot.
/// - Single URP 2D Point Light2D illuminating the wet alley floor & robot boots.
/// Uses cached Shader.PropertyToID + reusable MaterialPropertyBlock (zero GC per frame).
/// </summary>
public class MenuRobotThrusters : MonoBehaviour
{
    [Header("Thruster References")]
    [SerializeField] private SpriteRenderer leftPlume;
    [SerializeField] private SpriteRenderer rightPlume;
    [SerializeField] private SpriteRenderer groundRing;
    [SerializeField] private Light2D thrusterLight2D;

    [Header("Ground Air-Cushion Anchoring (Inspector)")]
    [SerializeField] private float groundWorldY = -2.85f;
    [SerializeField] private Vector3 ringBaseScale = new Vector3(1.55f, 0.90f, 1f);

    [Header("Colors & Pulse (Calm, Zero Strobe)")]
    [SerializeField] private Color coreColor = new Color(0.173f, 0.910f, 1.000f, 1f);   // Electric Cyan #2CE8FF
    [SerializeField] private Color accentColor = new Color(1.000f, 0.722f, 0.180f, 1f); // Warm Gold #FFB82E
    [SerializeField] private Vector3 plumeBaseScale = new Vector3(0.46f, 0.62f, 1f);
    [SerializeField] private float pulseSpeed = 11.0f;
    [SerializeField] private float pulseAmplitude = 0.16f;
    [SerializeField] private float velocityStretchFactor = 0.08f;
    [SerializeField] private float velocityTiltFactor = 6.0f;
    [SerializeField] private float baseEmissionBoost = 1.15f;
    [SerializeField] private float baseLightIntensity = 1.65f;
    [SerializeField] private float musicLightBoost = 0.45f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private MaterialPropertyBlock mpb;
    private float prevX;
    private float smoothedSpeed;

    public SpriteRenderer LeftPlume => leftPlume;
    public SpriteRenderer RightPlume => rightPlume;
    public SpriteRenderer GroundRing => groundRing;
    public Light2D ThrusterLight2D => thrusterLight2D;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        prevX = transform.position.x;
    }

    private void LateUpdate()
    {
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
        float speedStretch = 1f + Mathf.Clamp(speedMag * velocityStretchFactor, 0f, 0.42f);
        float tiltDeg = Mathf.Clamp(-smoothedSpeed * velocityTiltFactor, -18f, 18f);

        Color jetCol = Color.Lerp(coreColor, accentColor, musicEnergy * 0.22f);
        float emit = baseEmissionBoost + musicEnergy * 0.45f;
        mpb.SetFloat(EmissionBoostId, emit);

        if (leftPlume != null)
        {
            leftPlume.transform.localScale = new Vector3(
                plumeBaseScale.x * (0.94f + 0.06f * pulseA),
                plumeBaseScale.y * pulseA * speedStretch,
                1f);
            leftPlume.transform.localEulerAngles = new Vector3(0f, 0f, tiltDeg);
            Color c = jetCol;
            c.a = Mathf.Clamp01(0.76f + 0.16f * (pulseA - 1f) / Mathf.Max(0.01f, pulseAmplitude));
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
            c.a = Mathf.Clamp01(0.76f + 0.16f * (pulseB - 1f) / Mathf.Max(0.01f, pulseAmplitude));
            rightPlume.color = c;
            rightPlume.SetPropertyBlock(mpb);
        }

        if (groundRing != null)
        {
            float heightGap = Mathf.Max(0f, transform.position.y - (-0.72f));
            float ringScalePulse = 1f + 0.08f * Mathf.Sin(t * (pulseSpeed * 0.65f)) + musicEnergy * 0.10f;
            groundRing.transform.position = new Vector3(currX, groundWorldY, groundRing.transform.position.z);
            groundRing.transform.rotation = Quaternion.identity;
            groundRing.transform.localScale = new Vector3(
                ringBaseScale.x * ringScalePulse * (1f + heightGap * 0.18f),
                ringBaseScale.y * ringScalePulse,
                1f);
            Color rc = Color.Lerp(coreColor, accentColor, 0.18f + musicEnergy * 0.18f);
            rc.a = Mathf.Clamp01(0.56f + musicEnergy * 0.24f - heightGap * 0.12f);
            groundRing.color = rc;
            groundRing.SetPropertyBlock(mpb);
        }

        if (thrusterLight2D != null)
        {
            thrusterLight2D.color = Color.Lerp(coreColor, accentColor, musicEnergy * 0.20f);
            thrusterLight2D.intensity = baseLightIntensity + musicEnergy * musicLightBoost + Mathf.Sin(t * 6.5f) * 0.10f;
        }
    }
}
