using UnityEngine;
using UnityEngine.Rendering.Universal;

public class GameRobotArmsController : MonoBehaviour
{
    [Header("Arm References")]
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private SpriteRenderer leftArmRenderer;
    [SerializeField] private SpriteRenderer rightArmRenderer;

    [Header("Neon Arm Edge Glow (Music & Action Pulse)")]
    [SerializeField] private SpriteRenderer leftArmGlow;
    [SerializeField] private SpriteRenderer rightArmGlow;
    [SerializeField] private Color primaryGlowColor = new Color(0.118f, 0.784f, 1.000f, 1f);   // Cyan-Blue #1EC8FF
    [SerializeField] private Color secondaryGlowColor = new Color(1.000f, 0.176f, 0.584f, 1f); // Hot Pink #FF2D95
    [SerializeField] private Color hazardGlowColor = new Color(1.000f, 0.180f, 0.333f, 1f);    // Signal Red #FF2E55
    [SerializeField] private float glowMinAlpha = 0.40f;
    [SerializeField] private float glowMaxAlpha = 0.92f;
    [SerializeField] private float catchGlowSpike = 0.28f;
    [SerializeField] private float musicGlowWeight = 0.38f;
    [SerializeField] private float glowEmissionBase = 1.10f;

    [Header("Directed URP 2D Arm-Tip Spotlights (Onto Vending Machine)")]
    [SerializeField] private Light2D leftTipLight2D;
    [SerializeField] private Light2D rightTipLight2D;
    [SerializeField] private SpriteRenderer leftTipBeam;
    [SerializeField] private SpriteRenderer rightTipBeam;
    [SerializeField] private float tipSpotBaseIntensity = 4.8f;
    [SerializeField] private float tipSpotBeatBoost = 2.2f;
    [SerializeField] private float tipBeamMinAlpha = 0.32f;
    [SerializeField] private float tipBeamMaxAlpha = 0.66f;
    [SerializeField] private float spotAimTrackAngle = 14f;
    [SerializeField] private bool syncSpotColorWithMusic = true;

    [Header("Organic Vertical Spotlight Wander (Smooth, Zero Jitter)")]
    [SerializeField] private float randomSweepAngleRange = 22f;
    [SerializeField] private float randomSweepRetargetMin = 1.6f;
    [SerializeField] private float randomSweepRetargetMax = 3.2f;
    [SerializeField] private float randomSweepSmoothSpeed = 2.1f;

    [Header("Movement Sources")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private AutomaticMovement armMovement;

    [Header("Follow Tuning (Inspector)")]
    [SerializeField] private float horizontalFollowX = 0.56f;
    [SerializeField] private float verticalFollowY = 0.96f;
    [SerializeField] private float maxTiltDegrees = 8.5f;
    [SerializeField] private float followSmoothSpeed = 9.0f;
    [SerializeField] private float returningDropOffsetY = -0.42f;

    [Header("Catch / Keypad Reaction")]
    [SerializeField] private float catchKickOffset = 0.44f;
    [SerializeField] private float catchKickAngle = 9.5f;
    [SerializeField] private float catchKickDuration = 0.22f;
    [SerializeField] private float hazardRecoilOffset = 0.55f;

    [Header("Idle Breath")]
    [SerializeField] private float idleBreathAmplitude = 0.14f;
    [SerializeField] private float idleBreathSpeed = 2.0f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private MaterialPropertyBlock mpb;
    private Vector3 leftBasePos;
    private Vector3 rightBasePos;
    private float leftBaseRotZ;
    private float rightBaseRotZ;
    private float leftLightBaseRotZ;
    private float rightLightBaseRotZ;
    private float leftBeamBaseRotZ;
    private float rightBeamBaseRotZ;
    private float leftWanderAngle;
    private float rightWanderAngle;
    private float leftWanderTarget;
    private float rightWanderTarget;
    private float leftWanderTimer;
    private float rightWanderTimer;
    private float catchKickTimer;
    private float hazardKickTimer;
    private float smoothNormX;
    private float smoothNormY;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        if (playerMovement == null) playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (armMovement == null) armMovement = FindAnyObjectByType<AutomaticMovement>();

        if (leftArm != null)
        {
            leftBasePos = leftArm.localPosition;
            leftBaseRotZ = leftArm.localEulerAngles.z;
            if (leftArmRenderer == null) leftArmRenderer = leftArm.GetComponent<SpriteRenderer>();
        }
        if (rightArm != null)
        {
            rightBasePos = rightArm.localPosition;
            rightBaseRotZ = rightArm.localEulerAngles.z;
            if (rightArmRenderer == null) rightArmRenderer = rightArm.GetComponent<SpriteRenderer>();
        }
        if (leftTipLight2D != null) leftLightBaseRotZ = leftTipLight2D.transform.localEulerAngles.z;
        if (rightTipLight2D != null) rightLightBaseRotZ = rightTipLight2D.transform.localEulerAngles.z;
        if (leftTipBeam != null) leftBeamBaseRotZ = leftTipBeam.transform.localEulerAngles.z;
        if (rightTipBeam != null) rightBeamBaseRotZ = rightTipBeam.transform.localEulerAngles.z;
        leftWanderTimer = Random.Range(0.4f, randomSweepRetargetMin);
        rightWanderTimer = Random.Range(0.4f, randomSweepRetargetMin);
    }

