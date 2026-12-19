using UnityEngine;

public class MenuRobotCatcher : MonoBehaviour
{
    [Header("Movement & Idle")]
    [SerializeField] private float baseY = -1.6f;
    [SerializeField] private float minX = -3.4f;
    [SerializeField] private float maxX = 3.4f;
    [SerializeField] private float moveSpeed = 3.8f;
    [SerializeField] private float smoothTime = 0.22f;
    [SerializeField] private float walkBobAmplitude = 0.08f;
    [SerializeField] private float walkBobFreq = 7.5f;
    [SerializeField] private float maxTiltDeg = 6.5f;

    [Header("Airborne-Only Catch Detection")]
    [SerializeField] private float trayOffsetY = -0.35f;
    [SerializeField] private float minAirborneCatchY = -3.4f;
    [SerializeField] private float maxTargetLookaheadY = 9.0f;
    [SerializeField] private float catchRadiusX = 1.25f;
    [SerializeField] private float catchRadiusY = 0.90f;

    [Header("Visual Juice (No Highscore Change!)")]
    [SerializeField] private float catchPopDuration = 0.20f;
    [SerializeField] private Color popupColor = new Color(1f, 0.88f, 0.24f, 1f);

    private Vector3 baseScale = Vector3.one;
    private float velX;
    private float popTimer;
    private float idlePhase;

    public int VisualCatchCount { get; private set; }

    private void Awake()
    {
        baseScale = transform.localScale;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, baseY, p.z);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        idlePhase += dt;

        MenuFallingSnack target = FindBestAirborneSnack();
        float desiredX = target != null
            ? Mathf.Clamp(target.transform.position.x, minX, maxX)
            : Mathf.Sin(idlePhase * 0.7f) * 0.9f;

        float newX = Mathf.SmoothDamp(transform.position.x, desiredX, ref velX, smoothTime, moveSpeed, dt);
        float moveFactor = Mathf.Clamp01(Mathf.Abs(velX) / Mathf.Max(0.1f, moveSpeed));
        float bobY = Mathf.Sin(idlePhase * walkBobFreq) * walkBobAmplitude * moveFactor + Mathf.Sin(idlePhase * 1.8f) * 0.03f;

        transform.position = new Vector3(newX, baseY + bobY, transform.position.z);

        float tilt = Mathf.Clamp(-velX * 1.6f, -maxTiltDeg, maxTiltDeg);
        transform.rotation = Quaternion.Euler(0f, 0f, tilt);

        if (popTimer > 0f)
        {
            popTimer = Mathf.Max(0f, popTimer - dt);
            float t = popTimer / Mathf.Max(0.01f, catchPopDuration);
            float sx = Mathf.Lerp(1f, 1.14f, t);
            float sy = Mathf.Lerp(1f, 0.90f, t);
            transform.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z);
        }
        else
        {
            transform.localScale = baseScale;
        }

        CheckAirborneCatches();
    }

    private MenuFallingSnack FindBestAirborneSnack()
    {
        MenuFallingSnack best = null;
        float lowestY = float.MaxValue;
        var snacks = MenuRainSpawner.ActiveSnacks;

        for (int i = 0; i < snacks.Count; i++)
        {
            MenuFallingSnack s = snacks[i];
            if (s == null || !s.gameObject.activeInHierarchy || s.HasTouchedGround)
            {
                continue;
            }

            float sy = s.transform.position.y;
            if (sy < minAirborneCatchY || sy > maxTargetLookaheadY)
            {
                continue;
            }

            if (sy < lowestY)
            {
                lowestY = sy;
                best = s;
            }
        }

        return best;
    }

    private void CheckAirborneCatches()
    {
        Vector2 trayCenter = new Vector2(transform.position.x, transform.position.y + trayOffsetY);
        var snacks = MenuRainSpawner.ActiveSnacks;

        for (int i = snacks.Count - 1; i >= 0; i--)
        {
            MenuFallingSnack s = snacks[i];
            if (s == null || !s.gameObject.activeInHierarchy || s.HasTouchedGround)
            {
                continue;
            }

            Vector2 pos = s.transform.position;
            if (pos.y < minAirborneCatchY)
            {
                continue;
            }

            if (Mathf.Abs(pos.x - trayCenter.x) <= catchRadiusX &&
                Mathf.Abs(pos.y - trayCenter.y) <= catchRadiusY)
            {
                PerformVisualCatch(s);
            }
        }
    }

    public void PerformVisualCatch(MenuFallingSnack snack)
    {
        if (snack == null || snack.HasTouchedGround)
        {
            return;
        }

        Vector3 fxPos = snack.transform.position;
        int pts = snack.VisualPoints;
        snack.MarkCaughtAndRecycle();

        VisualCatchCount++;
        popTimer = catchPopDuration;

        // Purely visual feedback — NEVER touches HighScore, ScoreData, or PlayerPrefs!
        FloatingTextPool.Instance?.SpawnAtWorld(fxPos, $"+{pts}", popupColor, 1.05f);
        if (CatchSunburstPool.Instance != null)
        {
            CatchSunburstPool.Instance.SpawnAt(fxPos, CatchSunburstPool.Instance.RegularColor, 0.9f);
        }
    }
}
