using UnityEngine;

public class GameRobotArmsController : MonoBehaviour
{
    [Header("Arm References")]
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private SpriteRenderer leftArmRenderer;
    [SerializeField] private SpriteRenderer rightArmRenderer;

    [Header("Neon Arm Edge Glow (Music & Action Reactive)")]
    [SerializeField] private SpriteRenderer leftArmGlow;
    [SerializeField] private SpriteRenderer rightArmGlow;
    [SerializeField] private Color primaryGlowColor = new Color(0.118f, 0.784f, 1.000f, 1f);   // Cyan-Blue #1EC8FF
    [SerializeField] private Color secondaryGlowColor = new Color(1.000f, 0.176f, 0.584f, 1f); // Hot Pink #FF2D95
    [SerializeField] private Color hazardGlowColor = new Color(1.000f, 0.180f, 0.333f, 1f);    // Signal Red #FF2E55
    [SerializeField] private float glowMinAlpha = 0.30f;
    [SerializeField] private float glowMaxAlpha = 0.90f;
    [SerializeField] private float catchGlowSpike = 0.48f;
    [SerializeField] private float musicGlowWeight = 0.45f;

    [Header("Arm Headlight / Spotlight Cones (Aimed At Vending Machine)")]
    [SerializeField] private SpriteRenderer leftArmSpotCone;
    [SerializeField] private SpriteRenderer rightArmSpotCone;
    [SerializeField] private Light leftArmSpotLight;
    [SerializeField] private Light rightArmSpotLight;
    [SerializeField] private Color leftSpotColor = new Color(0.118f, 0.784f, 1.000f, 1f);   // Cyan #1EC8FF
    [SerializeField] private Color rightSpotColor = new Color(1.000f, 0.176f, 0.584f, 1f);  // Hot Pink #FF2D95
    [SerializeField] private Color warmSpotAccent = new Color(1.000f, 0.722f, 0.180f, 1f);  // Gold #FFB82E
    [SerializeField] private float spotMinAlpha = 0.16f;
    [SerializeField] private float spotMaxAlpha = 0.54f;
    [SerializeField] private float spotBeatBoost = 0.25f;
    [SerializeField] private float spotLightMinIntensity = 4.5f;
    [SerializeField] private float spotLightMaxIntensity = 14.0f;

    [Header("Movement Sources")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private AutomaticMovement armMovement;

    [Header("Subtle Follow Tuning (Inspector)")]
    [SerializeField] private float horizontalFollowX = 0.52f;
    [SerializeField] private float verticalFollowY = 0.90f;
    [SerializeField] private float maxTiltDegrees = 8.0f;
    [SerializeField] private float followSmoothSpeed = 9.0f;
    [SerializeField] private float returningDropOffsetY = -0.42f;

    [Header("Catch / Keypad Reaction")]
    [SerializeField] private float catchKickOffset = 0.42f;
    [SerializeField] private float catchKickAngle = 9.5f;
    [SerializeField] private float catchKickDuration = 0.22f;
    [SerializeField] private float hazardRecoilOffset = 0.55f;

    [Header("Idle Breath")]
    [SerializeField] private float idleBreathAmplitude = 0.14f;
    [SerializeField] private float idleBreathSpeed = 2.1f;

    private Vector3 leftBasePos;
    private Vector3 rightBasePos;
    private float leftBaseRotZ;
    private float rightBaseRotZ;
    private float catchKickTimer;
    private float hazardKickTimer;
    private float smoothNormX;
    private float smoothNormY;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        }
        if (armMovement == null)
        {
            armMovement = FindAnyObjectByType<AutomaticMovement>();
        }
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
        if (snack == null)
        {
            return;
        }
        if (snack.IsHazard)
        {
            hazardKickTimer = catchKickDuration * 1.25f;
        }
        else
        {
            catchKickTimer = catchKickDuration;
        }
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

        // Music- & action-reactive neon edge glow + headlight spotlight cones on both robot arms
        float musicEnergy = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.NormalizedEnergy : 0.35f;
        float beat = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.BeatFlash : 0f;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.0f);

        if (leftArmGlow != null || rightArmGlow != null)
        {
            float alpha = Mathf.Clamp01(Mathf.Lerp(glowMinAlpha, glowMaxAlpha, (musicEnergy * musicGlowWeight + beat * 0.45f + pulse * 0.2f)) + kickT * catchGlowSpike);
            Color leftCol = recoilT > 0.05f ? hazardGlowColor : Color.Lerp(primaryGlowColor, secondaryGlowColor, pulse * 0.55f);
            Color rightCol = recoilT > 0.05f ? hazardGlowColor : Color.Lerp(secondaryGlowColor, primaryGlowColor, pulse * 0.55f);
            leftCol.a = alpha;
            rightCol.a = alpha;
            if (leftArmGlow != null) leftArmGlow.color = leftCol;
            if (rightArmGlow != null) rightArmGlow.color = rightCol;
        }

        if (leftArmSpotCone != null || rightArmSpotCone != null || leftArmSpotLight != null || rightArmSpotLight != null)
        {
            float drive = Mathf.Clamp01(musicEnergy * 0.65f + beat * 0.45f + kickT * 0.6f);
            float coneAlpha = Mathf.Clamp01(Mathf.Lerp(spotMinAlpha, spotMaxAlpha, drive) + beat * spotBeatBoost + kickT * 0.24f);
            Color lSpotCol = recoilT > 0.05f ? hazardGlowColor : Color.Lerp(leftSpotColor, warmSpotAccent, pulse * 0.28f);
            Color rSpotCol = recoilT > 0.05f ? hazardGlowColor : Color.Lerp(rightSpotColor, warmSpotAccent, (1f - pulse) * 0.28f);

            if (leftArmSpotCone != null)
            {
                Color c = lSpotCol; c.a = coneAlpha;
                leftArmSpotCone.color = c;
            }
            if (rightArmSpotCone != null)
            {
                Color c = rSpotCol; c.a = coneAlpha;
                rightArmSpotCone.color = c;
            }
            float spotInt = Mathf.Lerp(spotLightMinIntensity, spotLightMaxIntensity, drive) + beat * 4.5f + kickT * 5.0f;
            if (leftArmSpotLight != null)
            {
                leftArmSpotLight.color = lSpotCol;
                leftArmSpotLight.intensity = spotInt;
            }
            if (rightArmSpotLight != null)
            {
                rightArmSpotLight.color = rSpotCol;
                rightArmSpotLight.intensity = spotInt;
            }
        }
    }
}