    private void Start()
    {
        Color skin = ProgressionManager.GetSelectedSkin().color;
        if (leftArmRenderer != null) leftArmRenderer.color = skin;
        if (rightArmRenderer != null) rightArmRenderer.color = skin;
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null) return;
        if (snack.IsHazard) hazardKickTimer = catchKickDuration * 1.25f;
        else catchKickTimer = catchKickDuration;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float targetNormX = 0f;
        float targetNormY = 0f;
        bool isReturning = false;

        if (playerMovement != null)
        {
            float mid = (playerMovement.MinX + playerMovement.MaxX) * 0.5f;
            float half = Mathf.Max(0.5f, (playerMovement.MaxX - playerMovement.MinX) * 0.5f);
            targetNormX = Mathf.Clamp((playerMovement.transform.position.x - mid) / half, -1f, 1f);
        }

        if (armMovement != null)
        {
            isReturning = armMovement.IsReturning;
            float range = Mathf.Max(1f, armMovement.TopEndY - armMovement.BottomStartY);
            targetNormY = Mathf.Clamp01((armMovement.transform.position.y - armMovement.BottomStartY) / range);
        }

        smoothNormX = Mathf.Lerp(smoothNormX, targetNormX, Mathf.Clamp01(dt * followSmoothSpeed));
        smoothNormY = Mathf.Lerp(smoothNormY, targetNormY, Mathf.Clamp01(dt * (followSmoothSpeed * 0.7f)));

        float breath = Mathf.Sin(Time.unscaledTime * idleBreathSpeed) * idleBreathAmplitude;
        float returnDrop = isReturning ? returningDropOffsetY : 0f;

        float kickT = 0f;
        if (catchKickTimer > 0f)
        {
            catchKickTimer = Mathf.Max(0f, catchKickTimer - dt);
            kickT = Mathf.Sin((catchKickTimer / Mathf.Max(0.01f, catchKickDuration)) * Mathf.PI);
        }

        float recoilT = 0f;
        if (hazardKickTimer > 0f)
        {
            hazardKickTimer = Mathf.Max(0f, hazardKickTimer - dt);
            recoilT = hazardKickTimer / Mathf.Max(0.01f, catchKickDuration * 1.25f);
        }

        float shakeX = recoilT > 0f ? Mathf.Sin(Time.unscaledTime * 55f) * 0.25f * recoilT : 0f;

        if (leftArm != null)
        {
            float lx = leftBasePos.x + smoothNormX * horizontalFollowX + kickT * catchKickOffset - recoilT * hazardRecoilOffset + shakeX;
            float ly = leftBasePos.y + smoothNormY * verticalFollowY + breath + returnDrop + kickT * 0.26f;
            float lrot = leftBaseRotZ - smoothNormX * maxTiltDegrees - kickT * catchKickAngle + recoilT * 12f;
            leftArm.localPosition = new Vector3(lx, ly, leftBasePos.z);
            leftArm.localEulerAngles = new Vector3(0f, 0f, lrot);
        }

        if (rightArm != null)
        {
            float rx = rightBasePos.x + smoothNormX * horizontalFollowX - kickT * catchKickOffset + recoilT * hazardRecoilOffset + shakeX;
            float ry = rightBasePos.y + smoothNormY * verticalFollowY - breath + returnDrop + kickT * 0.34f;
            float rrot = rightBaseRotZ - smoothNormX * maxTiltDegrees + kickT * catchKickAngle - recoilT * 12f;
            rightArm.localPosition = new Vector3(rx, ry, rightBasePos.z);
            rightArm.localEulerAngles = new Vector3(0f, 0f, rrot);
        }

