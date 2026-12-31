using System;
using UnityEngine;

public class ComboSystem : MonoBehaviour
{
    public const string LastBestComboKey = "LastBestCombo";
    public const string AllTimeBestComboKey = "AllTimeBestCombo";

    public static ComboSystem Instance { get; private set; }

    public event Action<int, int> OnComboChanged;
    public event Action<bool, float> OnFeverChanged;
    public event Action<Snack> OnHazardHit;

    [Header("Combo Settings")]
    [SerializeField] private float comboDecaySeconds = 4.5f;
    [SerializeField] private int tier2Combo = 3;
    [SerializeField] private int tier3Combo = 6;
    [SerializeField] private int tier4Combo = 10;
    [SerializeField] private int tier5Combo = 15;
    [SerializeField] private int feverComboStep = 8;
    [SerializeField] private float feverDuration = 7.5f;

    private int currentCombo;
    private int bestCombo;
    private float comboDecayTimer;
    private bool isFeverActive;
    private float feverTimeRemaining;

    public int CurrentCombo => currentCombo;
    public int BestCombo => bestCombo;
    public bool IsFeverActive => isFeverActive;
    public float FeverTimeRemaining => feverTimeRemaining;
    public float ComboDecayNormalized => currentCombo > 0 ? Mathf.Clamp01(comboDecayTimer / Mathf.Max(0.1f, comboDecaySeconds)) : 0f;
    public int Tier2Combo => tier2Combo;
    public int Tier3Combo => tier3Combo;
    public int Tier4Combo => tier4Combo;
    public int Tier5Combo => tier5Combo;
    public int FeverComboStep => feverComboStep;

    public int BaseMultiplier
    {
        get
        {
            if (currentCombo >= tier5Combo) return 5;
            if (currentCombo >= tier4Combo) return 4;
            if (currentCombo >= tier3Combo) return 3;
            if (currentCombo >= tier2Combo) return 2;
            return 1;
        }
    }

    public int EffectiveMultiplier => BaseMultiplier * (isFeverActive ? 2 : 1);

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
    }

    private void OnDestroy()
    {
        SaveComboStats();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !GameManager.IsRoundActive)
        {
            return;
        }

        if (currentCombo > 0)
        {
            comboDecayTimer -= Time.deltaTime;
            if (comboDecayTimer <= 0f)
            {
                currentCombo = 0;
                OnComboChanged?.Invoke(currentCombo, EffectiveMultiplier);
            }
        }

        if (isFeverActive)
        {
            feverTimeRemaining -= Time.deltaTime;
            if (feverTimeRemaining <= 0f)
            {
                isFeverActive = false;
                feverTimeRemaining = 0f;
                OnFeverChanged?.Invoke(false, 0f);
                OnComboChanged?.Invoke(currentCombo, EffectiveMultiplier);
            }
        }
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null)
        {
            return;
        }

        if (snack.IsHazard)
        {
            currentCombo = 0;
            comboDecayTimer = 0f;
            if (isFeverActive)
            {
                isFeverActive = false;
                feverTimeRemaining = 0f;
                OnFeverChanged?.Invoke(false, 0f);
            }
            OnComboChanged?.Invoke(currentCombo, EffectiveMultiplier);
            OnHazardHit?.Invoke(snack);
            return;
        }

        if (snack.ItemType == SnackItemType.FeverPowerUp)
        {
            float duration = snack.Config != null && snack.Config.effectDuration > 0f
                ? snack.Config.effectDuration
                : feverDuration;
            ActivateFever(duration);
            return;
        }

        if (snack.ItemType == SnackItemType.Regular)
        {
            currentCombo++;
            comboDecayTimer = comboDecaySeconds;
            if (currentCombo > bestCombo)
            {
                bestCombo = currentCombo;
            }

            if (feverComboStep > 0 && currentCombo % feverComboStep == 0)
            {
                ActivateFever(feverDuration);
            }

            OnComboChanged?.Invoke(currentCombo, EffectiveMultiplier);
        }
    }

    public void ActivateFever(float duration)
    {
        bool wasActive = isFeverActive;
        isFeverActive = true;
        feverTimeRemaining = Mathf.Max(feverTimeRemaining, duration);
        if (!wasActive)
        {
            OnFeverChanged?.Invoke(true, feverTimeRemaining);
        }
        OnComboChanged?.Invoke(currentCombo, EffectiveMultiplier);
    }

    public void SaveComboStats()
    {
        PlayerPrefs.SetInt(LastBestComboKey, bestCombo);
        int allTime = PlayerPrefs.GetInt(AllTimeBestComboKey, 0);
        if (bestCombo > allTime)
        {
            PlayerPrefs.SetInt(AllTimeBestComboKey, bestCombo);
        }
        PlayerPrefs.Save();
    }
}
