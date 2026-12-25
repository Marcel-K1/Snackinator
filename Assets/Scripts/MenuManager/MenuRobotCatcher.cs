using UnityEngine;
using UnityEngine.EventSystems;

public class MenuRobotCatcher : MonoBehaviour
{
    [Header("Robot States & Sprites")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite blinkSprite;
    [SerializeField] private Sprite happySprite;
    [SerializeField] private Sprite missSprite;
    [SerializeField] private Sprite sleepSprite;

    [Header("Friendly Blinking")]
    [Min(1f)] [SerializeField] private float blinkMinInterval = 2.6f;
    [Min(1.5f)] [SerializeField] private float blinkMaxInterval = 4.8f;
    [Min(0.05f)] [SerializeField] private float blinkDuration = 0.14f;

    [Header("Movement & Idle")]
    [SerializeField] private float baseY = -1.65f;
    [SerializeField] private float minX = -3.4f;
    [SerializeField] private float maxX = 3.4f;
    [SerializeField] private float moveSpeed = 3.6f;
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float walkBobAmplitude = 0.08f;
    [SerializeField] private float walkBobFreq = 7.5f;
    [SerializeField] private float maxTiltDeg = 7.0f;

    [Header("Mouth Catch & Slow Chubbiness Cycle")]
    [SerializeField] private float mouthOffsetY = 0.56f;
    [SerializeField] private float minAirborneCatchY = -3.4f;
    [SerializeField] private float maxTargetLookaheadY = 9.5f;
    [SerializeField] private float catchRadiusX = 1.05f;
    [SerializeField] private float catchRadiusY = 0.85f;
    [Min(1)] [SerializeField] private int catchesToSleep = 10;
    [SerializeField] private float chubbyScaleXPerCatch = 0.056f;
    [SerializeField] private float chubbyScaleYPerCatch = 0.013f;
    [SerializeField] private float chubbyGrowLerpSpeed = 2.6f;
    [SerializeField] private float sittingOffsetY = -0.82f;

    [Header("Sleep, Slim-Down & Auto-Wake Cycle")]
    [Min(1f)] [SerializeField] private float minSleepDuration = 4.5f;
    [Min(2f)] [SerializeField] private float maxSleepDuration = 13.5f;

    [Header("Facial Reactions")]
    [SerializeField] private float catchReactionDuration = 0.50f;
    [SerializeField] private float missReactionDuration = 0.65f;
    [SerializeField] private float catchPopDuration = 0.22f;

    [Header("Click / Tap Reset")]
    [SerializeField] private float resetClickMaxDragPx = 18f;
    [SerializeField] private float clickHitPadding = 0.45f;
    [SerializeField] private GameObject[] blockingPanels;

    [Header("Visual Juice (No Highscore Change!)")]
    [SerializeField] private Color popupColor = new Color(0.961f, 0.651f, 0.137f, 1f);      // #F5A623
    [SerializeField] private Color resetPopupColor = new Color(0.180f, 0.769f, 0.714f, 1f); // #2EC4B6

    private Vector3 baseScale = Vector3.one;
    private float velX;
    private float popTimer;
    private float happyTimer;
    private float missTimer;
    private float blinkCooldown;
    private float blinkTimer;
    private float idlePhase;
    private float currentChubbyFactor;
    private float currentSitBlend;

    private float sleepElapsed;
    private float activeSleepDuration;
    private float chubbyAtSleepStart;

    private Camera mainCam;
    private Collider2D hitCollider;
    private bool pointerDownOnScreen;
    private int activeFingerId = -1;
    private Vector2 pointerDownScreenPos;

    public int CurrentCatches { get; private set; }
    public int CatchesToSleep => catchesToSleep;
    public bool IsSleeping { get; private set; }
    public int VisualCatchCount { get; private set; }
    public string CurrentExpression { get; private set; } = "Idle";
    public float CurrentChubbyFactor => currentChubbyFactor;
    public float SleepProgress => IsSleeping ? Mathf.Clamp01(sleepElapsed / Mathf.Max(0.5f, activeSleepDuration)) : 0f;
    public float ActiveSleepDuration => activeSleepDuration;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        hitCollider = GetComponent<Collider2D>();
        mainCam = Camera.main;

        baseScale = transform.localScale;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, baseY, p.z);

