using System;
using System.Collections;
using UnityEngine;

public class Snack : MonoBehaviour
{
    public static event Action<Snack> OnSnackCaught;
    public static event Action<Snack> OnSnackMissed;

    [SerializeField] private Rigidbody2D snackObject;

    public SnackConfig Config { get; set; }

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

    public bool IsHazard => Config != null && Config.isHazard;

    private Coroutine dropRoutine;

    private void Awake()
    {
        if (snackObject == null)
        {
            snackObject = GetComponent<Rigidbody2D>();
        }
    }

    private void OnEnable()
    {
        if (snackObject == null)
        {
            snackObject = GetComponent<Rigidbody2D>();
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
        }
        dropRoutine = StartCoroutine(SetGravityScaleAfterSeconds());
    }

    private void OnDisable()
    {
        if (dropRoutine != null)
        {
            StopCoroutine(dropRoutine);
            dropRoutine = null;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (other.TryGetComponent(out AudioSource snackEffect))
            {
                snackEffect.Play();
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
            snackObject.gravityScale = gravity;
        }
        dropRoutine = null;
    }
}
