using UnityEngine;

public class VendingMachineDetailFX : MonoBehaviour
{
    public static VendingMachineDetailFX Instance { get; private set; }

    [Header("Keypad 3x4 Glows (Index 0..11)")]
    [SerializeField] private SpriteRenderer[] keypadKeys;

    [Header("Hardware Glow Zones")]
    [SerializeField] private SpriteRenderer coinSlotGlow;
    [SerializeField] private SpriteRenderer dispenserChuteGlow;
    [SerializeField] private SpriteRenderer[] topStatusDots;
    [SerializeField] private SpriteRenderer rightDisplayBacklight;

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Hybrid Palette & Timing (Inspector)")]
    [SerializeField] private Color amberColor = new Color(1.000f, 0.690f, 0.000f, 1f);  // Amber Glow #FFB000
    [SerializeField] private Color turqColor = new Color(0.000f, 0.302f, 1.000f, 1f);   // Laser Cobalt #004DFF
    [SerializeField] private Color coralColor = new Color(1.000f, 0.000f, 0.498f, 1f);  // Sunset Magenta #FF007F
    [SerializeField] private Color emeraldColor = new Color(0.553f, 0.000f, 1.000f, 1f);// Ultra-Violet #8D00FF
    [SerializeField] private float flashDecaySpeed = 3.2f;

    private static readonly int EmissionBoostId = Shader.PropertyToID("_EmissionBoost");
    private MaterialPropertyBlock mpb;
    private float coinFlash;
    private float chuteFlash;
    private float hazardFlash;
    private Color chuteFlashColor;
    private float[] keyFlashes;
    private int keypadStep;

    public bool IsKeypadMusicDriven => true;