        ApplySpriteState("Idle", idleSprite);
        blinkCooldown = Random.Range(blinkMinInterval, Mathf.Max(blinkMinInterval, blinkMaxInterval));
    }

    private void Start()
    {
        RefreshSkin();
    }

    public void RefreshSkin()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = ProgressionManager.GetSelectedSkin().color;
        }
    }

    private void OnEnable()
    {
        MenuFallingSnack.OnSnackMissedGround += HandleSnackMissedGround;
    }

    private void OnDisable()
    {
        MenuFallingSnack.OnSnackMissedGround -= HandleSnackMissedGround;
    }

    private void HandleSnackMissedGround(MenuFallingSnack snack)
    {
        if (IsSleeping || happyTimer > 0.05f)
        {
            return;
        }
        missTimer = missReactionDuration;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        idlePhase += dt;

        HandleResetClickInput();

        if (happyTimer > 0f)
        {
            happyTimer = Mathf.Max(0f, happyTimer - dt);
        }
        if (missTimer > 0f)
        {
            missTimer = Mathf.Max(0f, missTimer - dt);
        }
        if (popTimer > 0f)
        {
            popTimer = Mathf.Max(0f, popTimer - dt);
        }

        float targetSit = IsSleeping ? 1f : 0f;
        currentSitBlend = Mathf.Lerp(currentSitBlend, targetSit, Mathf.Clamp01(dt * 4.5f));

        if (IsSleeping)
        {
            // Gradually slim back down while sleeping, then wake up automatically after random rest
            sleepElapsed += dt;
            float sleepProgress = Mathf.Clamp01(sleepElapsed / Mathf.Max(0.5f, activeSleepDuration));
            currentChubbyFactor = Mathf.Lerp(chubbyAtSleepStart, 0f, Mathf.SmoothStep(0f, 1f, sleepProgress));

            float chubbySleepX = 1f + currentChubbyFactor * chubbyScaleXPerCatch;
            float chubbySleepY = 1f + currentChubbyFactor * chubbyScaleYPerCatch;

            velX = 0f;
            float sleepBreathX = 1f + Mathf.Sin(idlePhase * 1.9f) * 0.028f;
            float sleepBreathY = 1f - Mathf.Sin(idlePhase * 1.9f) * 0.024f;
            float sitY = baseY + sittingOffsetY * currentSitBlend + Mathf.Sin(idlePhase * 1.9f) * 0.03f;

            transform.position = new Vector3(transform.position.x, sitY, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(idlePhase * 0.9f) * 2.2f);
            transform.localScale = new Vector3(
                baseScale.x * chubbySleepX * sleepBreathX,
                baseScale.y * chubbySleepY * sleepBreathY,
                baseScale.z);

            ApplySpriteState("Sleep", sleepSprite != null ? sleepSprite : idleSprite);

            if (sleepElapsed >= activeSleepDuration)
            {
                WakeUpAutomatically();
            }
            return;
        }

        // Gradually grow chubby with each catch while awake
        currentChubbyFactor = Mathf.Lerp(currentChubbyFactor, CurrentCatches, Mathf.Clamp01(dt * chubbyGrowLerpSpeed));
        float chubbyX = 1f + currentChubbyFactor * chubbyScaleXPerCatch;
        float chubbyY = 1f + currentChubbyFactor * chubbyScaleYPerCatch;

        // Active mouth-catching chase
        MenuFallingSnack target = FindBestAirborneSnack();
        float desiredX = target != null
            ? Mathf.Clamp(target.transform.position.x, minX, maxX)
            : Mathf.Sin(idlePhase * 0.8f) * 1.0f;

        float newX = Mathf.SmoothDamp(transform.position.x, desiredX, ref velX, smoothTime, moveSpeed, dt);
        float moveFactor = Mathf.Clamp01(Mathf.Abs(velX) / Mathf.Max(0.1f, moveSpeed));
        float bobY = Mathf.Sin(idlePhase * walkBobFreq) * walkBobAmplitude * moveFactor + Mathf.Sin(idlePhase * 2.0f) * 0.035f;
        float posY = baseY + sittingOffsetY * currentSitBlend + bobY;

        transform.position = new Vector3(newX, posY, transform.position.z);

        float tilt = Mathf.Clamp(-velX * 1.85f, -maxTiltDeg, maxTiltDeg);
        if (missTimer > 0f)
        {
            tilt += Mathf.Sin(idlePhase * 28f) * 4.2f * (missTimer / Mathf.Max(0.05f, missReactionDuration));
        }
        transform.rotation = Quaternion.Euler(0f, 0f, tilt);

        float popSx = 1f;
        float popSy = 1f;
        if (popTimer > 0f)
        {
            float t = popTimer / Mathf.Max(0.01f, catchPopDuration);
            popSx = Mathf.Lerp(1f, 1.13f, t);
            popSy = Mathf.Lerp(1f, 0.90f, t);
        }

        transform.localScale = new Vector3(
            baseScale.x * chubbyX * popSx,
            baseScale.y * chubbyY * popSy,
            baseScale.z);

        if (happyTimer > 0f)
        {
            ApplySpriteState("Happy", happySprite != null ? happySprite : idleSprite);
        }
        else if (missTimer > 0f)
        {
            ApplySpriteState("Miss", missSprite != null ? missSprite : idleSprite);
        }
        else
        {
            if (blinkTimer > 0f)
            {
                blinkTimer = Mathf.Max(0f, blinkTimer - dt);
                ApplySpriteState("Idle", blinkSprite != null ? blinkSprite : idleSprite);
            }
            else
            {
                blinkCooldown -= dt;
                if (blinkCooldown <= 0f && blinkSprite != null)
                {
                    blinkTimer = blinkDuration;
                    blinkCooldown = Random.Range(blinkMinInterval, Mathf.Max(blinkMinInterval, blinkMaxInterval));
                    ApplySpriteState("Idle", blinkSprite);
                }
                else
                {
                    ApplySpriteState("Idle", idleSprite);
                }
            }
        }

        CheckMouthCatches();
    }

    private void ApplySpriteState(string stateName, Sprite spr)
    {
        CurrentExpression = stateName;
        if (spriteRenderer != null && spr != null && spriteRenderer.sprite != spr)
        {
            spriteRenderer.sprite = spr;
        }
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

    private void CheckMouthCatches()
    {
        float scaledMouthY = mouthOffsetY * (1f + currentChubbyFactor * chubbyScaleYPerCatch);
        Vector2 mouthCenter = new Vector2(transform.position.x, transform.position.y + scaledMouthY);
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

            if (Mathf.Abs(pos.x - mouthCenter.x) <= catchRadiusX &&
                Mathf.Abs(pos.y - mouthCenter.y) <= catchRadiusY)
            {
                PerformVisualCatch(s);
                if (IsSleeping)
                {
                    break;
                }
            }
        }
    }

    public void PerformVisualCatch(MenuFallingSnack snack)
    {
        if (snack == null || snack.HasTouchedGround || IsSleeping)
        {
            return;
        }

        Vector3 fxPos = snack.transform.position;
        int pts = snack.VisualPoints;
        snack.MarkCaughtAndRecycle();

        RegisterVisualCatch(fxPos, pts);
    }

    public void RegisterVisualCatch(Vector3 fxPos, int pts)
    {
        if (IsSleeping)
        {
            return;
        }

        VisualCatchCount++;
        CurrentCatches++;
        missTimer = 0f;
        happyTimer = catchReactionDuration;
        popTimer = catchPopDuration;

        // Purely visual feedback — NEVER touches HighScore, ScoreData, or PlayerPrefs!
        FloatingTextPool.Instance?.SpawnAtWorld(fxPos, $"+{pts}", popupColor, 1.08f);
        if (CatchSunburstPool.Instance != null)
        {
            CatchSunburstPool.Instance.SpawnAt(fxPos, CatchSunburstPool.Instance.RegularColor, 0.92f);
        }

        if (CurrentCatches >= catchesToSleep)
        {
            EnterSleep();
        }
        else
        {
            ApplySpriteState("Happy", happySprite != null ? happySprite : idleSprite);
        }
    }

    private void EnterSleep()
    {
        IsSleeping = true;
        sleepElapsed = 0f;
        activeSleepDuration = Random.Range(minSleepDuration, Mathf.Max(minSleepDuration, maxSleepDuration));
        chubbyAtSleepStart = Mathf.Max(currentChubbyFactor, catchesToSleep * 0.85f);
        happyTimer = 0f;
        missTimer = 0f;
        ApplySpriteState("Sleep", sleepSprite != null ? sleepSprite : idleSprite);
    }

    private void WakeUpAutomatically()
    {
        CurrentCatches = 0;
        IsSleeping = false;
        sleepElapsed = 0f;
        currentChubbyFactor = 0f;
        missTimer = 0f;
        happyTimer = 0.48f;
        popTimer = catchPopDuration;
        ApplySpriteState("Happy", happySprite != null ? happySprite : idleSprite);

        Vector3 fxPos = transform.position + Vector3.up * (mouthOffsetY + 0.65f);
        FloatingTextPool.Instance?.SpawnAtWorld(fxPos, "WACH!", resetPopupColor, 1.05f);
        if (CatchSunburstPool.Instance != null)
        {
            CatchSunburstPool.Instance.SpawnAt(fxPos, resetPopupColor, 0.95f);
        }
    }

    public void ResetRobotCycle()
    {
        CurrentCatches = 0;
        IsSleeping = false;
        sleepElapsed = 0f;
        currentChubbyFactor = 0f;
        missTimer = 0f;
        happyTimer = 0.42f;
        popTimer = catchPopDuration;
        ApplySpriteState("Happy", happySprite != null ? happySprite : idleSprite);

        Vector3 fxPos = transform.position + Vector3.up * (mouthOffsetY + 0.6f);
        FloatingTextPool.Instance?.SpawnAtWorld(fxPos, "FIT!", resetPopupColor, 1.15f);
        if (CatchSunburstPool.Instance != null)
        {
            CatchSunburstPool.Instance.SpawnAt(fxPos, resetPopupColor, 1.05f);
        }
    }

    public void AdvanceSleepForTest(float seconds)
    {
        if (!IsSleeping)
        {
            return;
        }
        sleepElapsed += seconds;
    }

    private void HandleResetClickInput()
    {
        if (IsBlockedByPanel())
        {
            pointerDownOnScreen = false;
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
                    pointerDownOnScreen = true;
                    activeFingerId = t.fingerId;
                    pointerDownScreenPos = t.position;
                }
            }
            else if (pointerDownOnScreen && t.fingerId == activeFingerId && t.phase == TouchPhase.Ended)
            {
                if ((t.position - pointerDownScreenPos).sqrMagnitude <= resetClickMaxDragPx * resetClickMaxDragPx)
                {
                    TryResetAtScreenPoint(t.position);
                }
                pointerDownOnScreen = false;
                activeFingerId = -1;
            }
            else if (t.phase == TouchPhase.Canceled)
            {
                pointerDownOnScreen = false;
                activeFingerId = -1;
            }
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (!IsOverUI(-1))
            {
                pointerDownOnScreen = true;
                pointerDownScreenPos = Input.mousePosition;
            }
            else
            {
                pointerDownOnScreen = false;
            }
        }
        else if (pointerDownOnScreen && Input.GetMouseButtonUp(0))
        {
            Vector2 upPos = Input.mousePosition;
            if ((upPos - pointerDownScreenPos).sqrMagnitude <= resetClickMaxDragPx * resetClickMaxDragPx)
            {
                TryResetAtScreenPoint(upPos);
            }
            pointerDownOnScreen = false;
        }
    }

    private bool TryResetAtScreenPoint(Vector2 screenPos)
    {
        float zDist = Mathf.Abs(mainCam.transform.position.z);
        Vector2 worldPt = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, zDist));

        if (hitCollider != null)
        {
            Bounds b = hitCollider.bounds;
            b.Expand(clickHitPadding);
            if (b.Contains(new Vector3(worldPt.x, worldPt.y, b.center.z)))
            {
                ResetRobotCycle();
                return true;
            }
        }
        else if (spriteRenderer != null)
        {
            Bounds b = spriteRenderer.bounds;
            b.Expand(clickHitPadding);
            if (b.Contains(new Vector3(worldPt.x, worldPt.y, b.center.z)))
            {
                ResetRobotCycle();
                return true;
            }
        }

        return false;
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
