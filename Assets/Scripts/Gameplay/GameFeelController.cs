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
    [SerializeField] private float shakeMagnitudeCatch = 0.12f;
    [SerializeField] private float shakeMagnitudeHazard = 0.38f;
    [SerializeField] private float hitstopDuration = 0.03f;

    private Vector3 basePlayerScale = Vector3.one;
    private Color basePlayerColor = new Color(1f, 0.83f, 0.23f, 1f);
    private Camera mainCam;
    private Vector3 baseCamLocalPos;
    private ParticleSystem catchParticles;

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

        CreateCatchParticles();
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

    private void CreateCatchParticles()
    {
        var go = new GameObject("CatchParticles");
        go.transform.SetParent(transform, false);
        catchParticles = go.AddComponent<ParticleSystem>();
        catchParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = catchParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.45f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 96;

        var emission = catchParticles.emission;
        emission.enabled = false;

        var shape = catchParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.4f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = 8;
        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            renderer.material = new Material(spriteShader);
        }
    }

    private void HandleFeverChanged(bool active, float remaining)
    {
        feverActive = active;
        if (active)
        {
            TriggerShake(0.22f, 0.25f);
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

        if (snack.IsHazard)
        {
            punchTimer = punchDuration * 1.4f;
            hazardFlashTimer = 0.35f;
            TriggerShake(0.24f, shakeMagnitudeHazard);
            EmitBurst(pos, new Color(0.95f, 0.2f, 0.2f), 16);
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            return;
        }

        punchTimer = punchDuration;

        if (snack.ItemType == SnackItemType.MagnetPowerUp)
        {
            TriggerShake(0.12f, 0.18f);
            TriggerHitstop();
            EmitBurst(pos, new Color(0.2f, 0.95f, 1f), 16);
        }
        else if (snack.ItemType == SnackItemType.TimeBonusPowerUp || snack.ItemType == SnackItemType.FeverPowerUp)
        {
            TriggerShake(0.14f, 0.2f);
            TriggerHitstop();
            EmitBurst(pos, new Color(1f, 0.92f, 0.25f), 16);
        }
        else
        {
            int combo = ComboSystem.Instance != null ? ComboSystem.Instance.CurrentCombo : 1;
            if (combo >= 5)
            {
                TriggerShake(0.08f, shakeMagnitudeCatch);
            }
            EmitBurst(pos, new Color(1f, 0.85f, 0.3f), 10);
        }
    }

    private void EmitBurst(Vector3 worldPos, Color color, int count)
    {
        if (catchParticles == null)
        {
            return;
        }
        catchParticles.transform.position = worldPos;
        var emitParams = new ParticleSystem.EmitParams
        {
            startColor = color,
            applyShapeToPosition = true
        };
        catchParticles.Emit(emitParams, count);
    }

    private void TriggerShake(float duration, float intensity)
    {
        shakeDuration = Mathf.Max(0.05f, duration);
        shakeTimer = shakeDuration;
        shakeIntensity = Mathf.Max(shakeIntensity, intensity);
    }

    private void TriggerHitstop()
    {
        if (pauseMenu != null && pauseMenu.GameIsPaused)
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
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(hitstopDuration);
        if (pauseMenu == null || !pauseMenu.GameIsPaused)
        {
            Time.timeScale = 1f;
        }
        hitstopRoutine = null;
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;

        // 1. Squash & Stretch on Player
        if (playerVisual != null)
        {
            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - dt);
                float t = punchTimer / Mathf.Max(0.01f, punchDuration);
                float scaleX = Mathf.Lerp(1f, 1.24f, t);
                float scaleY = Mathf.Lerp(1f, 0.80f, t);
                playerVisual.localScale = new Vector3(basePlayerScale.x * scaleX, basePlayerScale.y * scaleY, basePlayerScale.z);
            }
            else
            {
                playerVisual.localScale = basePlayerScale;
            }
        }

        // 2. Player Color Feedback (Hazard red flash / Magnet cyan / Fever pulse)
        if (playerSprite != null)
        {
            if (hazardFlashTimer > 0f)
            {
                playerSprite.color = Color.Lerp(basePlayerColor, new Color(1f, 0.22f, 0.22f), Mathf.Clamp01(hazardFlashTimer / 0.35f));
            }
            else if (PowerUpController.Instance != null && PowerUpController.Instance.IsMagnetActive)
            {
                playerSprite.color = new Color(0.3f, 0.96f, 1f, 1f);
            }
            else if (feverActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f);
                playerSprite.color = Color.Lerp(basePlayerColor, new Color(1f, 0.4f, 0.9f), pulse * 0.55f);
            }
            else
            {
                playerSprite.color = basePlayerColor;
            }
        }

        // 3. Camera Shake
        if (mainCam != null)
        {
            if (shakeTimer > 0f)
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
        }

        // 4. Screen Overlay (Hazard flash / Fever glow)
        if (screenOverlay != null)
        {
            if (hazardFlashTimer > 0f)
            {
                hazardFlashTimer = Mathf.Max(0f, hazardFlashTimer - dt);
                float alpha = Mathf.Clamp01(hazardFlashTimer / 0.35f) * 0.32f;
                screenOverlay.color = new Color(1f, 0.12f, 0.12f, alpha);
            }
            else if (feverActive)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                screenOverlay.color = new Color(1f, 0.72f, 0.15f, 0.05f + pulse * 0.08f);
            }
            else
            {
                screenOverlay.color = new Color(0f, 0f, 0f, 0f);
            }
        }
    }
}
