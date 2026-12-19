using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class MenuFallingSnack : MonoBehaviour
{
    public static event Action<MenuFallingSnack> OnSnackMissedGround;

    [SerializeField] private int visualPoints = 10;
    [SerializeField] private float groundThresholdY = -4.0f;

    private Rigidbody2D rb;
    private MenuRainSpawner owner;
    private float spawnTimestamp;

    public bool HasTouchedGround { get; private set; }
    public int VisualPoints => visualPoints;
    public float SpawnTimestamp => spawnTimestamp;
    public Rigidbody2D Body => rb != null ? rb : (rb = GetComponent<Rigidbody2D>());

    public MenuRainSpawner Owner
    {
        get => owner;
        set => owner = value;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void ResetForDrop()
    {
        HasTouchedGround = false;
        spawnTimestamp = Time.unscaledTime;
    }

    public void ConfigureDropPhysics(float customGravityScale)
    {
        Rigidbody2D body = Body;
        if (body != null)
        {
            body.gravityScale = Mathf.Max(0.1f, customGravityScale);
        }
    }

    public void MarkCaughtAndRecycle()
    {
        HasTouchedGround = true;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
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

    private void MarkMissedGround()
    {
        if (HasTouchedGround)
        {
            return;
        }
        HasTouchedGround = true;
        OnSnackMissedGround?.Invoke(this);
    }
}