        float musicEnergy = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.NormalizedEnergy : 0.35f;
        float beat = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.BeatFlash : 0f;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.9f);

        Color beatPrimary = (syncSpotColorWithMusic && MusicReactiveVendingLEDs.Instance != null)
            ? MusicReactiveVendingLEDs.Instance.CurrentBeatColor
            : primaryGlowColor;
        Color beatSecondary = (syncSpotColorWithMusic && MusicReactiveVendingLEDs.Instance != null)
            ? MusicReactiveVendingLEDs.Instance.ComplementaryBeatColor
            : secondaryGlowColor;

        mpb.SetFloat(EmissionBoostId, glowEmissionBase + musicEnergy * 0.45f + kickT * 0.4f);

        if (leftArmGlow != null || rightArmGlow != null)
        {
            float alpha = Mathf.Clamp01(Mathf.Lerp(glowMinAlpha, glowMaxAlpha, (musicEnergy * musicGlowWeight + beat * 0.22f + pulse * 0.20f)) + kickT * catchGlowSpike);
            Color leftCol = recoilT > 0.05f ? hazardGlowColor : beatPrimary;
            Color rightCol = recoilT > 0.05f ? hazardGlowColor : beatSecondary;
            leftCol.a = alpha;
            rightCol.a = alpha;
            if (leftArmGlow != null) { leftArmGlow.color = leftCol; leftArmGlow.SetPropertyBlock(mpb); }
            if (rightArmGlow != null) { rightArmGlow.color = rightCol; rightArmGlow.SetPropertyBlock(mpb); }
        }

        // Smooth URP 2D arm-tip spotlights & visible beam cones tracking tray position in XY
        if (leftTipLight2D != null || rightTipLight2D != null || leftTipBeam != null || rightTipBeam != null)
        {
            float drive = Mathf.Clamp01(musicEnergy * 0.55f + beat * 0.30f + kickT * 0.45f);
            float targetIntensity = tipSpotBaseIntensity + drive * tipSpotBeatBoost + kickT * 0.75f;
            float beamAlpha = Mathf.Clamp01(Mathf.Lerp(tipBeamMinAlpha, tipBeamMaxAlpha, drive));
            Color lc = recoilT > 0.05f ? hazardGlowColor : beatPrimary;
            Color rc = recoilT > 0.05f ? hazardGlowColor : beatSecondary;
            float colorLerp = Mathf.Clamp01(dt * 4.5f);
            float intLerp = Mathf.Clamp01(dt * 5.0f);

            // Smooth independent random up/down spotlight wander (zero jitter)
            float udt = Time.unscaledDeltaTime;
            leftWanderTimer -= udt;
            if (leftWanderTimer <= 0f)
            {
                leftWanderTarget = Random.Range(-randomSweepAngleRange, randomSweepAngleRange);
                leftWanderTimer = Random.Range(randomSweepRetargetMin, Mathf.Max(randomSweepRetargetMin, randomSweepRetargetMax));
            }
            rightWanderTimer -= udt;
            if (rightWanderTimer <= 0f)
            {
                rightWanderTarget = Random.Range(-randomSweepAngleRange, randomSweepAngleRange);
                rightWanderTimer = Random.Range(randomSweepRetargetMin, Mathf.Max(randomSweepRetargetMin, randomSweepRetargetMax));
            }
            float wanderBlend = Mathf.Clamp01(udt * randomSweepSmoothSpeed);
            leftWanderAngle = Mathf.Lerp(leftWanderAngle, leftWanderTarget, wanderBlend);
            rightWanderAngle = Mathf.Lerp(rightWanderAngle, rightWanderTarget, wanderBlend);

            float leftDelta = (smoothNormY - 0.35f) * spotAimTrackAngle + leftWanderAngle;
            float rightDelta = -(smoothNormY - 0.35f) * spotAimTrackAngle + rightWanderAngle;

            if (leftTipLight2D != null)
            {
                leftTipLight2D.color = Color.Lerp(leftTipLight2D.color, lc, colorLerp);
                leftTipLight2D.intensity = Mathf.Lerp(leftTipLight2D.intensity, targetIntensity, intLerp);
                leftTipLight2D.transform.localEulerAngles = new Vector3(0f, 0f, leftLightBaseRotZ + leftDelta);
            }
            if (rightTipLight2D != null)
            {
                rightTipLight2D.color = Color.Lerp(rightTipLight2D.color, rc, colorLerp);
                rightTipLight2D.intensity = Mathf.Lerp(rightTipLight2D.intensity, targetIntensity, intLerp);
                rightTipLight2D.transform.localEulerAngles = new Vector3(0f, 0f, rightLightBaseRotZ + rightDelta);
            }
            if (leftTipBeam != null)
            {
                var c = lc; c.a = beamAlpha;
                leftTipBeam.color = c;
                leftTipBeam.SetPropertyBlock(mpb);
                leftTipBeam.transform.localEulerAngles = new Vector3(0f, 0f, leftBeamBaseRotZ + leftDelta);
            }
            if (rightTipBeam != null)
            {
                var c = rc; c.a = beamAlpha;
                rightTipBeam.color = c;
                rightTipBeam.SetPropertyBlock(mpb);
                rightTipBeam.transform.localEulerAngles = new Vector3(0f, 0f, rightBeamBaseRotZ + rightDelta);
            }
        }
    }
}
