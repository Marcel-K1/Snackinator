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

    public bool IsCatchableNow =>
        (spawnWorldY - transform.position.y) >= minFallDistanceBeforeCatch &&
        (Time.time - spawnTime) >= minFallTimeBeforeCatch;

    public void SetSpawnOriginForTest(float worldY, float startTime)
    {
        spawnWorldY = worldY;
        spawnTime = startTime;
    }

    public void SetRuntimeGravityMultiplier(float mult)
    {
        runtimeGravityMultiplier = Mathf.Clamp(mult, 0.35f, 3.0f);
    }

    private void Awake()
    {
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

        if (spriteRenderer != null && Config != null)
        {
            spriteRenderer.color = Config.tintColor;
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
