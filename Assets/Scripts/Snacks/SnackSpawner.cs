using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SnackSpawner : MonoBehaviour
{
    [Header("Unified Configs (Preferred)")]
    [SerializeField] private List<SnackConfig> snackConfigs = new List<SnackConfig>();

    [Header("References")]
    [SerializeField] private Transform arm;
    [SerializeField] private Transform poolContainer;
    [SerializeField] private SnackShelfVisuals shelfVisuals;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Difficulty & Balancing Curves (Round Progress 0..1)")]
    [SerializeField] private AnimationCurve spawnIntervalCurve = new AnimationCurve(
        new Keyframe(0.00f, 1.15f),
        new Keyframe(0.45f, 0.78f),
        new Keyframe(0.80f, 0.52f),
        new Keyframe(1.00f, 0.40f));
    [SerializeField] private AnimationCurve fallGravityMultiplierCurve = new AnimationCurve(
        new Keyframe(0.00f, 0.92f),
        new Keyframe(0.50f, 1.18f),
        new Keyframe(1.00f, 1.48f));
    [SerializeField] private AnimationCurve highValueWeightCurve = new AnimationCurve(
        new Keyframe(0.00f, 0.24f),
        new Keyframe(0.50f, 0.45f),
        new Keyframe(1.00f, 0.66f));
    [SerializeField] private AnimationCurve splitDecisionChanceCurve = new AnimationCurve(
        new Keyframe(0.00f, 0.26f),
        new Keyframe(0.50f, 0.46f),
        new Keyframe(1.00f, 0.64f));

    [Header("Shelf Queue & Advance Pacing")]
    [Min(1)] [SerializeField] private int maxSimultaneousAdvancing = 3;
    [SerializeField] private AnimationCurve advanceDurationCurve = new AnimationCurve(
        new Keyframe(0.0f, 1.70f),
        new Keyframe(0.6f, 1.40f),
        new Keyframe(1.0f, 1.10f));

    [Header("Risk-Reward Director Settings")]
    [Min(1)] [SerializeField] private int maxSimultaneousRegular = 5;
    [Min(0.05f)] [SerializeField] private float splitPairDelay = 0.20f;
    [Min(0.2f)] [SerializeField] private float minColumnCooldown = 0.80f;
    [Min(0.1f)] [SerializeField] private float minGlobalSpawnGap = 0.24f;
    [SerializeField] private float highValuePointsThreshold = 10f;

    [Header("Early Bonus, Hazard & Malus Pacing (Normal Mode)")]
    [Min(1f)] [SerializeField] private float normalFirstBonusMinDelay = 6.5f;
    [Min(1f)] [SerializeField] private float normalFirstBonusMaxDelay = 9.5f;
    [Min(2f)] [SerializeField] private float normalBonusMinInterval = 9.5f;
    [Min(2f)] [SerializeField] private float normalBonusMaxInterval = 14.0f;
    [Min(1f)] [SerializeField] private float normalFirstHazardMinDelay = 10.0f;
    [Min(1f)] [SerializeField] private float normalFirstHazardMaxDelay = 13.5f;
    [Min(2f)] [SerializeField] private float normalHazardMinInterval = 9.5f;
    [Min(2f)] [SerializeField] private float normalHazardMaxInterval = 14.5f;
    [Min(1f)] [SerializeField] private float normalFirstMalusMinDelay = 8.5f;
    [Min(1f)] [SerializeField] private float normalFirstMalusMaxDelay = 12.5f;
    [Min(2f)] [SerializeField] private float normalMalusMinInterval = 11.0f;
    [Min(2f)] [SerializeField] private float normalMalusMaxInterval = 16.0f;
    [Min(1)] [SerializeField] private int normalMaxSimultaneousBonus = 2;

    [Header("Tutorial Bonus & Malus Pacing")]
    [Min(0.5f)] [SerializeField] private float tutorialFirstBonusDelay = 2.8f;
    [Min(1f)] [SerializeField] private float tutorialBonusMinInterval = 4.2f;
    [Min(1.5f)] [SerializeField] private float tutorialBonusMaxInterval = 6.2f;
    [SerializeField] private bool tutorialSingleBonusAtATime = true;

    [Header("Snack Size & Color Variation (Inspector)")]
    [SerializeField] private bool enableRandomSnackScale = false;
    [Range(0.75f, 1.25f)] [SerializeField] private float constantRegularScaleMultiplier = 1.0f;
    [Range(0.75f, 1.25f)] [SerializeField] private float constantSpecialScaleMultiplier = 1.0f;
    [Range(0.55f, 1.15f)] [SerializeField] private float regularMinScaleMultiplier = 1.0f;
    [Range(0.85f, 1.50f)] [SerializeField] private float regularMaxScaleMultiplier = 1.0f;
    [Range(0.75f, 1.10f)] [SerializeField] private float specialMinScaleMultiplier = 0.88f;
    [Range(0.95f, 1.25f)] [SerializeField] private float specialMaxScaleMultiplier = 1.14f;
    [SerializeField] private bool enableRegularColorVariation = true;
    [Range(0f, 1f)] [SerializeField] private float regularColorVariationStrength = 0.44f;
    [SerializeField] private Color[] regularColorVariationPalette =
    {
        Color.white,
        new Color(0.240f, 0.860f, 1.000f, 1f), // Electric Cyan
        new Color(1.000f, 0.340f, 0.660f, 1f), // Berry Pink
        new Color(1.000f, 0.820f, 0.260f, 1f), // Citrus Gold
        new Color(0.280f, 0.950f, 0.720f, 1f), // Neon Mint
        new Color(1.000f, 0.500f, 0.240f, 1f), // Tangerine Coral
        new Color(0.740f, 0.460f, 1.000f, 1f), // Lavender Pop
    };

    private readonly Dictionary<SnackConfig, List<GameObject>> pools = new Dictionary<SnackConfig, List<GameObject>>();
    private readonly List<SnackConfig> regularLowConfigs = new List<SnackConfig>();
    private readonly List<SnackConfig> regularHighConfigs = new List<SnackConfig>();
    private readonly List<SnackConfig> powerUpConfigs = new List<SnackConfig>();
    private readonly List<SnackConfig> hazardConfigs = new List<SnackConfig>();
    private readonly List<SnackConfig> malusConfigs = new List<SnackConfig>();
    private readonly List<SnackConfig> allBonusConfigs = new List<SnackConfig>();
    private readonly List<Coroutine> activeRoutines = new List<Coroutine>();
    private readonly Dictionary<int, float> columnLastSpawnTime = new Dictionary<int, float>();

    private bool spawningEnabled = true;
    private float lastGlobalSpawnTime = -10f;
    private float activeGravityMultiplier = 1f;
    private DifficultyDefinition activeDifficulty;

    public List<SnackConfig> SnackConfigs => snackConfigs;
    public float NormalFirstBonusMinDelay => normalFirstBonusMinDelay;
    public float NormalFirstBonusMaxDelay => normalFirstBonusMaxDelay;
    public float NormalFirstMalusMinDelay => normalFirstMalusMinDelay;
    public float TutorialFirstBonusDelay => tutorialFirstBonusDelay;
    public bool EnableRandomSnackScale => enableRandomSnackScale;
    public float ConstantRegularScaleMultiplier => constantRegularScaleMultiplier;
    public float RegularMinScaleMultiplier => regularMinScaleMultiplier;
    public float RegularMaxScaleMultiplier => regularMaxScaleMultiplier;
    public bool EnableRegularColorVariation => enableRegularColorVariation;
    public int TotalPooledInstances
    {
        get
        {
            int total = 0;
            foreach (var kv in pools) total += kv.Value.Count;
            return total;
        }
    }

    private void Start()
    {
        if (poolContainer == null)
        {
            var containerObj = new GameObject("SnackPool");
            poolContainer = containerObj.transform;
        }

        if (shelfVisuals == null) shelfVisuals = FindAnyObjectByType<SnackShelfVisuals>();
        if (playerMovement == null) playerMovement = FindAnyObjectByType<PlayerMovement>();

        activeDifficulty = ProgressionManager.GetSelectedDifficultyDefinition();
        if (snackConfigs == null || snackConfigs.Count == 0) return;

        bool tutorialMode = BonusTutorialManager.IsTutorialEnabled;

        foreach (SnackConfig config in snackConfigs)
        {
            if (config == null || config.prefab == null) continue;

            BuildPool(config);

            if (config.IsMalusItem)
            {
                malusConfigs.Add(config);
                allBonusConfigs.Add(config);
            }
            else if (config.IsHazardItem)
            {
                hazardConfigs.Add(config);
                allBonusConfigs.Add(config);
            }
            else if (config.itemType != SnackItemType.Regular)
            {
                powerUpConfigs.Add(config);
                allBonusConfigs.Add(config);
            }
            else if (config.points >= highValuePointsThreshold)
            {
                regularHighConfigs.Add(config);
            }
            else
            {
                regularLowConfigs.Add(config);
            }
        }

        if (regularLowConfigs.Count > 0 || regularHighConfigs.Count > 0)
        {
            activeRoutines.Add(StartCoroutine(BalancedDirectorRoutine()));
        }

        if (tutorialMode && allBonusConfigs.Count > 0)
        {
            activeRoutines.Add(StartCoroutine(TutorialBonusDispatcherRoutine()));
        }
        else
        {
            if (powerUpConfigs.Count > 0) activeRoutines.Add(StartCoroutine(NormalPowerUpRoutine()));
            if (hazardConfigs.Count > 0) activeRoutines.Add(StartCoroutine(NormalHazardRoutine()));
            if (malusConfigs.Count > 0) activeRoutines.Add(StartCoroutine(NormalMalusRoutine()));
        }
    }

    private void BuildPool(SnackConfig config)
    {
        int count = Mathf.Max(1, config.poolSize);
        var list = new List<GameObject>(count);

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(config.prefab, poolContainer);
            if (obj.TryGetComponent(out Snack snack)) snack.Config = config;
            obj.SetActive(false);
            list.Add(obj);
        }

        pools[config] = list;
    }

    private float GetRoundProgress() => TimerController.instance != null ? TimerController.instance.RoundProgress : 0f;

    private IEnumerator BalancedDirectorRoutine()
    {
        yield return new WaitForSeconds(0.50f);

        while (spawningEnabled)
        {
            if (!GameManager.IsRoundActive)
            {
                yield return null;
                continue;
            }

            float progress = GetRoundProgress();
            activeGravityMultiplier = Mathf.Clamp(
                (fallGravityMultiplierCurve != null ? fallGravityMultiplierCurve.Evaluate(progress) : 1f) * activeDifficulty.fallSpeedMultiplier,
                0.65f, 2.4f);

            int activeRegular = CountActiveRegularItems();
            if (activeRegular < maxSimultaneousRegular)
            {
                float splitChance = splitDecisionChanceCurve != null ? splitDecisionChanceCurve.Evaluate(progress) : 0.35f;
                int playerCol = GetPlayerColumn();
                int colCount = shelfVisuals != null && shelfVisuals.ColumnXs != null ? shelfVisuals.ColumnXs.Length : 3;

                if (Random.value < splitChance && activeRegular <= maxSimultaneousRegular - 2 && colCount >= 2 && regularLowConfigs.Count > 0 && regularHighConfigs.Count > 0)
                {
                    SnackConfig safePick = PickReachableRegular(regularLowConfigs);
                    int safeCol = PickSafeColumn(playerCol, colCount);
                    if (safePick != null) SpawnInColumn(safePick, safeCol);

                    yield return new WaitForSeconds(splitPairDelay);

                    if (spawningEnabled && GameManager.IsRoundActive)
                    {
                        SnackConfig rewardPick = PickReachableRegular(regularHighConfigs);
                        int rewardCol = PickFarColumn(safeCol, colCount);
                        if (rewardPick != null) SpawnInColumn(rewardPick, rewardCol);
                    }
                }
                else
                {
                    float highWeight = highValueWeightCurve != null ? highValueWeightCurve.Evaluate(progress) : 0.35f;
                    SnackConfig pick = PickBalancedRegular(highWeight);
                    int chosenCol = PickCooledColumn(colCount);
                    if (pick != null) SpawnInColumn(pick, chosenCol);
                }
            }

            float baseInterval = spawnIntervalCurve != null ? spawnIntervalCurve.Evaluate(progress) : 0.9f;
            float adjustedInterval = baseInterval / Mathf.Max(0.5f, activeDifficulty.spawnRateMultiplier);
            float jittered = Random.Range(adjustedInterval * 0.86f, adjustedInterval * 1.14f);
            yield return new WaitForSeconds(Mathf.Max(minGlobalSpawnGap, jittered));
        }
    }

    private IEnumerator NormalPowerUpRoutine()
    {
        float bonusChanceMult = ProgressionManager.GetBonusChanceMultiplier();
        float firstWait = Random.Range(normalFirstBonusMinDelay, Mathf.Max(normalFirstBonusMinDelay, normalFirstBonusMaxDelay)) / Mathf.Max(1f, bonusChanceMult * 0.7f);
        yield return new WaitForSeconds(firstWait);

        while (spawningEnabled)
        {
            if (GameManager.IsRoundActive && CountActiveBonusItems() < normalMaxSimultaneousBonus)
            {
                SnackConfig pick = powerUpConfigs[Random.Range(0, powerUpConfigs.Count)];
                int col = PickCooledColumn(shelfVisuals != null && shelfVisuals.ColumnXs != null ? shelfVisuals.ColumnXs.Length : 3);
                SpawnInColumn(pick, col);
            }

            float scale = Mathf.Max(0.60f, 1f / Mathf.Max(0.8f, bonusChanceMult));
            float wait = Random.Range(normalBonusMinInterval, Mathf.Max(normalBonusMinInterval, normalBonusMaxInterval)) * scale;
            yield return new WaitForSeconds(wait);
        }
    }

    private IEnumerator NormalHazardRoutine()
    {
        float hazardScale = 1f / Mathf.Max(0.6f, activeDifficulty.hazardRateMultiplier);
        float firstWait = Random.Range(normalFirstHazardMinDelay, Mathf.Max(normalFirstHazardMinDelay, normalFirstHazardMaxDelay)) * hazardScale;
        yield return new WaitForSeconds(firstWait);

        while (spawningEnabled)
        {
            if (GameManager.IsRoundActive && CountActiveBonusItems() < normalMaxSimultaneousBonus)
            {
                SnackConfig pick = hazardConfigs[Random.Range(0, hazardConfigs.Count)];
                int col = PickCooledColumn(shelfVisuals != null && shelfVisuals.ColumnXs != null ? shelfVisuals.ColumnXs.Length : 3);
                SpawnInColumn(pick, col);
            }

            float wait = Random.Range(normalHazardMinInterval, Mathf.Max(normalHazardMinInterval, normalHazardMaxInterval)) * hazardScale;
            yield return new WaitForSeconds(wait);
        }
    }

    private IEnumerator NormalMalusRoutine()
    {
        float rateScale = 1f / Mathf.Max(0.6f, activeDifficulty.hazardRateMultiplier);
        float firstWait = Random.Range(normalFirstMalusMinDelay, Mathf.Max(normalFirstMalusMinDelay, normalFirstMalusMaxDelay)) * rateScale;
        yield return new WaitForSeconds(firstWait);

        while (spawningEnabled)
        {
            if (GameManager.IsRoundActive && CountActiveBonusItems() < normalMaxSimultaneousBonus)
            {
                SnackConfig pick = malusConfigs[Random.Range(0, malusConfigs.Count)];
                int col = PickCooledColumn(shelfVisuals != null && shelfVisuals.ColumnXs != null ? shelfVisuals.ColumnXs.Length : 3);
                SpawnInColumn(pick, col);
            }

            float wait = Random.Range(normalMalusMinInterval, Mathf.Max(normalMalusMinInterval, normalMalusMaxInterval)) * rateScale;
            yield return new WaitForSeconds(wait);
        }
    }

    private IEnumerator TutorialBonusDispatcherRoutine()
    {
        yield return new WaitForSeconds(tutorialFirstBonusDelay);

        while (spawningEnabled)
        {
            if (GameManager.IsRoundActive && (!tutorialSingleBonusAtATime || CountActiveBonusItems() == 0))
            {
                SnackConfig pick = PickNextTutorialBonusConfig();
                if (pick != null)
                {
                    int col = PickCooledColumn(shelfVisuals != null && shelfVisuals.ColumnXs != null ? shelfVisuals.ColumnXs.Length : 3);
                    SpawnInColumn(pick, col);
                }
            }

            float wait = Random.Range(tutorialBonusMinInterval, Mathf.Max(tutorialBonusMinInterval, tutorialBonusMaxInterval));
            yield return new WaitForSeconds(wait);
        }
    }

    private SnackConfig PickBalancedRegular(float highWeight)
    {
        bool pickHigh = (regularHighConfigs.Count > 0) && (regularLowConfigs.Count == 0 || Random.value < highWeight);
        return PickReachableRegular(pickHigh ? regularHighConfigs : regularLowConfigs);
    }

    private SnackConfig PickReachableRegular(List<SnackConfig> list)
    {
        if (list == null || list.Count == 0) return null;
        var valid = new List<SnackConfig>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            SnackConfig c = list[i];
            if (c != null && (arm == null || arm.position.y < c.spawnY - 1.2f)) valid.Add(c);
        }
        return valid.Count == 0 ? list[Random.Range(0, list.Count)] : valid[Random.Range(0, valid.Count)];
    }

    private int GetPlayerColumn()
    {
        if (shelfVisuals == null || playerMovement == null) return 1;
        return shelfVisuals.GetClosestColumnIndex(playerMovement.transform.position.x);
    }

    private int PickSafeColumn(int playerCol, int colCount) => Mathf.Clamp(playerCol, 0, Mathf.Max(0, colCount - 1));

    private int PickFarColumn(int avoidCol, int colCount)
    {
        if (colCount <= 1) return 0;
        var options = new List<int>(colCount);
        for (int i = 0; i < colCount; i++) if (i != avoidCol) options.Add(i);
        return options[Random.Range(0, options.Count)];
    }

    private int PickCooledColumn(int colCount)
    {
        if (colCount <= 1) return 0;
        float now = Time.time;
        var ready = new List<int>(colCount);
        for (int i = 0; i < colCount; i++)
        {
            if (!columnLastSpawnTime.TryGetValue(i, out float last) || now - last >= minColumnCooldown) ready.Add(i);
        }
        return ready.Count > 0 ? ready[Random.Range(0, ready.Count)] : Random.Range(0, colCount);
    }

    private SnackConfig PickNextTutorialBonusConfig()
    {
        if (allBonusConfigs.Count == 0) return null;
        var unexplained = new List<SnackConfig>();
        for (int i = 0; i < allBonusConfigs.Count; i++)
        {
            SnackConfig cfg = allBonusConfigs[i];
            if (BonusTutorialManager.Instance == null || !BonusTutorialManager.Instance.HasExplained(cfg.itemType)) unexplained.Add(cfg);
        }
        return unexplained.Count > 0 ? unexplained[Random.Range(0, unexplained.Count)] : allBonusConfigs[Random.Range(0, allBonusConfigs.Count)];
    }

    private int CountActiveRegularItems()
    {
        int count = 0;
        foreach (Snack s in Snack.ActiveSnacks) if (s != null && !s.IsHazard && s.ItemType == SnackItemType.Regular) count++;
        return count;
    }

    private int CountActiveBonusItems()
    {
        int count = 0;
        foreach (Snack s in Snack.ActiveSnacks) if (s != null && (s.IsHazard || s.ItemType != SnackItemType.Regular)) count++;
        return count;
    }

    public void SpawnFromConfig(SnackConfig config) => SpawnInColumn(config, -1);

    private void SpawnInColumn(SnackConfig config, int preferredCol)
    {
        if (config == null || !pools.ContainsKey(config)) return;
        if (arm != null && arm.position.y >= config.spawnY) return;

        lastGlobalSpawnTime = Time.time;
        if (preferredCol >= 0) columnLastSpawnTime[preferredCol] = Time.time;

        RollVariation(config, out float scaleMult, out Color variantColor);

        if (shelfVisuals != null)
        {
            if (shelfVisuals.ActiveAdvanceCount >= maxSimultaneousAdvancing && config.itemType == SnackItemType.Regular && !config.IsHazardItem && !config.IsMalusItem)
            {
                return;
            }
            float prog = GetRoundProgress();
            float advDur = advanceDurationCurve != null ? advanceDurationCurve.Evaluate(prog) : 1.55f;
            float diffScaled = Mathf.Max(0.75f, advDur / Mathf.Lerp(1f, activeDifficulty.spawnRateMultiplier, 0.45f));
            bool started = shelfVisuals.TryStartAdvanceInColumn(
                config,
                preferredCol,
                diffScaled,
                scaleMult,
                variantColor,
                (dropX, dropY) => ReleasePooledSnackAt(config, dropX, dropY, scaleMult, variantColor));
            if (started) return;
        }

        float x = (preferredCol >= 0 && shelfVisuals != null && shelfVisuals.ColumnXs != null && preferredCol < shelfVisuals.ColumnXs.Length)
            ? shelfVisuals.ColumnXs[preferredCol]
            : Random.Range(config.minX, config.maxX);
        ReleasePooledSnackAt(config, x, config.spawnY, scaleMult, variantColor);
    }

    private void RollVariation(SnackConfig config, out float scaleMult, out Color variantColor)
    {
        bool isRegular = config.itemType == SnackItemType.Regular && !config.IsHazardItem && !config.IsMalusItem;
        if (isRegular)
        {
            scaleMult = enableRandomSnackScale
                ? Random.Range(regularMinScaleMultiplier, Mathf.Max(regularMinScaleMultiplier, regularMaxScaleMultiplier))
                : constantRegularScaleMultiplier;
            variantColor = config.tintColor;
            if (enableRegularColorVariation && regularColorVariationPalette != null && regularColorVariationPalette.Length > 0)
            {
                Color pick = regularColorVariationPalette[Random.Range(0, regularColorVariationPalette.Length)];
                variantColor = Color.Lerp(config.tintColor, pick, regularColorVariationStrength);
                variantColor.a = 1f;
            }
        }
        else
        {
            // Keep special items' red/green/mint color intact for instant gameplay readability!
            scaleMult = enableRandomSnackScale
                ? Random.Range(specialMinScaleMultiplier, Mathf.Max(specialMinScaleMultiplier, specialMaxScaleMultiplier))
                : constantSpecialScaleMultiplier;
            variantColor = config.tintColor;
        }
    }

    public void SpawnImmediateForTest(SnackConfig config, float x, float y)
    {
        RollVariation(config, out float scaleMult, out Color variantColor);
        ReleasePooledSnackAt(config, x, y, scaleMult, variantColor);
    }

    private void ReleasePooledSnackAt(SnackConfig config, float x, float y, float scaleMult, Color variantColor)
    {
        if (!spawningEnabled || !GameManager.IsRoundActive) return;
        if (config == null || !pools.TryGetValue(config, out List<GameObject> list)) return;
        if (arm != null && arm.position.y >= y) return;

        GameObject obj = GetInactive(list);
        if (obj == null) return;

        obj.transform.position = new Vector3(x, y, 0f);
        obj.transform.rotation = Quaternion.identity;

        if (obj.TryGetComponent(out Snack snack))
        {
            snack.Config = config;
            snack.SetRuntimeGravityMultiplier(activeGravityMultiplier);
            snack.ApplySpawnVariation(scaleMult, variantColor);
        }

        obj.SetActive(true);
    }

    public void ResetAndStopAll()
    {
        spawningEnabled = false;
        shelfVisuals?.CancelAll();

        foreach (Coroutine routine in activeRoutines) if (routine != null) StopCoroutine(routine);
        activeRoutines.Clear();

        foreach (var kv in pools)
        {
            foreach (GameObject obj in kv.Value) if (obj != null) obj.SetActive(false);
        }
    }

    private static GameObject GetInactive(List<GameObject> list)
    {
        for (int i = 0; i < list.Count; i++) if (list[i] != null && !list[i].activeInHierarchy) return list[i];
        return null;
    }
}
