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
    [SerializeField] private float armX = -2.75f;
    [SerializeField] private float bottomStartY = -12.8f;
    [SerializeField] private float topEndY = 17.6f;

    [Header("Timing & Easing")]
    [Min(0.5f)] [SerializeField] private float riseDuration = 4.8f;
    [Min(0.3f)] [SerializeField] private float returnDuration = 1.35f;
    [Min(0f)] [SerializeField] private float bottomPauseDuration = 0.28f;
    [Min(0f)] [SerializeField] private float topPauseDuration = 0.18f;
    [SerializeField] private AnimationCurve riseEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private AnimationCurve returnEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Difficulty Scaling & Limits")]
    [Range(0.25f, 3f)] [SerializeField] private float speedMultiplier = 1f;
    [SerializeField] private float maxVerticalVelocity = 36f;

    [Header("References")]
    [SerializeField] private Rigidbody2D body;

    private ArmPhase phase = ArmPhase.BottomPause;
    private float phaseTime;

    public float SpeedMultiplier
    {
        get => speedMultiplier;
        set => speedMultiplier = Mathf.Clamp(value, 0.25f, 3f);
    }

    // Backwards-compatible convenience property mapped gently onto SpeedMultiplier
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
    public float BottomStartY => bottomStartY;
    public float TopEndY => topEndY;

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }
    }

    private void Start()
    {
        phase = ArmPhase.Rising;
        phaseTime = 0f;
        if (body != null)
        {
            body.position = new Vector2(armX, bottomStartY);
            body.linearVelocity = Vector2.zero;
        }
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
                float t = Mathf.Clamp01(phaseTime / Mathf.Max(0.25f, riseDuration));
                float eased = riseEaseCurve != null ? riseEaseCurve.Evaluate(t) : t;
                targetY = Mathf.LerpUnclamped(bottomStartY, topEndY, eased);
                if (t >= 1f)
                {
                    phase = ArmPhase.TopPause;
                    phaseTime = 0f;
                    targetY = topEndY;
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

        float vy = (targetY - body.position.y) / Mathf.Max(0.0001f, dt);
        vy = Mathf.Clamp(vy, -maxVerticalVelocity, maxVerticalVelocity);
        float vx = (armX - body.position.x) / Mathf.Max(0.0001f, dt);
        vx = Mathf.Clamp(vx, -10f, 10f);

        body.linearVelocity = new Vector2(vx, vy);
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
