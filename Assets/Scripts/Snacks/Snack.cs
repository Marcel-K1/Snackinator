using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Snack : MonoBehaviour
{
    public static readonly HashSet<Snack> ActiveSnacks = new HashSet<Snack>();

    public static event Action<Snack> OnSnackCaught;
    public static event Action<Snack> OnSnackMissed;

    [SerializeField] private Rigidbody2D snackObject;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float immediateDropKickVelocity = -3.2f;

    [Header("True Fall Catch Threshold (No Hover-Over-Shelf Catch!)")]
    [Min(0f)] [SerializeField] private float minFallDistanceBeforeCatch = 1.45f;
    [Min(0f)] [SerializeField] private float minFallTimeBeforeCatch = 0.14f;

    public SnackConfig Config { get; set; }

    public SnackItemType ItemType => Config != null ? Config.itemType : SnackItemType.Regular;

    public float Points
    {
        get
        {
            if (Config != null)
            {
                return Config.points;
            }

            if (CompareTag("Soda")) return 5f;
            if (CompareTag("Chocolate")) return 6f;
            if (CompareTag("Chips")) return 9f;
            if (CompareTag("Nuts")) return 10f;
            if (CompareTag("Candy")) return 15f;
            return 0f;
        }
    }

    public bool IsHazard => Config != null && Config.IsHazardItem;
    public Color DisplayColor => Config != null ? Config.tintColor : Color.white;

    private Coroutine dropRoutine;
    private float runtimeGravityMultiplier = 1f;
    private float spawnWorldY;
    private float spawnTime;
    private Vector3 prefabBaseScale = Vector3.one;
    private bool hasCapturedBaseScale;
    private float pendingScaleMultiplier = 1f;
    private Color pendingVariantTint = Color.white;
    private bool hasPendingVariantTint;

    public bool IsCatchableNow =>
        (spawnWorldY - transform.position.y) >= minFallDistanceBeforeCatch &&
        (Time.time - spawnTime) >= minFallTimeBeforeCatch &&
        (snackObject == null || snackObject.linearVelocity.y < -0.05f);

    public void SetSpawnOriginForTest(float worldY, float startTime)
    {
        spawnWorldY = worldY;
        spawnTime = startTime;
    }

    public void SetRuntimeGravityMultiplier(float mult)
    {
        runtimeGravityMultiplier = Mathf.Clamp(mult, 0.35f, 3.0f);
    }

    public void ApplySpawnVariation(float scaleMultiplier, Color variantTint)
    {
        EnsureBaseScale();
        pendingScaleMultiplier = Mathf.Clamp(scaleMultiplier, 0.4f, 2.0f);
        pendingVariantTint = variantTint;
        hasPendingVariantTint = true;
        transform.localScale = prefabBaseScale * pendingScaleMultiplier;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = pendingVariantTint;
        }
    }

    private void EnsureBaseScale()
    {
        if (!hasCapturedBaseScale)
        {
            prefabBaseScale = transform.localScale;
            hasCapturedBaseScale = true;
        }
    }

    private void Awake()
    {
        EnsureBaseScale();
        if (snackObject == null)
        {
            snackObject = GetComponent<Rigidbody2D>();
        }
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    private void OnEnable()
    {
        ActiveSnacks.Add(this);
        EnsureBaseScale();
        spawnWorldY = transform.position.y;
        spawnTime = Time.time;

        if (snackObject == null)
        {
            snackObject = GetComponent<Rigidbody2D>();
        }
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        transform.localScale = prefabBaseScale * pendingScaleMultiplier;
        if (spriteRenderer != null)
        {
            if (hasPendingVariantTint)
            {
                spriteRenderer.color = pendingVariantTint;
            }
            else if (Config != null)
            {
                spriteRenderer.color = Config.tintColor;
            }
        }

        if (snackObject != null)
        {
            snackObject.linearVelocity = Vector2.zero;
            snackObject.angularVelocity = 0f;
            snackObject.gravityScale = 0f;
        }

        if (dropRoutine != null)
        {
            StopCoroutine(dropRoutine);
            dropRoutine = null;
        }

        // Instant unmistakable drop right when leaving the front edge of the shelf (no coroutine linger)
        float delay = Config != null ? Config.hoverDelay : 0f;
        float gravity = Config != null ? Config.gravityScale : 3f;
        if (delay <= 0.001f)
        {
            if (snackObject != null)
            {
                snackObject.gravityScale = gravity * runtimeGravityMultiplier;
                snackObject.linearVelocity = new Vector2(0f, immediateDropKickVelocity);
            }
        }
        else
        {
            dropRoutine = StartCoroutine(SetGravityScaleAfterSeconds());
        }
    }

    private void OnDisable()
    {
        ActiveSnacks.Remove(this);
        runtimeGravityMultiplier = 1f;
        pendingScaleMultiplier = 1f;
        hasPendingVariantTint = false;
        if (hasCapturedBaseScale)
        {
            transform.localScale = prefabBaseScale;
        }

        if (dropRoutine != null)
        {
            StopCoroutine(dropRoutine);
            dropRoutine = null;
        }
    }

    private void OnDestroy()
    {
        ActiveSnacks.Remove(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHandleTrigger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHandleTrigger(other);
    }

    private void TryHandleTrigger(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (!IsCatchableNow)
            {
                return;
            }
            AutomaticMovement arm = other.GetComponentInParent<AutomaticMovement>();
            if (arm != null && !arm.CanCatch)
            {
                return;
            }
            OnSnackCaught?.Invoke(this);
            gameObject.SetActive(false);
        }
        else if (other.CompareTag("Bottom"))
        {
            OnSnackMissed?.Invoke(this);
            gameObject.SetActive(false);
        }
    }

    private IEnumerator SetGravityScaleAfterSeconds()
    {
        float delay = Config != null ? Config.hoverDelay : 0.25f;
        float gravity = Config != null ? Config.gravityScale : 3f;

        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (snackObject != null)
        {
            snackObject.gravityScale = gravity * runtimeGravityMultiplier;
        }
        dropRoutine = null;
    }
}
