using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class MenuFallingSnack : MonoBehaviour
{
    public static event Action<MenuFallingSnack> OnSnackMissedGround;

    [SerializeField] private int visualPoints = 10;
    [SerializeField] private float groundThresholdY = -4.0f;

    [Header("Boden-Cleanup (Fade-Out & Pooling)")]
    [Min(1f)] [SerializeField] private float groundedLifetimeMin = 5.5f;
    [Min(1.5f)] [SerializeField] private float groundedLifetimeMax = 9.0f;
    [Min(0.15f)] [SerializeField] private float fadeOutDuration = 0.85f;

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private MenuRainSpawner owner;
    private Vector3 prefabBaseScale = Vector3.one;
    private Vector3 baseScale = Vector3.one;
    private Color prefabBaseColor = Color.white;
    private Color baseColor = Color.white;
    private float spawnTimestamp;
    private float groundedTimer;
    private float assignedGroundedLifetime;
    private bool isFadingOut;
    private float fadeElapsed;
    private bool isDissolving;
    private float dissolveElapsed;
    private float dissolveDuration = 0.26f;
    private Vector3 dissolveStartScale = Vector3.one;

    public bool HasTouchedGround { get; private set; }
    public bool IsFadingOut => isFadingOut;
    public bool IsDissolving => isDissolving;
    public int DropId { get; private set; }
    public int VisualPoints => visualPoints;
    public float SpawnTimestamp => spawnTimestamp;
    public float GroundedTimer => groundedTimer;
    public Rigidbody2D Body => rb != null ? rb : (rb = GetComponent<Rigidbody2D>());

    public MenuRainSpawner Owner
    {
        get => owner;
        set => owner = value;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        prefabBaseScale = transform.localScale;
        baseScale = prefabBaseScale;
        if (spriteRenderer != null)
        {
            prefabBaseColor = spriteRenderer.color;
            baseColor = prefabBaseColor;
        }
    }

    public void ApplySpawnVariation(float scaleMultiplier, Color tint)
    {
        baseScale = prefabBaseScale * Mathf.Max(0.25f, scaleMultiplier);
        baseColor = tint;
        transform.localScale = baseScale;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
    }

    public void ResetForDrop()
    {
        DropId++;
        HasTouchedGround = false;
        isFadingOut = false;
        fadeElapsed = 0f;
        isDissolving = false;
        dissolveElapsed = 0f;
        groundedTimer = 0f;
        assignedGroundedLifetime = 0f;
        spawnTimestamp = Time.unscaledTime;

        if (col != null) col.enabled = true;
        if (rb != null) rb.simulated = true;

        transform.localScale = baseScale;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
    }

    public void ConfigureDropPhysics(float customGravityScale)
    {
        Rigidbody2D body = Body;
        if (body != null)
        {
            body.gravityScale = Mathf.Max(0.1f, customGravityScale);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (isDissolving)
        {
            dissolveElapsed += dt;
            float dT = Mathf.Clamp01(dissolveElapsed / Mathf.Max(0.05f, dissolveDuration));
            if (spriteRenderer != null)
            {
                Color energyCol = Color.Lerp(baseColor, SnackinatorTheme.SunGold, Mathf.Clamp01(dT * 1.4f));
                energyCol.a = Mathf.Lerp(1f, 0f, dT * dT);
                spriteRenderer.color = energyCol;
            }
            float s = dT < 0.25f
                ? Mathf.Lerp(1.0f, 1.18f, dT / 0.25f)
                : Mathf.Lerp(1.18f, 0.14f, (dT - 0.25f) / 0.75f);
            transform.localScale = dissolveStartScale * s;
            transform.position += Vector3.up * (0.95f * dt);
            transform.Rotate(0f, 0f, 140f * dt);

            if (dT >= 1f)
            {
                RecycleToPool();
            }
            return;
        }

        if (!HasTouchedGround)
        {
            return;
        }

        if (!isFadingOut)
        {
            groundedTimer += dt;
            if (groundedTimer >= assignedGroundedLifetime)
            {
                isFadingOut = true;
                fadeElapsed = 0f;
            }
            return;
        }

        fadeElapsed += dt;
        float t = Mathf.Clamp01(fadeElapsed / Mathf.Max(0.05f, fadeOutDuration));
        if (spriteRenderer != null)
        {
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, t);
            spriteRenderer.color = c;
        }
        transform.localScale = Vector3.Lerp(baseScale, baseScale * 0.72f, t);

        if (t >= 1f)
        {
            RecycleToPool();
        }
    }

    public void StartDissolveAndRecycle(float duration = 0.26f)
    {
        if (isDissolving) return;
        HasTouchedGround = true;
        isDissolving = true;
        dissolveElapsed = 0f;
        dissolveDuration = Mathf.Max(0.08f, duration);
        dissolveStartScale = transform.localScale;
        if (col != null) col.enabled = false;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
        }
        MenuRainSpawner.ActiveSnacks.Remove(this);
        if (rb != null)
        {
            MenuRainSpawner.ActiveBodies.Remove(rb);
        }
    }

    public void MarkCaughtAndRecycle()
    {
        HasTouchedGround = true;
        RecycleToPool();
    }

    private void RecycleToPool()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = true;
        }
        if (col != null) col.enabled = true;
        transform.localScale = baseScale;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
        isFadingOut = false;
        fadeElapsed = 0f;
        isDissolving = false;
        dissolveElapsed = 0f;
        groundedTimer = 0f;

        if (owner != null)
        {
            owner.RecycleSnack(this);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (HasTouchedGround)
        {
            return;
        }

        if (collision.gameObject.name.Contains("Bounds") && transform.position.y < groundThresholdY)
        {
            MarkMissedGround();
            return;
        }

        if (collision.gameObject.TryGetComponent(out MenuFallingSnack other) && other.HasTouchedGround)
        {
            MarkMissedGround();
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (HasTouchedGround)
        {
            return;
        }

        if (collision.gameObject.name.Contains("Bounds") && transform.position.y < groundThresholdY)
        {
            MarkMissedGround();
        }
    }

    public void ForceMarkMissedGroundForTest(float customLifetime = -1f)
    {
        HasTouchedGround = true;
        isFadingOut = false;
        fadeElapsed = 0f;
        groundedTimer = 0f;
        assignedGroundedLifetime = customLifetime >= 0f
            ? customLifetime
            : UnityEngine.Random.Range(groundedLifetimeMin, Mathf.Max(groundedLifetimeMin, groundedLifetimeMax));
    }

    private void MarkMissedGround()
    {
        if (HasTouchedGround)
        {
            return;
        }
        HasTouchedGround = true;
        isFadingOut = false;
        fadeElapsed = 0f;
        groundedTimer = 0f;
        assignedGroundedLifetime = UnityEngine.Random.Range(groundedLifetimeMin, Mathf.Max(groundedLifetimeMin, groundedLifetimeMax));
        OnSnackMissedGround?.Invoke(this);
    }
}
