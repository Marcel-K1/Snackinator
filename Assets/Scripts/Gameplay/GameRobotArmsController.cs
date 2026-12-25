using UnityEngine;

public class GameRobotArmsController : MonoBehaviour
{
    [Header("Arm References")]
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private SpriteRenderer leftArmRenderer;
    [SerializeField] private SpriteRenderer rightArmRenderer;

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
    }
}
