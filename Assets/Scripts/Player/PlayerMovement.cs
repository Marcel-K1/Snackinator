using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float m_speedPlayer = 35f;
    [SerializeField] private float dragFollowSpeed = 28f;
    [SerializeField] private float maxHorizontalSpeed = 55f;
    [SerializeField] private float minX = -9.8f;
    [SerializeField] private float maxX = 4.3f;

    [Header("References")]
    [SerializeField] private Rigidbody2D rigidbodyPlayer;

    private Camera mainCam;
    private bool isDragging;
    private float targetWorldX;
    private float targetWorldY;
    private float keyboardInput;
    private int activeFingerId = -1;

    public bool IsPointerDragging => isDragging;
    public float PointerWorldY => targetWorldY;

    public float SpeedPlayer
    {
        get => m_speedPlayer;
        set => m_speedPlayer = value;
    }

    public float MinX => minX;
    public float MaxX => maxX;

    private void Awake()
    {
        if (rigidbodyPlayer == null)
        {
            rigidbodyPlayer = GetComponent<Rigidbody2D>();
        }
        mainCam = Camera.main;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !GameManager.IsRoundActive)
        {
            isDragging = false;
            keyboardInput = 0f;
            activeFingerId = -1;
            return;
        }

        if (mainCam == null)
        {
            mainCam = Camera.main;
        }

        bool pointerHandled = false;

        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                if (t.phase == TouchPhase.Began)
                {
                    if (!IsPointerOverUI(t.fingerId))
                    {
                        activeFingerId = t.fingerId;
                        isDragging = true;
                        UpdateTargetFromScreen(t.position);
                        pointerHandled = true;
                        break;
                    }
                }
                else if (t.fingerId == activeFingerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        UpdateTargetFromScreen(t.position);
                        pointerHandled = true;
                    }
                    else
                    {
                        isDragging = false;
                        activeFingerId = -1;
                    }
                    break;
                }
            }
        }
        else if (Input.GetMouseButton(0))
        {
            if (Input.GetMouseButtonDown(0))
            {
                isDragging = !IsPointerOverUI(-1);
            }

            if (isDragging)
            {
                UpdateTargetFromScreen(Input.mousePosition);
                pointerHandled = true;
            }
        }
        else
        {
            isDragging = false;
            activeFingerId = -1;
        }

        if (!pointerHandled)
        {
            keyboardInput = Input.GetAxisRaw("Horizontal");
        }
        else
        {
            keyboardInput = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (rigidbodyPlayer == null)
        {
            return;
        }

        float currentYVel = rigidbodyPlayer.linearVelocity.y;

        if (!GameManager.IsRoundActive)
        {
            rigidbodyPlayer.linearVelocity = new Vector2(0f, currentYVel);
            return;
        }

        float vx;
        if (isDragging)
        {
            float deltaX = targetWorldX - rigidbodyPlayer.position.x;
            vx = Mathf.Clamp(deltaX * dragFollowSpeed, -maxHorizontalSpeed, maxHorizontalSpeed);
        }
        else
        {
            vx = keyboardInput * m_speedPlayer;
        }

        // Tactile, fair sideways pull matching the visible tilt angle of SCHIEFER KORB
        if (PowerUpController.Instance != null && PowerUpController.Instance.IsSkewMalusActive)
        {
            vx += PowerUpController.Instance.SkewSidewaysDrift;
        }

        if (rigidbodyPlayer.position.x <= minX && vx < 0f)
        {
            vx = 0f;
        }
        else if (rigidbodyPlayer.position.x >= maxX && vx > 0f)
        {
            vx = 0f;
        }

        rigidbodyPlayer.linearVelocity = new Vector2(vx, currentYVel);
    }

    private void UpdateTargetFromScreen(Vector2 screenPos)
    {
        if (mainCam == null)
        {
            return;
        }

        float distance = Mathf.Abs(transform.position.z - mainCam.transform.position.z);
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, distance));
        targetWorldX = Mathf.Clamp(worldPos.x, minX, maxX);
        targetWorldY = worldPos.y;
    }

    private static bool IsPointerOverUI(int fingerId)
    {
        if (EventSystem.current == null)
        {
            return false;
        }
        return fingerId >= 0
            ? EventSystem.current.IsPointerOverGameObject(fingerId)
            : EventSystem.current.IsPointerOverGameObject();
    }
}
