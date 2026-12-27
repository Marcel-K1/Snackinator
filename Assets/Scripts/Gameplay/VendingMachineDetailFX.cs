using UnityEngine;

public class VendingMachineDetailFX : MonoBehaviour
{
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

    private float coinFlash;
    private float chuteFlash;
    private float hazardFlash;
    private Color chuteFlashColor;
    private float[] keyFlashes;
    private int keypadStep;

    private void Awake()
    {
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
        float beat = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.BeatFlash : 0f;
        float energy = MusicReactiveVendingLEDs.Instance != null ? MusicReactiveVendingLEDs.Instance.NormalizedEnergy : 0f;

        // Player column 0..2 mapped to subtle keypad highlight
        int activeCol = 1;
        if (playerMovement != null)
        {
            float norm = Mathf.InverseLerp(playerMovement.MinX, playerMovement.MaxX, playerMovement.transform.position.x);
            activeCol = Mathf.Clamp(Mathf.FloorToInt(norm * 3f), 0, 2);
        }

        // 1. Keypad 3x4 lights coupled to music energy/beats + column highlight + catch ripples
        if (keypadKeys != null && keyFlashes != null)
        {
            for (int i = 0; i < keypadKeys.Length; i++)
            {
                SpriteRenderer sr = keypadKeys[i];
                if (sr == null) continue;

                keyFlashes[i] = Mathf.Max(0f, keyFlashes[i] - dt * (flashDecaySpeed * 1.15f));
                int col = i % 3;
                float musicWave = 0.5f + 0.5f * Mathf.Sin(t * 4.2f + i * 0.7f);
                float baseGlow = (col == activeCol)
                    ? (0.34f + energy * 0.28f + beat * 0.30f)
                    : (0.08f + energy * 0.20f * musicWave + beat * 0.16f);
                Color neonAccent = MusicReactiveVendingLEDs.Instance != null
                    ? MusicReactiveVendingLEDs.Instance.EvaluateDisco(Mathf.Repeat(t * 0.28f + i * 0.08f, 1f))
                    : amberColor;
                Color c = (col == activeCol) ? turqColor : neonAccent;

                if (hazardFlash > 0.05f)
                {
                    c = coralColor;
                    baseGlow = Mathf.Max(baseGlow, hazardFlash * 0.80f);
                }
                else if (isFever)
                {
                    float chase = 0.5f + 0.5f * Mathf.Sin(t * 8.5f - i * 0.65f);
                    c = Color.Lerp(amberColor, coralColor, chase);
                    baseGlow = Mathf.Max(baseGlow, 0.28f + chase * 0.52f);
                }

                float finalA = Mathf.Clamp01((baseGlow + keyFlashes[i] * 0.45f) * 0.72f);
                if (keyFlashes[i] > 0.2f && !isFever && hazardFlash <= 0.05f)
                {
                    c = Color.Lerp(c, amberColor, keyFlashes[i]);
                }

                c.a = finalA;
                sr.color = c;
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
