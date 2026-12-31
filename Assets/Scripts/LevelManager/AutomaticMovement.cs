using UnityEngine;

public class AutomaticMovement : MonoBehaviour
{
    public enum ArmPhase
    {
        BottomPause,
        Rising,
        TopPause,
        Returning
    }

    [Header("Vertical Travel (World Y)")]
    [SerializeField] private float armX = -1.495f;
    [SerializeField] private float bottomStartY = -12.34f;
    [SerializeField] private float topEndY = 14.58f;

    [Header("Timing & Easing (Auto-Return Descent)")]
    [Min(0.5f)] [SerializeField] private float riseDuration = 4.6f;
    [Min(0.3f)] [SerializeField] private float returnDuration = 1.35f;
    [Min(0f)] [SerializeField] private float bottomPauseDuration = 0.10f;
    [Min(0f)] [SerializeField] private float topPauseDuration = 0.14f;
    [SerializeField] private AnimationCurve riseEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve returnEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Player Vertical Control (Up Only, Auto-Return Down)")]
    [SerializeField] private bool enableManualUpwardControl = true;
    [SerializeField] private float manualRiseSpeed = 16.5f;
    [SerializeField] private float dragUpFollowGain = 14.0f;
    [SerializeField] private float upwardDragDeadzone = 0.28f;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Difficulty Scaling & Limits")]
    [Range(0.25f, 3f)] [SerializeField] private float speedMultiplier = 1.06f;
    [SerializeField] private float maxVerticalVelocity = 38f;

    [Header("Return-Trip Catch Lock & Grayscale Visuals")]
    [SerializeField] private Color returningTint = new Color(0.70f, 0.74f, 0.80f, 0.62f);
    [SerializeField] private Color returnCatchActiveTint = new Color(0.68f, 1.00f, 0.90f, 1.00f);
    [SerializeField] private Material returningGrayscaleMaterial;
    [SerializeField] private SpriteRenderer armRailRenderer;

    [Header("References")]
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Collider2D playerCatchCollider;
    [SerializeField] private SpriteRenderer playerSpriteRenderer;

    private ArmPhase phase = ArmPhase.BottomPause;
    private float phaseTime;
    private Color activeSkinColor = Color.white;
    private Material defaultPlayerMat;
    private Material defaultRailMat;

    public float SpeedMultiplier
    {
        get => speedMultiplier;
        set => speedMultiplier = Mathf.Clamp(value, 0.25f, 3f);
    }

    public float Speed
    {
        get => speedMultiplier * 10f;
        set
        {
            if (value <= 0.01f)
            {
                speedMultiplier = 0f;
            }
            else
            {
                speedMultiplier = Mathf.Clamp(value / 15f, 0.5f, 2.2f);
            }
        }
    }

