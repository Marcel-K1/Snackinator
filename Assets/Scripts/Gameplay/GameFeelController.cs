using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameFeelController : MonoBehaviour
{
    public static GameFeelController Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Transform playerVisual;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private Image screenOverlay;
    [SerializeField] private PauseMenu pauseMenu;

    [Header("Juice Tuning")]
    [SerializeField] private float punchDuration = 0.16f;
    [SerializeField] private float shakeMagnitudeHazard = 0.24f;
    [SerializeField] private float hitstopDuration = 0.025f;

    private Vector3 basePlayerScale = Vector3.one;
    private Color basePlayerColor = Color.white;
    private Camera mainCam;
    private Vector3 baseCamLocalPos;

    private float punchTimer;
    private float shakeTimer;
    private float shakeDuration;
    private float shakeIntensity;
    private float hazardFlashTimer;
    private bool feverActive;
    private Coroutine hitstopRoutine;

    private void Awake()
    {
        Instance = this;
        mainCam = Camera.main;
        if (mainCam != null)
        {
            baseCamLocalPos = mainCam.transform.localPosition;
        }

        if (playerVisual != null)
        {
            basePlayerScale = playerVisual.localScale;
        }
        if (playerSprite != null)
        {
            basePlayerColor = playerSprite.color;
        }
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged += HandleFeverChanged;
        }
    }

    private void Start()
    {
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged -= HandleFeverChanged;
            ComboSystem.Instance.OnFeverChanged += HandleFeverChanged;
        }
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
        if (ComboSystem.Instance != null)
        {
            ComboSystem.Instance.OnFeverChanged -= HandleFeverChanged;
        }
    }

    private void OnDestroy()
    {
        if (mainCam != null)
        {
            mainCam.transform.localPosition = baseCamLocalPos;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandleFeverChanged(bool active, float remaining)
    {
        feverActive = active;
        if (active)
        {
            if (playerVisual != null && CatchSunburstPool.Instance != null)
            {
                CatchSunburstPool.Instance.SpawnAt(playerVisual.position, CatchSunburstPool.Instance.PowerUpColor, 1.45f);
            }
            TriggerHitstop();
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null)
        {
            return;
        }

        Vector3 pos = snack.transform.position;
        CatchSunburstPool rays = CatchSunburstPool.Instance;

        if (snack.IsHazard || snack.ItemType == SnackItemType.ShrinkTrayMalus || snack.ItemType == SnackItemType.SkewTrayMalus)
        {
            punchTimer = punchDuration * 1.25f;
            hazardFlashTimer = 0.28f;
            TriggerShake(0.18f, snack.IsHazard ? shakeMagnitudeHazard : shakeMagnitudeHazard * 0.72f);
            rays?.SpawnAt(pos, rays.HazardColor, 1.05f);
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            return;
        }

        punchTimer = punchDuration;

        if (snack.ItemType == SnackItemType.MagnetPowerUp ||
            snack.ItemType == SnackItemType.TimeBonusPowerUp ||
            snack.ItemType == SnackItemType.FeverPowerUp)
        {
            TriggerHitstop();
            rays?.SpawnAt(pos, rays.PowerUpColor, 1.25f);
        }
        else
        {
            rays?.SpawnAt(pos, rays.RegularColor, 1.0f);
        }
    }

    private void TriggerShake(float duration, float intensity)
    {
        shakeDuration = Mathf.Max(0.05f, duration);
        shakeTimer = shakeDuration;
        shakeIntensity = Mathf.Max(shakeIntensity, intensity);
    }

    private void TriggerHitstop()
    {
        if ((pauseMenu != null && pauseMenu.GameIsPaused) ||
            (BonusTutorialManager.Instance != null && BonusTutorialManager.Instance.IsPanelOpen))
        {
            return;
        }
        if (hitstopRoutine != null)
        {
            StopCoroutine(hitstopRoutine);
        }
        hitstopRoutine = StartCoroutine(HitstopCoroutine());
    }

    private IEnumerator HitstopCoroutine()
    {
        Time.timeScale = 0.15f;
        yield return new WaitForSecondsRealtime(hitstopDuration);
        bool paused = pauseMenu != null && pauseMenu.GameIsPaused;
        bool tutOpen = BonusTutorialManager.Instance != null && BonusTutorialManager.Instance.IsPanelOpen;
        if (!paused && !tutOpen)
        {
            Time.timeScale = 1f;
        }
        hitstopRoutine = null;
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;

        // 1. Squash & Stretch + Live Tray-Length Malus (Width + Tilt)
        PowerUpController puCtrl = PowerUpController.Instance;
        float malusWidth = puCtrl != null ? puCtrl.CurrentTrayWidthMultiplier : 1f;
        float malusTilt = puCtrl != null ? puCtrl.CurrentTrayTiltDeg : 0f;

        if (playerVisual != null)
        {
            float scaleX = 1f;
            float scaleY = 1f;
            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - dt);
                float t = punchTimer / Mathf.Max(0.01f, punchDuration);
                scaleX = Mathf.Lerp(1f, 1.18f, t);
                scaleY = Mathf.Lerp(1f, 0.86f, t);
            }
            if (puCtrl != null && (puCtrl.IsShrinkMalusActive || puCtrl.IsSkewMalusActive))
            {
                float warnPulse = 1f + Mathf.Sin(Time.unscaledTime * 10f) * 0.04f;
                scaleY *= warnPulse;
            }
            float sway = (puCtrl != null && puCtrl.IsSkewMalusActive) ? Mathf.Sin(Time.unscaledTime * 6.5f) * 1.4f : 0f;
            playerVisual.localScale = new Vector3(basePlayerScale.x * scaleX * malusWidth, basePlayerScale.y * scaleY, basePlayerScale.z);
            playerVisual.localEulerAngles = new Vector3(0f, 0f, malusTilt + sway);
        }

        // 2. Tray Tint Feedback (Hazard / Malus / Magnet / Fever)
        if (playerSprite != null)
        {
            if (hazardFlashTimer > 0f)
            {
                playerSprite.color = Color.Lerp(basePlayerColor, new Color(1f, 0.28f, 0.28f), Mathf.Clamp01(hazardFlashTimer / 0.28f));
            }
            else if (puCtrl != null && (puCtrl.IsShrinkMalusActive || puCtrl.IsSkewMalusActive))
            {
                bool skewExpiring = puCtrl.IsSkewMalusActive && !puCtrl.IsShrinkMalusActive && puCtrl.SkewMalusRemaining < 1.0f;
                float freq = skewExpiring ? 18f : 8.5f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * freq);
                Color warnCol = puCtrl.IsShrinkMalusActive
                    ? new Color(1.000f, 0.200f, 0.267f, 1f)  // Signal Red #FF3344
                    : new Color(1.000f, 0.624f, 0.110f, 1f); // Amber-Orange #FF9F1C
                float strength = skewExpiring ? (0.18f + pulse * 0.62f) : (0.38f + pulse * 0.36f);
                playerSprite.color = Color.Lerp(basePlayerColor, warnCol, strength);
            }
            else if (puCtrl != null && puCtrl.IsMagnetActive)
            {
                playerSprite.color = new Color(0.157f, 0.898f, 0.753f, 1f); // Mint #28E5C0
            }
            else if (feverActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                playerSprite.color = Color.Lerp(basePlayerColor, new Color(1.000f, 0.722f, 0.180f), pulse * 0.48f);
            }
            else
            {
                playerSprite.color = basePlayerColor;
            }
        }

        // 3. Camera Shake (hazards only, gentle)
        if (mainCam != null && shakeTimer > 0f)
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - dt);
            float damping = shakeTimer / Mathf.Max(0.01f, shakeDuration);
            Vector2 offset = Random.insideUnitCircle * (shakeIntensity * damping);
            mainCam.transform.localPosition = baseCamLocalPos + new Vector3(offset.x, offset.y, 0f);
            if (shakeTimer <= 0f)
            {
                shakeIntensity = 0f;
                mainCam.transform.localPosition = baseCamLocalPos;
            }
        }

        // 4. Soft Screen Overlay (Hazard flash / warm golden Fever glow)
        if (screenOverlay != null)
        {
            if (hazardFlashTimer > 0f)
            {
                hazardFlashTimer = Mathf.Max(0f, hazardFlashTimer - dt);
                float alpha = Mathf.Clamp01(hazardFlashTimer / 0.28f) * 0.18f;
                screenOverlay.color = new Color(1f, 0.22f, 0.15f, alpha);
            }
            else if (feverActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                screenOverlay.color = new Color(1f, 0.86f, 0.22f, 0.03f + pulse * 0.05f);
            }
            else
            {
                screenOverlay.color = new Color(0f, 0f, 0f, 0f);
            }
        }
    }
}
