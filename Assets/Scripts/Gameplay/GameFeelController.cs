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

        if (snack.IsHazard)
        {
            punchTimer = punchDuration * 1.25f;
            hazardFlashTimer = 0.28f;
            TriggerShake(0.18f, shakeMagnitudeHazard);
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

        // 1. Subtle Squash & Stretch on catcher tray
        if (playerVisual != null)
        {
            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - dt);
                float t = punchTimer / Mathf.Max(0.01f, punchDuration);
                float scaleX = Mathf.Lerp(1f, 1.18f, t);
                float scaleY = Mathf.Lerp(1f, 0.86f, t);
                playerVisual.localScale = new Vector3(basePlayerScale.x * scaleX, basePlayerScale.y * scaleY, basePlayerScale.z);
            }
            else
            {
                playerVisual.localScale = basePlayerScale;
            }
        }

        // 2. Soft Tray Tint Feedback (Hazard / Magnet / Fever)
        if (playerSprite != null)
        {
            if (hazardFlashTimer > 0f)
            {
                playerSprite.color = Color.Lerp(basePlayerColor, new Color(1f, 0.38f, 0.35f), Mathf.Clamp01(hazardFlashTimer / 0.28f));
            }
            else if (PowerUpController.Instance != null && PowerUpController.Instance.IsMagnetActive)
            {
                playerSprite.color = new Color(0.494f, 0.910f, 0.875f, 1f); // #7EE8DF
            }
            else if (feverActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                playerSprite.color = Color.Lerp(basePlayerColor, new Color(0.961f, 0.651f, 0.137f), pulse * 0.45f); // #F5A623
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
