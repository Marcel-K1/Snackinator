using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MenuRobotCatcher : MonoBehaviour
{
    /// <summary>
    /// Fires on purely visual menu catches (world pos, visual points).
    /// Listeners MUST NEVER persist this to HighScore, Coins, or PlayerPrefs!
    /// </summary>
    public static event Action<Vector3, int> OnVisualSnackCaught;
    [Header("Robot States & Sprites")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite blinkSprite;
    [SerializeField] private Sprite happySprite;
    [SerializeField] private Sprite missSprite;
    [SerializeField] private Sprite lookUpSprite;

    [Header("Look-Up Anticipation State (Inspector)")]
    [Min(0.1f)] [SerializeField] private float lookUpAfterReactionDuration = 0.90f;
    [SerializeField] private float lookUpHeightThresholdY = 1.35f;
    [SerializeField] private float lookUpScaleLiftY = 1.055f;
    [SerializeField] private float lookUpPosLiftY = 0.12f;

    [Header("Visual Kilojoule Catch Flight (NEVER Persisted!)")]
    [SerializeField] private RectTransform kilojouleTargetRect;
    [SerializeField] private TextMeshProUGUI kilojouleCounterText;
    [SerializeField] private RectTransform bestTargetRect;
    [SerializeField] private RectTransform coinsTargetRect;
    [SerializeField] private RectTransform coinSlotAnchor;
    [SerializeField] private Sprite scoreIcon;
    [SerializeField] private Sprite coinIcon;
    [SerializeField] private Color coinPopupColor = new Color(1.000f, 0.898f, 0.000f, 1f); // Sun Gold #FFE500

    [Header("Partial Catch Demo Pacing")]
    [Range(0.1f, 1f)] [SerializeField] private float catchChance = 0.55f;
    [SerializeField] private float dissolveDuration = 0.26f;

    [Header("Friendly Blinking")]
    [Min(1f)] [SerializeField] private float blinkMinInterval = 2.6f;
    [Min(1.5f)] [SerializeField] private float blinkMaxInterval = 4.8f;
    [Min(0.05f)] [SerializeField] private float blinkDuration = 0.14f;

    [Header("Movement & Idle")]
    [SerializeField] private float baseY = -0.72f;
    [SerializeField] private float minX = -3.4f;
    [SerializeField] private float maxX = 3.4f;
    [SerializeField] private float moveSpeed = 3.6f;
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float walkBobAmplitude = 0.08f;
    [SerializeField] private float walkBobFreq = 7.5f;
    [SerializeField] private float maxTiltDeg = 7.0f;

    [Header("Mouth Catch")]
    [SerializeField] private float mouthOffsetY = 0.56f;
    [SerializeField] private float minAirborneCatchY = -3.4f;
    [SerializeField] private float maxTargetLookaheadY = 9.5f;
    [SerializeField] private float catchRadiusX = 1.05f;
    [SerializeField] private float catchRadiusY = 0.85f;

    [Header("Facial Reactions & Active Arm Cheer")]
    [SerializeField] private float catchReactionDuration = 0.72f;
    [SerializeField] private float missReactionDuration = 1.05f;
    [SerializeField] private float catchPopDuration = 0.28f;
    [SerializeField] private float cheerHopHeight = 0.34f;
    [SerializeField] private float cheerSwayAngle = 9.5f;

    [Header("Visual Juice (No Highscore Change!)")]
    [SerializeField] private Color popupColor = new Color(1.000f, 0.722f, 0.180f, 1f); // Amber #FFB82E

    private Vector3 baseScale = Vector3.one;
    private float velX;
    private float popTimer;
    private float happyTimer;
    private float missTimer;
    private float lookUpTimer;
    private bool wasReacting;
    private float blinkCooldown;
    private float blinkTimer;
    private float idlePhase;
    private float lookUpBlend;
    private float sadBlend;
    private float sadTiltDir = 1f;
    private float curiousLookUpCooldown = 3.2f;
    private readonly Dictionary<MenuFallingSnack, (int dropId, bool shouldCatch)> dropCatchDecisions = new Dictionary<MenuFallingSnack, (int, bool)>();

    public RectTransform CoinSlotAnchor => coinSlotAnchor;
    public int VisualCatchCount { get; private set; }
    public int DemoKilojoules { get; private set; }
    public string CurrentExpression { get; private set; } = "Idle";

    public void TriggerLookUp(float duration = -1f)
    {
        lookUpTimer = duration > 0f ? duration : lookUpAfterReactionDuration;
        happyTimer = 0f;
        missTimer = 0f;
        ApplySpriteState("LookUp", lookUpSprite != null ? lookUpSprite : idleSprite);
    }

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        baseScale = transform.localScale;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, baseY, p.z);

        ApplySpriteState("Idle", idleSprite);
        blinkCooldown = UnityEngine.Random.Range(blinkMinInterval, Mathf.Max(blinkMinInterval, blinkMaxInterval));
    }

    private void Start()
    {
        RefreshSkin();
        RefreshKilojouleText();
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
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        RefreshKilojouleText();
    }

    private void OnDisable()
    {
        MenuFallingSnack.OnSnackMissedGround -= HandleSnackMissedGround;
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        RefreshKilojouleText();
    }

    private void RefreshKilojouleText()
    {
        if (kilojouleCounterText != null)
        {
            kilojouleCounterText.text = LocalizationManager.Format("lbl_menu_kj_fmt", DemoKilojoules);
        }
    }

    public void AddDemoKilojoules(int kj)
    {
        DemoKilojoules = Mathf.Max(0, DemoKilojoules + kj);
        RefreshKilojouleText();
    }

    private bool ShouldCatchSnack(MenuFallingSnack snack)
    {
        if (snack == null) return false;
        if (dropCatchDecisions.TryGetValue(snack, out var decision) && decision.dropId == snack.DropId)
        {
            return decision.shouldCatch;
        }
        if (dropCatchDecisions.Count > 64)
        {
            dropCatchDecisions.Clear();
        }
        bool pick = UnityEngine.Random.value <= catchChance;
        dropCatchDecisions[snack] = (snack.DropId, pick);
        return pick;
    }

    private void HandleSnackMissedGround(MenuFallingSnack snack)
    {
        if (happyTimer > 0.05f)
        {
            return;
        }
        missTimer = missReactionDuration;
        sadTiltDir = -sadTiltDir;
    }

    private void Update()
    {
        if (MenuBackgroundPause.IsPaused) return;

        float dt = Time.deltaTime;
        idlePhase += dt;

        bool reactingNow = happyTimer > 0f || missTimer > 0f;
        if (happyTimer > 0f) happyTimer = Mathf.Max(0f, happyTimer - dt);
        if (missTimer > 0f) missTimer = Mathf.Max(0f, missTimer - dt);
        if (lookUpTimer > 0f) lookUpTimer = Mathf.Max(0f, lookUpTimer - dt);
        if (popTimer > 0f) popTimer = Mathf.Max(0f, popTimer - dt);

        // Transition right after Happy/Miss reaction into an unmistakable Look-Up anticipation pose!
        if (wasReacting && happyTimer <= 0f && missTimer <= 0f)
        {
            lookUpTimer = lookUpAfterReactionDuration;
        }
        wasReacting = reactingNow;

        MenuFallingSnack target = FindBestAirborneSnack();
        bool incomingHigh = target != null && target.transform.position.y > transform.position.y + lookUpHeightThresholdY;

        if (target == null && happyTimer <= 0f && missTimer <= 0f && lookUpTimer <= 0f)
        {
            curiousLookUpCooldown -= dt;
            if (curiousLookUpCooldown <= 0f)
            {
                lookUpTimer = 0.75f;
                curiousLookUpCooldown = UnityEngine.Random.Range(3.8f, 6.2f);
            }
        }

        bool isSad = missTimer > 0f && happyTimer <= 0f;
        bool isLookingUp = !isSad && happyTimer <= 0f && (lookUpTimer > 0f || incomingHigh);

        float blendStep = Mathf.Clamp01(dt * 8.0f);
        lookUpBlend = Mathf.Lerp(lookUpBlend, isLookingUp ? 1f : 0f, blendStep);
        sadBlend = Mathf.Lerp(sadBlend, isSad ? 1f : 0f, blendStep);

        float desiredX = target != null
            ? Mathf.Clamp(target.transform.position.x, minX, maxX)
            : Mathf.Sin(idlePhase * 0.8f) * 1.15f;

        float newX = Mathf.SmoothDamp(transform.position.x, desiredX, ref velX, smoothTime, moveSpeed, dt);
        float moveFactor = Mathf.Clamp01(Mathf.Abs(velX) / Mathf.Max(0.1f, moveSpeed));
        float bobY = Mathf.Sin(idlePhase * walkBobFreq) * walkBobAmplitude * moveFactor + Mathf.Sin(idlePhase * 2.0f) * 0.035f;
        bobY += lookUpPosLiftY * lookUpBlend;
        bobY -= 0.13f * sadBlend;

        float cheerNorm = happyTimer > 0f ? 1f - Mathf.Clamp01(happyTimer / Mathf.Max(0.05f, catchReactionDuration)) : 0f;
        float cheerHop = happyTimer > 0f ? Mathf.Sin(cheerNorm * Mathf.PI) * cheerHopHeight : 0f;
        bobY += cheerHop;

        transform.position = new Vector3(newX, baseY + bobY, transform.position.z);

        float tilt = Mathf.Clamp(-velX * 1.85f, -maxTiltDeg, maxTiltDeg);
        if (target != null && lookUpBlend > 0.05f)
        {
            float leanTowardSnack = Mathf.Clamp(-(target.transform.position.x - transform.position.x) * 2.2f, -5.5f, 5.5f);
            tilt += leanTowardSnack * lookUpBlend;
        }
        if (happyTimer > 0f)
        {
            // Energetic arm-raising celebration sway
            tilt += Mathf.Sin(cheerNorm * Mathf.PI * 3.0f) * cheerSwayAngle;
        }
        if (sadBlend > 0.01f)
        {
            // Cute gentle sigh-droop head tilt instead of harsh jitter
            tilt += (sadTiltDir * 8.5f + Mathf.Sin(idlePhase * 5.2f) * 1.8f) * sadBlend;
        }
        transform.rotation = Quaternion.Euler(0f, 0f, tilt);

        float popSx = Mathf.Lerp(1f, 0.965f, lookUpBlend) * Mathf.Lerp(1f, 1.05f, sadBlend);
        float popSy = Mathf.Lerp(1f, lookUpScaleLiftY, lookUpBlend) * Mathf.Lerp(1f, 0.92f, sadBlend);
        if (happyTimer > 0f)
        {
            float cheerStretch = Mathf.Sin(cheerNorm * Mathf.PI) * 0.07f;
            popSx *= 1f - cheerStretch * 0.45f;
            popSy *= 1f + cheerStretch;
        }
        if (popTimer > 0f)
        {
            float t = popTimer / Mathf.Max(0.01f, catchPopDuration);
            popSx *= Mathf.Lerp(1f, 1.12f, t);
            popSy *= Mathf.Lerp(1f, 0.90f, t);
        }

        transform.localScale = new Vector3(baseScale.x * popSx, baseScale.y * popSy, baseScale.z);

        if (happyTimer > 0f)
        {
            ApplySpriteState("Happy", happySprite != null ? happySprite : idleSprite);
        }
        else if (missTimer > 0f)
        {
            ApplySpriteState("Miss", missSprite != null ? missSprite : idleSprite);
        }
        else if (isLookingUp && lookUpSprite != null)
        {
            ApplySpriteState("LookUp", lookUpSprite);
        }
        else if (blinkTimer > 0f)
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
                blinkCooldown = UnityEngine.Random.Range(blinkMinInterval, Mathf.Max(blinkMinInterval, blinkMaxInterval));
                ApplySpriteState("Idle", blinkSprite);
            }
            else
            {
                ApplySpriteState("Idle", idleSprite);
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
            if (s == null || !s.gameObject.activeInHierarchy || s.HasTouchedGround || s.IsDissolving)
            {
                continue;
            }
            if (!ShouldCatchSnack(s))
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
        Vector2 mouthCenter = new Vector2(transform.position.x, transform.position.y + mouthOffsetY);
        var snacks = MenuRainSpawner.ActiveSnacks;

        for (int i = snacks.Count - 1; i >= 0; i--)
        {
            MenuFallingSnack s = snacks[i];
            if (s == null || !s.gameObject.activeInHierarchy || s.HasTouchedGround || s.IsDissolving)
            {
                continue;
            }
            if (!ShouldCatchSnack(s))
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
            }
        }
    }

    public void PerformVisualCatch(MenuFallingSnack snack)
    {
        if (snack == null || snack.HasTouchedGround || snack.IsDissolving)
        {
            return;
        }

        Vector3 fxPos = snack.transform.position;
        int kj = Mathf.Max(1, snack.VisualPoints);
        snack.StartDissolveAndRecycle(dissolveDuration);
        RegisterVisualCatch(fxPos, kj);
    }

    public void RegisterVisualCatch(Vector3 fxPos, int pts)
    {
        VisualCatchCount++;
        missTimer = 0f;
        happyTimer = catchReactionDuration;
        popTimer = catchPopDuration;

        // ONLY catch animation in MainMenu: dissolved snack flies as pure KJ into KILOJOULE: top-right!
        // Purely visual feedback — NEVER touches HighScore, ScoreData, Coins, or PlayerPrefs!
        RectTransform target = kilojouleTargetRect != null ? kilojouleTargetRect : coinsTargetRect;
        if (FlyingDeltaPool.Instance != null && target != null)
        {
            FlyingDeltaPool.Instance.SpawnWorldToTarget(
                fxPos,
                null,
                $"+{pts} KJ",
                SnackinatorTheme.SunGold,
                target,
                1.04f,
                () => AddDemoKilojoules(pts));
        }
        else
        {
            AddDemoKilojoules(pts);
        }

        OnVisualSnackCaught?.Invoke(fxPos, pts);
        ApplySpriteState("Happy", happySprite != null ? happySprite : idleSprite);
    }
}
