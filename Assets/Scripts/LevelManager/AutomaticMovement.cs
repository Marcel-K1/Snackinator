using UnityEngine;

public class AutomaticMovement : MonoBehaviour
{
    [SerializeField] private float _speed = 15f;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Vector2 startPos = new Vector2(-2.75f, -7.2f);
    [SerializeField] private bool endPosition = false;

    public float Speed
    {
        get => _speed;
        set => _speed = value;
    }

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }
    }

    private void FixedUpdate()
    {
        if (body == null)
        {
            return;
        }

        if (!GameManager.IsRoundActive)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        if (!endPosition)
        {
            body.linearVelocity = new Vector2(0f, _speed);
        }
        else
        {
            body.linearVelocity = Vector2.zero;
            body.position = startPos;
            endPosition = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("DownMovement"))
        {
            endPosition = true;
        }
    }
}
