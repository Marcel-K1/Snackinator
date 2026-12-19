using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuSnackSwipeInteractor : MonoBehaviour
{
    [Header("Swipe Tuning (Inspector)")]
    [Min(0.5f)] [SerializeField] private float swipeRadius = 2.6f;
    [Min(0.1f)] [SerializeField] private float swipeImpulseStrength = 2.6f;
    [Min(0.5f)] [SerializeField] private float maxImpulsePerSnack = 4.2f;
    [Min(0f)] [SerializeField] private float swipeTorqueStrength = 1.8f;
    [Range(0f, 1f)] [SerializeField] private float upwardLiftBias = 0.28f;
    [Min(2f)] [SerializeField] private float minSwipeDistancePx = 10f;
    [Min(0.02f)] [SerializeField] private float perSnackCooldown = 0.18f;

    [Header("UI Overlay Guard")]
    [SerializeField] private GameObject[] blockingPanels;

    private Camera mainCam;
    private bool pointerActive;
    private int activeFingerId = -1;
    private Vector2 lastScreenPos;
    private readonly Dictionary<Rigidbody2D, float> cooldowns = new Dictionary<Rigidbody2D, float>();

    private void Awake()
    {
        mainCam = Camera.main;
    }

    private void Update()
    {
        if (IsBlockedByPanel())
        {
            pointerActive = false;
            activeFingerId = -1;
            return;
        }

        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null)
            {
                return;
            }
        }

        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began)
            {
                if (!IsOverUI(t.fingerId))
                {
                    pointerActive = true;
                    activeFingerId = t.fingerId;
                    lastScreenPos = t.position;
                }
                else
                {
                    pointerActive = false;
                }
            }
            else if (pointerActive && t.fingerId == activeFingerId)
            {
                if (t.phase == TouchPhase.Moved)
                {
                    ProcessScreenSwipe(lastScreenPos, t.position);
                    lastScreenPos = t.position;
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    pointerActive = false;
                    activeFingerId = -1;
                }
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            if (!IsOverUI(-1))
            {
                pointerActive = true;
                lastScreenPos = Input.mousePosition;
            }
            else
            {
                pointerActive = false;
            }
        }
        else if (pointerActive && Input.GetMouseButton(0))
        {
            Vector2 cur = Input.mousePosition;
            ProcessScreenSwipe(lastScreenPos, cur);
            lastScreenPos = cur;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            pointerActive = false;
        }
    }

    private void ProcessScreenSwipe(Vector2 prevScreen, Vector2 curScreen)
    {
        if ((curScreen - prevScreen).sqrMagnitude < minSwipeDistancePx * minSwipeDistancePx)
        {
            return;
        }

        float zDist = Mathf.Abs(mainCam.transform.position.z);
        Vector2 prevWorld = mainCam.ScreenToWorldPoint(new Vector3(prevScreen.x, prevScreen.y, zDist));
        Vector2 curWorld = mainCam.ScreenToWorldPoint(new Vector3(curScreen.x, curScreen.y, zDist));
        ApplySwipeWorld(curWorld, curWorld - prevWorld);
    }

    public int ApplySwipeWorld(Vector2 worldPos, Vector2 worldDelta)
    {
        if (worldDelta.sqrMagnitude < 0.0001f)
        {
            return 0;
        }

        float now = Time.unscaledTime;
        float radiusSqr = swipeRadius * swipeRadius;
        Vector2 swipeDir = worldDelta.normalized;
        float deltaMag = Mathf.Clamp(worldDelta.magnitude, 0.25f, 2.0f);

        int affected = 0;
        List<Rigidbody2D> bodies = MenuRainSpawner.ActiveBodies;

        for (int i = bodies.Count - 1; i >= 0; i--)
        {
            Rigidbody2D rb = bodies[i];
            if (rb == null)
            {
                bodies.RemoveAt(i);
                continue;
            }

            if (!rb.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (cooldowns.TryGetValue(rb, out float nextAllowed) && now < nextAllowed)
            {
                continue;
            }

            Vector2 toBody = rb.position - worldPos;
            float distSqr = toBody.sqrMagnitude;
            if (distSqr > radiusSqr)
            {
                continue;
            }

            float falloff = 1f - Mathf.Sqrt(distSqr) / Mathf.Max(0.01f, swipeRadius);
            Vector2 dir = (swipeDir + Vector2.up * upwardLiftBias).normalized;
            Vector2 impulse = dir * Mathf.Min(maxImpulsePerSnack, swipeImpulseStrength * deltaMag * falloff);

            rb.WakeUp();
            rb.AddForce(impulse, ForceMode2D.Impulse);
            float torqueSign = swipeDir.x >= 0f ? -1f : 1f;
            rb.AddTorque(torqueSign * swipeTorqueStrength * deltaMag * falloff, ForceMode2D.Impulse);

            cooldowns[rb] = now + perSnackCooldown;
            affected++;
        }

        return affected;
    }

    private bool IsBlockedByPanel()
    {
        if (blockingPanels == null)
        {
            return false;
        }
        for (int i = 0; i < blockingPanels.Length; i++)
        {
            if (blockingPanels[i] != null && blockingPanels[i].activeInHierarchy)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsOverUI(int fingerId)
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