    private void Awake()
    {
        Instance = this;
        mpb = new MaterialPropertyBlock();
        if (playerMovement == null)
        {
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        }
        if (keypadKeys != null)
        {
            keyFlashes = new float[keypadKeys.Length];
        }
        chuteFlashColor = amberColor;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void TriggerCoinSlotInsertFlash()
    {
        coinFlash = 1.25f;
    }

    private void Start()
    {
        MachineThemeDefinition theme = ProgressionManager.GetSelectedMachineTheme();
        turqColor = theme.primaryLedColor;
        amberColor = theme.secondaryLedColor;
        coralColor = theme.feverLedColor;
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null)
        {
            return;
        }

        if (snack.IsHazard)
        {
            hazardFlash = 1f;
            chuteFlash = 1f;
            chuteFlashColor = coralColor;
            return;
        }

        coinFlash = 1f;
        chuteFlash = 1f;

        if (snack.ItemType != SnackItemType.Regular)
        {
            chuteFlashColor = emeraldColor;
            if (keyFlashes != null)
            {
                for (int i = 0; i < keyFlashes.Length; i++)
                {
                    keyFlashes[i] = Mathf.Max(keyFlashes[i], 0.85f);
                }
            }
        }
        else
        {
            chuteFlashColor = amberColor;
            if (keyFlashes != null && keyFlashes.Length > 0)
            {
                keypadStep = (keypadStep + 1) % keyFlashes.Length;
                keyFlashes[keypadStep] = 1f;
            }
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        coinFlash = Mathf.Max(0f, coinFlash - dt * flashDecaySpeed);
        chuteFlash = Mathf.Max(0f, chuteFlash - dt * flashDecaySpeed * 0.85f);
        hazardFlash = Mathf.Max(0f, hazardFlash - dt * 2.8f);

        bool isFever = ComboSystem.Instance != null && ComboSystem.Instance.IsFeverActive;
        int combo = ComboSystem.Instance != null ? ComboSystem.Instance.CurrentCombo : 0;
        var leds = MusicReactiveVendingLEDs.Instance;
        float beat = leds != null ? leds.BeatFlash : 0f;
        float energy = leds != null ? leds.NormalizedEnergy : 0.35f;
        float bass = leds != null ? leds.BassEnergy : 0.32f;
        float mid = leds != null ? leds.MidEnergy : 0.28f;
        float treble = leds != null ? leds.TrebleEnergy : 0.24f;

        if (mpb == null) mpb = new MaterialPropertyBlock();
        mpb.SetFloat(EmissionBoostId, 1.45f + energy * 0.72f + beat * 0.50f + (isFever ? 0.35f : 0f));

        // 1. Keypad 3x4 lights PURELY MUSIC-DRIVEN (colorful multi-band equalizer wave, NO player input!)
        if (keypadKeys != null && keyFlashes != null)
        {
            float speed = isFever ? 6.2f : 3.6f;
            for (int i = 0; i < keypadKeys.Length; i++)
            {
                SpriteRenderer sr = keypadKeys[i];
                if (sr == null) continue;

                keyFlashes[i] = Mathf.Max(0f, keyFlashes[i] - dt * (flashDecaySpeed * 1.15f));
                int row = i / 3;
                int col = i % 3;
                float band = row == 0 ? treble : (row == 1 ? mid : (row == 2 ? (mid * 0.5f + bass * 0.5f) : bass));
                float musicWave = 0.5f + 0.5f * Mathf.Sin(t * speed - row * 0.85f + col * 1.05f);
                float baseGlow = Mathf.Clamp01(0.46f + band * 0.42f + musicWave * 0.26f + beat * 0.28f);

                float hueT = Mathf.Repeat(t * (isFever ? 0.42f : 0.20f) + row * 0.20f + col * 0.14f, 1f);
                Color c = leds != null ? leds.EvaluateDisco(hueT) : amberColor;
                c = Color.Lerp(c, Color.white, beat * 0.16f + musicWave * 0.08f);

                if (hazardFlash > 0.05f)
                {
                    c = coralColor;
                    baseGlow = Mathf.Max(baseGlow, hazardFlash * 0.92f);
                }
                else if (isFever)
                {
                    float chase = 0.5f + 0.5f * Mathf.Sin(t * 7.8f - i * 0.65f);
                    c = Color.Lerp(amberColor, coralColor, chase);
                    baseGlow = Mathf.Max(baseGlow, 0.55f + chase * 0.45f);
                }

                float finalA = Mathf.Clamp01(Mathf.Lerp(0.48f, 1.00f, baseGlow + keyFlashes[i] * 0.40f));
                if (keyFlashes[i] > 0.2f && !isFever && hazardFlash <= 0.05f)
                {
                    c = Color.Lerp(c, Color.white, keyFlashes[i] * 0.55f);
                }

                c.a = finalA;
                sr.color = c;
                sr.SetPropertyBlock(mpb);
            }
        }

        // 2. Coin slot pulse
        if (coinSlotGlow != null)
        {
            float idle = 0.16f + 0.08f * Mathf.Sin(t * 2.2f) + beat * 0.10f;
            Color c = isFever ? coralColor : amberColor;
            c.a = Mathf.Clamp01(idle + coinFlash * 0.48f);
            coinSlotGlow.color = c;
        }

        // 3. Dispenser chute interior glow (gentle so BEREIT label stays razor sharp!)
        if (dispenserChuteGlow != null)
        {
            Color c = hazardFlash > 0.05f ? coralColor : (chuteFlash > 0.05f ? chuteFlashColor : (isFever ? coralColor : turqColor));
            float baseA = isFever ? (0.18f + 0.08f * Mathf.Sin(t * 6f)) : (0.06f + Mathf.Clamp01(combo / 12f) * 0.12f + beat * 0.05f);
            c.a = Mathf.Clamp01(baseA + chuteFlash * 0.28f);
            dispenserChuteGlow.color = c;
        }

        // 4. Top-right 3 status indicator dots
        if (topStatusDots != null)
        {
            int activeDot = Mathf.FloorToInt(t * (isFever ? 6.0f : 2.2f)) % Mathf.Max(1, topStatusDots.Length);
            for (int i = 0; i < topStatusDots.Length; i++)
            {
                SpriteRenderer sr = topStatusDots[i];
                if (sr == null) continue;
                Color dotCol = i == 0 ? turqColor : (i == 1 ? amberColor : coralColor);
                float a = (i == activeDot) ? (0.85f + beat * 0.15f) : 0.25f;
                dotCol.a = Mathf.Clamp01(a);
                sr.color = dotCol;
            }
        }

        // 5. Right mini display backlight
        if (rightDisplayBacklight != null)
        {
            Color c = isFever ? coralColor : (combo >= 3 ? amberColor : turqColor);
            c.a = Mathf.Clamp01(0.14f + beat * 0.08f + chuteFlash * 0.16f);
            rightDisplayBacklight.color = c;
        }
    }
}
