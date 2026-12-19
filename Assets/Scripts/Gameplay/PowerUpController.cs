using UnityEngine;

public class PowerUpController : MonoBehaviour
{
    public const string MagnetUpgradeKey = "Upgrade_MagnetBonus";

    public static PowerUpController Instance { get; private set; }

    [SerializeField] private Transform playerTransform;
    [SerializeField] private float magnetRadius = 9f;
    [SerializeField] private float magnetPullSpeed = 24f;

    private float magnetTimeRemaining;
    private AutomaticMovement armMovement;

    public bool IsMagnetActive => magnetTimeRemaining > 0f;
    public float MagnetTimeRemaining => magnetTimeRemaining;

    private void Awake()
    {
        Instance = this;
        if (playerTransform == null)
        {
            var pm = FindAnyObjectByType<PlayerMovement>();
            if (pm != null)
            {
                playerTransform = pm.transform;
            }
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
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !GameManager.IsRoundActive)
        {
            return;
        }

        if (magnetTimeRemaining > 0f)
        {
            magnetTimeRemaining = Mathf.Max(0f, magnetTimeRemaining - Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (!IsMagnetActive || !GameManager.IsRoundActive || playerTransform == null)
        {
            return;
        }
        if (armMovement != null && armMovement.IsReturning)
        {
            return;
        }

        Vector2 targetPos = playerTransform.position;
        float radiusSqr = magnetRadius * magnetRadius;

        foreach (Snack snack in Snack.ActiveSnacks)
        {
            if (snack == null || snack.IsHazard || snack.ItemType != SnackItemType.Regular)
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
                if (Mathf.Abs(snack.Config.timeDelta) > 0.01f)
                {
                    TimerController.instance?.AddTime(snack.Config.timeDelta);
                }
                break;

            case SnackItemType.Hazard:
                if (Mathf.Abs(snack.Config.timeDelta) > 0.01f)
                {
                    TimerController.instance?.AddTime(snack.Config.timeDelta);
                }
                break;
        }
    }
}
