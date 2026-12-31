using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Controls both Cobalt/Magenta vending robot arms and their SINGLE coupled URP 2D spotlight per arm:
/// - Strictly 1 Light2D spotlight per arm (no duplicate ArmTipBeam cones, no random vertical wander).
/// - Each spotlight aims directly toward (playerMovement.x, armMovement.y) so it follows BOTH
///   horizontal player input AND vertical catcher-arm height smoothly!
/// - Uses cached Shader.PropertyToID + reusable MaterialPropertyBlock (zero GC per frame).
/// </summary>
public class GameRobotArmsController : MonoBehaviour
{
    public static GameRobotArmsController Instance { get; private set; }

    [Header("Arm References")]
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private SpriteRenderer leftArmRenderer;
    [SerializeField] private SpriteRenderer rightArmRenderer;

    [Header("Neon Arm Edge Glow (Hybrid Amber / Cobalt-Violet)")]
    [SerializeField] private SpriteRenderer leftArmGlow;
    [SerializeField] private SpriteRenderer rightArmGlow;
    [SerializeField] private Color leftSpotColor = new Color(1.000f, 0.690f, 0.000f, 1f);  // Amber Glow #FFB000
    [SerializeField] private Color rightSpotColor = new Color(0.553f, 0.000f, 1.000f, 1f); // Ultra-Violet #8D00FF
    [SerializeField] private Color hazardGlowColor = new Color(1.000f, 0.161f, 0.290f, 1f);// Signal Red #FF294A
    [SerializeField] private float glowMinAlpha = 0.62f;
    [SerializeField] private float glowMaxAlpha = 1.00f;
    [SerializeField] private float catchGlowSpike = 0.30f;
    [SerializeField] private float musicGlowWeight = 0.38f;
    [SerializeField] private float glowEmissionBase = 1.25f;

    [Header("Single Coupled URP 2D Spotlight Per Arm (Player X + Arm Y)")]
    [SerializeField] private Light2D leftTipLight2D;
    [SerializeField] private Light2D rightTipLight2D;
    [SerializeField] private float tipSpotBaseIntensity = 3.8f;
    [SerializeField] private float tipSpotBeatBoost = 0.85f;
    [SerializeField] private float aimSmoothSpeed = 7.5f;
    [SerializeField] private float leftMinWorldAngle = -88f;
    [SerializeField] private float leftMaxWorldAngle = -14f;
    [SerializeField] private float rightMinWorldAngle = 14f;
    [SerializeField] private float rightMaxWorldAngle = 88f;
    [SerializeField] private bool blendSubtleWithMusic = true;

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

    [Header("Right-Arm Coin Insert Animation")]
    [SerializeField] private float coinThrowDuration = 0.28f;
    [SerializeField] private Vector2 coinThrowOffset = new Vector2(-1.15f, 3.2f);
    [SerializeField] private float coinThrowAngle = 24f;
    [SerializeField] private Vector3 rightHandTipLocalOffset = new Vector3(-1.35f, 1.55f, 0f);

    [Header("Idle Breath")]
    [SerializeField] private float idleBreathAmplitude = 0.14f;
    [SerializeField] private float idleBreathSpeed = 2.0f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private MaterialPropertyBlock mpb;
    private Vector3 leftBasePos;
    private Vector3 rightBasePos;
    private float leftBaseRotZ;
    private float rightBaseRotZ;
    private float catchKickTimer;
    private float hazardKickTimer;
    private float rightCoinThrowTimer;
    private float smoothNormX;
    private float smoothNormY;

    public Light2D LeftTipLight2D => leftTipLight2D;
    public Light2D RightTipLight2D => rightTipLight2D;

    private void Awake()
    {
        Instance = this;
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
    }

