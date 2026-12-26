using UnityEngine;

public class PowerUpController : MonoBehaviour
{
    public const string MagnetUpgradeKey = "Upgrade_MagnetBonus";

    public static PowerUpController Instance { get; private set; }

    [Header("Magnet Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float magnetRadius = 9f;
    [SerializeField] private float magnetPullSpeed = 24f;

    [Header("Tray-Length Malus Tuning (Inspector)")]
    [Range(0.35f, 0.9f)] [SerializeField] private float shrinkWidthMultiplier = 0.56f;
    [Min(1f)] [SerializeField] private float shrinkDefaultDuration = 6.5f;
    [Range(0.60f, 0.98f)] [SerializeField] private float skewWidthMultiplier = 0.86f;
    [Range(4f, 20f)] [SerializeField] private float skewTiltDegrees = 11.5f;
    [Min(1f)] [SerializeField] private float skewDefaultDuration = 4.5f;
    [Range(0f, 8f)] [SerializeField] private float skewSidewaysDriftSpeed = 2.6f;
    [Min(2f)] [SerializeField] private float trayMorphLerpSpeed = 9.0f;

    [Header("Return-Catch PowerUp (Inspector)")]
    [Min(1f)] [SerializeField] private float returnCatchDefaultDuration = 8.0f;

    private float magnetTimeRemaining;
    private float returnCatchTimeRemaining;
    private float shrinkTimeRemaining;
    private float skewTimeRemaining;
    private float skewSign = 1f;
    private float currentTrayWidthMult = 1f;
    private float currentTrayTiltDeg = 0f;
    private AutomaticMovement armMovement;

    public bool IsMagnetActive => magnetTimeRemaining > 0f;
    public float MagnetTimeRemaining => magnetTimeRemaining;
    public bool IsReturnCatchActive => returnCatchTimeRemaining > 0f;
    public float ReturnCatchTimeRemaining => returnCatchTimeRemaining;
    public bool IsShrinkMalusActive => shrinkTimeRemaining > 0f;
    public float ShrinkMalusRemaining => shrinkTimeRemaining;
    public bool IsSkewMalusActive => skewTimeRemaining > 0f;
    public float SkewMalusRemaining => skewTimeRemaining;
    public float CurrentTrayWidthMultiplier => currentTrayWidthMult;
    public float CurrentTrayTiltDeg => currentTrayTiltDeg;
    public float SkewTiltDirection => IsSkewMalusActive ? skewSign : 0f;
    public float SkewSidewaysDrift => IsSkewMalusActive ? (-skewSign * skewSidewaysDriftSpeed) : 0f;
    public float SkewWidthMultiplier => skewWidthMultiplier;
    public float SkewTiltDegrees => skewTiltDegrees;
    public float SkewDefaultDuration => skewDefaultDuration;

    public void ActivateReturnCatchForTest(float duration)
    {
        Instance = this;
        returnCatchTimeRemaining = Mathf.Max(0f, duration);
    }

    private void Awake()
    {
        Instance = this;
        if (playerTransform == null)
        {
            var pm = FindAnyObjectByType<PlayerMovement>();
            if (pm != null) playerTransform = pm.transform;
        }
        if (playerTransform != null)
        {
            armMovement = playerTransform.GetComponentInParent<AutomaticMovement>();
        }
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !GameManager.IsRoundActive)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (magnetTimeRemaining > 0f) magnetTimeRemaining = Mathf.Max(0f, magnetTimeRemaining - dt);
        if (returnCatchTimeRemaining > 0f) returnCatchTimeRemaining = Mathf.Max(0f, returnCatchTimeRemaining - dt);
        if (shrinkTimeRemaining > 0f) shrinkTimeRemaining = Mathf.Max(0f, shrinkTimeRemaining - dt);
        if (skewTimeRemaining > 0f) skewTimeRemaining = Mathf.Max(0f, skewTimeRemaining - dt);

        float targetWidth = 1f;
        if (IsShrinkMalusActive) targetWidth = Mathf.Min(targetWidth, shrinkWidthMultiplier);
        if (IsSkewMalusActive) targetWidth = Mathf.Min(targetWidth, skewWidthMultiplier);
        float targetTilt = IsSkewMalusActive ? skewTiltDegrees * skewSign : 0f;

        float blend = Mathf.Clamp01(dt * trayMorphLerpSpeed);
        currentTrayWidthMult = Mathf.Lerp(currentTrayWidthMult, targetWidth, blend);
        currentTrayTiltDeg = Mathf.Lerp(currentTrayTiltDeg, targetTilt, blend);
    }

    private void FixedUpdate()
    {
        if (!IsMagnetActive || !GameManager.IsRoundActive || playerTransform == null)
        {
            return;
        }
        if (armMovement != null && !armMovement.CanCatch)
        {
            return;
        }

        Vector2 targetPos = playerTransform.position;
        float radiusSqr = magnetRadius * magnetRadius;

        foreach (Snack snack in Snack.ActiveSnacks)
        {
            if (snack == null || snack.IsHazard || snack.ItemType != SnackItemType.Regular || !snack.IsCatchableNow)
            {
                continue;
            }

            Vector2 snackPos = snack.transform.position;
            Vector2 toPlayer = targetPos - snackPos;
            if (toPlayer.sqrMagnitude <= radiusSqr && toPlayer.sqrMagnitude > 0.04f)
            {
                if (snack.TryGetComponent(out Rigidbody2D rb))
                {
                    rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, toPlayer.normalized * magnetPullSpeed, 0.25f);
                }
            }
        }
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null || snack.Config == null)
        {
            return;
        }

        switch (snack.ItemType)
        {
            case SnackItemType.MagnetPowerUp:
                float bonus = PlayerPrefs.GetFloat(MagnetUpgradeKey, 0f);
                float duration = snack.Config.effectDuration + bonus;
                magnetTimeRemaining = Mathf.Max(magnetTimeRemaining, duration);
                break;

            case SnackItemType.TimeBonusPowerUp:
            case SnackItemType.Hazard:
                if (Mathf.Abs(snack.Config.timeDelta) > 0.01f)
                {
                    TimerController.instance?.AddTime(snack.Config.timeDelta);
                }
                break;

            case SnackItemType.ShrinkTrayMalus:
                float shDur = snack.Config.effectDuration > 0f ? snack.Config.effectDuration : shrinkDefaultDuration;
                shrinkTimeRemaining = Mathf.Max(shrinkTimeRemaining, shDur);
                break;

            case SnackItemType.SkewTrayMalus:
                float skDur = snack.Config.effectDuration > 0f ? snack.Config.effectDuration : skewDefaultDuration;
                skewSign = Random.value < 0.5f ? -1f : 1f;
                skewTimeRemaining = Mathf.Max(skewTimeRemaining, skDur);
                break;

            case SnackItemType.ReturnCatchPowerUp:
                float rcDur = snack.Config.effectDuration > 0f ? snack.Config.effectDuration : returnCatchDefaultDuration;
                returnCatchTimeRemaining = Mathf.Max(returnCatchTimeRemaining, rcDur);
                break;
        }
    }
}