    public ArmPhase CurrentPhase => phase;
    public bool IsReturning => phase == ArmPhase.Returning;
    public bool IsReturnCatchUnlocked => PowerUpController.Instance != null && PowerUpController.Instance.IsReturnCatchActive;
    public bool CanCatch => phase != ArmPhase.Returning || IsReturnCatchUnlocked;
    public float BottomStartY => bottomStartY;
    public float TopEndY => topEndY;

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }
        if (playerCatchCollider == null)
        {
            Transform child = transform.Find("Player");
            if (child != null)
            {
                playerCatchCollider = child.GetComponent<Collider2D>();
            }
        }
        if (playerSpriteRenderer == null)
        {
            Transform child = transform.Find("Player");
            if (child != null)
            {
                playerSpriteRenderer = child.GetComponent<SpriteRenderer>();
            }
        }
        if (armRailRenderer == null)
        {
            armRailRenderer = GetComponent<SpriteRenderer>();
        }
        if (playerMovement == null)
        {
            playerMovement = GetComponentInChildren<PlayerMovement>();
        }
        if (playerSpriteRenderer != null) defaultPlayerMat = playerSpriteRenderer.sharedMaterial;
        if (armRailRenderer != null) defaultRailMat = armRailRenderer.sharedMaterial;
    }

    private void Start()
    {
        phase = ArmPhase.Rising;
        phaseTime = 0f;
        activeSkinColor = ProgressionManager.GetSelectedSkin().color;
        if (body != null)
        {
            body.position = new Vector2(armX, bottomStartY);
            body.linearVelocity = Vector2.zero;
        }
        ApplyCatchState();
    }

    private void Update()
    {
        ApplyCatchState();
    }

    private void FixedUpdate()
    {
        if (body == null)
        {
            return;
        }

        if (!GameManager.IsRoundActive || speedMultiplier <= 0.001f)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        float dt = Time.fixedDeltaTime;
        phaseTime += dt * speedMultiplier;

        float targetY = body.position.y;

        switch (phase)
        {
            case ArmPhase.Rising:
            {
                if (enableManualUpwardControl)
                {
                    float kbUp = Mathf.Max(0f, Input.GetAxisRaw("Vertical"));
                    if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) kbUp = 1f;

                    float pointerUpStep = 0f;
                    if (playerMovement != null && playerMovement.IsPointerDragging)
                    {
                        float deltaY = playerMovement.PointerWorldY - body.position.y;
                        if (deltaY > upwardDragDeadzone)
                        {
                            float desiredStep = deltaY * Mathf.Clamp01(dragUpFollowGain * dt);
                            pointerUpStep = Mathf.Min(Mathf.Max(desiredStep, deltaY * 0.15f), manualRiseSpeed * speedMultiplier * dt * 1.45f);
                        }
                    }

                    float kbUpStep = kbUp * manualRiseSpeed * speedMultiplier * dt;
                    float upwardDelta = Mathf.Max(kbUpStep, pointerUpStep);
                    targetY = Mathf.Clamp(body.position.y + upwardDelta, bottomStartY, topEndY);

                    if (targetY >= topEndY - 0.08f)
                    {
                        targetY = topEndY;
                        phase = ArmPhase.TopPause;
                        phaseTime = 0f;
                    }
                }
                else
                {
                    float t = Mathf.Clamp01(phaseTime / Mathf.Max(0.25f, riseDuration));
                    float eased = riseEaseCurve != null ? riseEaseCurve.Evaluate(t) : t;
                    targetY = Mathf.LerpUnclamped(bottomStartY, topEndY, eased);
                    if (t >= 1f)
                    {
                        phase = ArmPhase.TopPause;
                        phaseTime = 0f;
                        targetY = topEndY;
                    }
                }
                break;
            }

            case ArmPhase.TopPause:
            {
                targetY = topEndY;
                if (phaseTime >= topPauseDuration)
                {
                    phase = ArmPhase.Returning;
                    phaseTime = 0f;
                }
                break;
            }

            case ArmPhase.Returning:
            {
                float t = Mathf.Clamp01(phaseTime / Mathf.Max(0.2f, returnDuration));
                float eased = returnEaseCurve != null ? returnEaseCurve.Evaluate(t) : t;
                targetY = Mathf.LerpUnclamped(topEndY, bottomStartY, eased);
                if (t >= 1f)
                {
                    phase = ArmPhase.BottomPause;
                    phaseTime = 0f;
                    targetY = bottomStartY;
                }
                break;
            }

            case ArmPhase.BottomPause:
            {
                targetY = bottomStartY;
                if (phaseTime >= bottomPauseDuration)
                {
                    phase = ArmPhase.Rising;
                    phaseTime = 0f;
                }
                break;
            }
        }

        ApplyCatchState();

        float vy = (targetY - body.position.y) / Mathf.Max(0.0001f, dt);
        vy = Mathf.Clamp(vy, -maxVerticalVelocity, maxVerticalVelocity);
        float vx = (armX - body.position.x) / Mathf.Max(0.0001f, dt);
        vx = Mathf.Clamp(vx, -10f, 10f);

        body.linearVelocity = new Vector2(vx, vy);
    }

    private void ApplyCatchState()
    {
        bool canCatch = CanCatch;
        bool boostedReturn = phase == ArmPhase.Returning && IsReturnCatchUnlocked;

        if (playerCatchCollider != null && playerCatchCollider.enabled != canCatch)
        {
            playerCatchCollider.enabled = canCatch;
        }
        if (playerSpriteRenderer != null)
        {
            Material desiredMat = canCatch ? defaultPlayerMat : (returningGrayscaleMaterial != null ? returningGrayscaleMaterial : defaultPlayerMat);
            if (desiredMat != null && playerSpriteRenderer.sharedMaterial != desiredMat)
            {
                playerSpriteRenderer.sharedMaterial = desiredMat;
            }
            Color targetColor = !canCatch
                ? new Color(returningTint.r, returningTint.g, returningTint.b, returningTint.a)
                : (boostedReturn ? new Color(activeSkinColor.r * returnCatchActiveTint.r, activeSkinColor.g * returnCatchActiveTint.g, activeSkinColor.b * returnCatchActiveTint.b, 1f) : activeSkinColor);
            if (playerSpriteRenderer.color != targetColor)
            {
                playerSpriteRenderer.color = targetColor;
            }
        }
        if (armRailRenderer != null)
        {
            Material desiredRailMat = canCatch ? defaultRailMat : (returningGrayscaleMaterial != null ? returningGrayscaleMaterial : defaultRailMat);
            if (desiredRailMat != null && armRailRenderer.sharedMaterial != desiredRailMat)
            {
                armRailRenderer.sharedMaterial = desiredRailMat;
            }
            Color railColor = !canCatch
                ? new Color(returningTint.r, returningTint.g, returningTint.b, returningTint.a)
                : (boostedReturn ? returnCatchActiveTint : Color.white);
            if (armRailRenderer.color != railColor)
            {
                armRailRenderer.color = railColor;
            }
        }
    }

    public void SetPhaseForTest(ArmPhase newPhase)
    {
        phase = newPhase;
        phaseTime = 0f;
        ApplyCatchState();
    }

    public float SimulateVerticalStepForTest(float currentY, float verticalInput, float dt)
    {
        if (phase != ArmPhase.Rising)
        {
            return currentY;
        }
        float upOnly = Mathf.Max(0f, verticalInput);
        float nextY = Mathf.Clamp(currentY + upOnly * manualRiseSpeed * speedMultiplier * dt, bottomStartY, topEndY);
        if (nextY >= topEndY - 0.08f)
        {
            nextY = topEndY;
            phase = ArmPhase.TopPause;
            phaseTime = 0f;
        }
        return nextY;
    }

    public float SimulateDragStepForTest(float currentY, float dragWorldY, float dt)
    {
        if (phase != ArmPhase.Rising)
        {
            return currentY;
        }
        float deltaY = dragWorldY - currentY;
        float upStep = 0f;
        if (deltaY > upwardDragDeadzone)
        {
            float desiredStep = deltaY * Mathf.Clamp01(dragUpFollowGain * dt);
            upStep = Mathf.Min(Mathf.Max(desiredStep, deltaY * 0.15f), manualRiseSpeed * speedMultiplier * dt * 1.45f);
        }
        float nextY = Mathf.Clamp(currentY + upStep, bottomStartY, topEndY);
        if (nextY >= topEndY - 0.08f)
        {
            nextY = topEndY;
            phase = ArmPhase.TopPause;
            phaseTime = 0f;
        }
        return nextY;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("DownMovement") && phase == ArmPhase.Rising)
        {
            phase = ArmPhase.TopPause;
            phaseTime = 0f;
        }
    }
}