    private void Start()
    {
        Color skin = ProgressionManager.GetSelectedSkin().color;
        if (leftArmRenderer != null) leftArmRenderer.color = skin;
        if (rightArmRenderer != null) rightArmRenderer.color = skin;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void TriggerRightArmCoinInsert()
    {
        rightCoinThrowTimer = Mathf.Max(0.10f, coinThrowDuration);
    }

    public Vector3 GetRightArmCoinSpawnWorldPos()
    {
        return rightArm != null
            ? rightArm.TransformPoint(rightHandTipLocalOffset)
            : new Vector3(9.8f, -9.2f, 0f);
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
        float targetNormY = 0.35f;
        bool isReturning = false;

        Vector3 targetWorld = new Vector3(-1.70f, 1.0f, 0f);
        if (playerMovement != null)
        {
            targetWorld.x = playerMovement.transform.position.x;
            float mid = (playerMovement.MinX + playerMovement.MaxX) * 0.5f;
            float half = Mathf.Max(0.5f, (playerMovement.MaxX - playerMovement.MinX) * 0.5f);
            targetNormX = Mathf.Clamp((playerMovement.transform.position.x - mid) / half, -1f, 1f);
        }

        if (armMovement != null)
        {
            targetWorld.y = armMovement.transform.position.y;
            isReturning = armMovement.IsReturning;
            float range = Mathf.Max(1f, armMovement.TopEndY - armMovement.BottomStartY);
            targetNormY = Mathf.Clamp01((armMovement.transform.position.y - armMovement.BottomStartY) / range);
        }

        smoothNormX = Mathf.Lerp(smoothNormX, targetNormX, Mathf.Clamp01(dt * followSmoothSpeed));
        smoothNormY = Mathf.Lerp(smoothNormY, targetNormY, Mathf.Clamp01(dt * (followSmoothSpeed * 0.8f)));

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

        float throwT = 0f;
        if (rightCoinThrowTimer > 0f)
        {
            rightCoinThrowTimer = Mathf.Max(0f, rightCoinThrowTimer - dt);
            float norm = 1f - (rightCoinThrowTimer / Mathf.Max(0.05f, coinThrowDuration));
            throwT = Mathf.Sin(norm * Mathf.PI);
        }

        if (rightArm != null)
        {
            float rx = rightBasePos.x + smoothNormX * horizontalFollowX - kickT * catchKickOffset + recoilT * hazardRecoilOffset + shakeX + throwT * coinThrowOffset.x;
            float ry = rightBasePos.y + smoothNormY * verticalFollowY - breath + returnDrop + kickT * 0.34f + throwT * coinThrowOffset.y;
            float rrot = rightBaseRotZ - smoothNormX * maxTiltDegrees + kickT * catchKickAngle - recoilT * 12f + throwT * coinThrowAngle;
            rightArm.localPosition = new Vector3(rx, ry, rightBasePos.z);
            rightArm.localEulerAngles = new Vector3(0f, 0f, rrot);
        }

        float musicEnergy = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.NormalizedEnergy : 0.35f;
        float beat = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.BeatFlash : 0f;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.9f);

        Color leftCol = leftSpotColor;
        Color rightCol = rightSpotColor;
        if (blendSubtleWithMusic && MusicReactiveVendingLEDs.Instance != null)
        {
            leftCol = Color.Lerp(leftSpotColor, MusicReactiveVendingLEDs.Instance.CurrentBeatColor, 0.22f);
            rightCol = Color.Lerp(rightSpotColor, SnackinatorTheme.LaserCobalt, 0.25f + musicEnergy * 0.15f);
        }
        if (recoilT > 0.05f)
        {
            leftCol = hazardGlowColor;
            rightCol = hazardGlowColor;
        }

        mpb.SetFloat(EmissionBoostId, glowEmissionBase + musicEnergy * 0.38f + kickT * 0.35f);

        if (leftArmGlow != null || rightArmGlow != null)
        {
            float alpha = Mathf.Clamp01(Mathf.Lerp(glowMinAlpha, glowMaxAlpha, (musicEnergy * musicGlowWeight + beat * 0.18f + pulse * 0.16f)) + kickT * catchGlowSpike);
            Color lcGlow = leftCol; lcGlow.a = alpha;
            Color rcGlow = rightCol; rcGlow.a = alpha;
            if (leftArmGlow != null) { leftArmGlow.color = lcGlow; leftArmGlow.SetPropertyBlock(mpb); }
            if (rightArmGlow != null) { rightArmGlow.color = rcGlow; rightArmGlow.SetPropertyBlock(mpb); }
        }

        // Single strong spotlight per arm, aimed cleanly at (playerX, armY) — NO random wander!
        float drive = Mathf.Clamp01(musicEnergy * 0.55f + beat * 0.26f + kickT * 0.45f);
        float targetIntensity = tipSpotBaseIntensity + drive * tipSpotBeatBoost + kickT * 0.45f;
        float colorLerp = Mathf.Clamp01(dt * 4.5f);
        float intLerp = Mathf.Clamp01(dt * 5.0f);
        float aimLerp = Mathf.Clamp01(dt * aimSmoothSpeed);

        Color leftSpotBeamCol = recoilT > 0.05f ? hazardGlowColor : Color.Lerp(leftCol, Color.white, 0.10f);
        Color rightSpotBeamCol = recoilT > 0.05f ? hazardGlowColor : Color.Lerp(rightCol, Color.white, 0.10f);
        AimSpotlight(leftTipLight2D, targetWorld, leftMinWorldAngle, leftMaxWorldAngle, leftSpotBeamCol, targetIntensity, colorLerp, intLerp, aimLerp);
        AimSpotlight(rightTipLight2D, targetWorld, rightMinWorldAngle, rightMaxWorldAngle, rightSpotBeamCol, targetIntensity, colorLerp, intLerp, aimLerp);
    }

    private static void AimSpotlight(Light2D spot, Vector3 targetWorld, float minZ, float maxZ, Color targetCol, float targetInt, float colorLerp, float intLerp, float aimLerp)
    {
        if (spot == null) return;
        spot.color = Color.Lerp(spot.color, targetCol, colorLerp);
        spot.intensity = Mathf.Lerp(spot.intensity, targetInt, intLerp);

        Vector2 dir = (Vector2)(targetWorld - spot.transform.position);
        if (dir.sqrMagnitude > 0.01f)
        {
            float rawAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            float clamped = Mathf.Clamp(Mathf.DeltaAngle(0f, rawAngle), minZ, maxZ);
            spot.transform.rotation = Quaternion.Slerp(spot.transform.rotation, Quaternion.Euler(0f, 0f, clamped), aimLerp);
        }
    }
}
