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

    [Header("Music-Balanced Spawning")]
    [Range(0f, 1f)] [SerializeField] private float musicInfluence = 0.42f;
    [Min(0f)] [SerializeField] private float beatNudgeWindow = 0.24f;

    [Header("Bonus / Special Item Rates (Inspector)")]
    [Min(1f)] [SerializeField] private float normalBonusIntervalMultiplier = 2.6f;
    [Range(0.05f, 1f)] [SerializeField] private float normalBonusSpawnChance = 0.36f;
    [Min(1)] [SerializeField] private int normalMaxSimultaneousBonus = 1;
    [Min(1f)] [SerializeField] private float tutorialBonusMinInterval = 4.0f;
    [Min(1.5f)] [SerializeField] private float tutorialBonusMaxInterval = 7.2f;
    [SerializeField] private bool tutorialSingleBonusAtATime = true;

    private readonly Dictionary<SnackConfig, List<GameObject>> pools = new Dictionary<SnackConfig, List<GameObject>>();
    private readonly List<SnackConfig> bonusConfigs = new List<SnackConfig>();
    private readonly List<Coroutine> activeRoutines = new List<Coroutine>();
    private bool spawningEnabled = true;

    public List<SnackConfig> SnackConfigs => snackConfigs;

    public int TotalPooledInstances
    {
        get
        {
            int total = 0;
            foreach (var kv in pools)
            {
                total += kv.Value.Count;
            }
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

        if (snackConfigs == null || snackConfigs.Count == 0)
        {
            return;
        }

        if (shelfVisuals == null)
        {
            shelfVisuals = FindAnyObjectByType<SnackShelfVisuals>();
        }
        shelfVisuals?.InitializeShelves(snackConfigs);

        bool tutorialMode = BonusTutorialManager.IsTutorialEnabled;

        foreach (SnackConfig config in snackConfigs)
        {
            if (config == null || config.prefab == null)
            {
                continue;
            }

            BuildPool(config);

            if (config.itemType == SnackItemType.Regular && !config.isHazard)
            {
                activeRoutines.Add(StartCoroutine(RegularSpawnRoutine(config)));
            }
            else
            {
                bonusConfigs.Add(config);
                if (!tutorialMode)
                {
                    activeRoutines.Add(StartCoroutine(NormalBonusSpawnRoutine(config)));
                }
            }
        }

        if (tutorialMode && bonusConfigs.Count > 0)
        {
            activeRoutines.Add(StartCoroutine(TutorialBonusDispatcherRoutine()));
        }
    }

    private void BuildPool(SnackConfig config)
    {
        int count = Mathf.Max(1, config.poolSize);
        var list = new List<GameObject>(count);

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(config.prefab, poolContainer);
            if (obj.TryGetComponent(out Snack snack))
            {
                snack.Config = config;
            }
            obj.SetActive(false);
            list.Add(obj);
        }

        pools[config] = list;
    }

    private IEnumerator RegularSpawnRoutine(SnackConfig config)
    {
        if (config.startDelay > 0f)
        {
            yield return new WaitForSeconds(config.startDelay);
        }

        while (spawningEnabled)
        {
            float remaining = Random.Range(config.minSpawnInterval, Mathf.Max(config.minSpawnInterval, config.maxSpawnInterval));

            // Blend independent random interval with gentle music energy & beat nudge
            while (remaining > 0f && spawningEnabled)
            {
                float paceMultiplier = 1f;
                bool beatPeak = false;

                if (MusicReactiveVendingLEDs.Instance != null && musicInfluence > 0.001f)
                {
                    float energy = MusicReactiveVendingLEDs.Instance.NormalizedEnergy;
                    paceMultiplier = Mathf.Clamp(1f + musicInfluence * (energy - 0.30f), 0.78f, 1.38f);
                    beatPeak = MusicReactiveVendingLEDs.Instance.IsBeatPeak;
                }

                if (beatPeak && remaining <= beatNudgeWindow)
                {
                    break;
                }

                remaining -= Time.deltaTime * paceMultiplier;
                yield return null;
            }

            if (!spawningEnabled || !GameManager.IsRoundActive)
            {
                yield return null;
                continue;
            }

            SpawnFromConfig(config);
        }
    }

    private IEnumerator NormalBonusSpawnRoutine(SnackConfig config)
    {
        float initialWait = config.startDelay * normalBonusIntervalMultiplier;
        if (initialWait > 0f)
        {
            yield return new WaitForSeconds(initialWait);
        }

        while (spawningEnabled)
        {
            float minInt = config.minSpawnInterval * normalBonusIntervalMultiplier;
            float maxInt = Mathf.Max(minInt, config.maxSpawnInterval * normalBonusIntervalMultiplier);
            yield return new WaitForSeconds(Random.Range(minInt, maxInt));

            if (!spawningEnabled || !GameManager.IsRoundActive)
            {
                continue;
            }

            if (CountActiveBonusItems() >= normalMaxSimultaneousBonus)
            {
                continue;
            }

            if (Random.value <= normalBonusSpawnChance)
            {
                SpawnFromConfig(config);
            }
        }
    }

    private IEnumerator TutorialBonusDispatcherRoutine()
    {
        yield return new WaitForSeconds(2.5f);

        while (spawningEnabled)
        {
            if (GameManager.IsRoundActive && (!tutorialSingleBonusAtATime || CountActiveBonusItems() == 0))
            {
                SnackConfig pick = PickNextTutorialBonusConfig();
                if (pick != null)
                {
                    SpawnFromConfig(pick);
                }
            }

            float wait = Random.Range(tutorialBonusMinInterval, Mathf.Max(tutorialBonusMinInterval, tutorialBonusMaxInterval));
            yield return new WaitForSeconds(wait);
        }
    }

    private SnackConfig PickNextTutorialBonusConfig()
    {
        if (bonusConfigs.Count == 0)
        {
            return null;
        }

        var unexplained = new List<SnackConfig>();
        for (int i = 0; i < bonusConfigs.Count; i++)
        {
            SnackConfig cfg = bonusConfigs[i];
            if (BonusTutorialManager.Instance == null || !BonusTutorialManager.Instance.HasExplained(cfg.itemType))
            {
                unexplained.Add(cfg);
            }
        }

        if (unexplained.Count > 0)
        {
            return unexplained[Random.Range(0, unexplained.Count)];
        }

        return bonusConfigs[Random.Range(0, bonusConfigs.Count)];
    }

    private int CountActiveBonusItems()
    {
        int count = 0;
        foreach (Snack s in Snack.ActiveSnacks)
        {
            if (s != null && (s.IsHazard || s.ItemType != SnackItemType.Regular))
            {
                count++;
            }
        }
        return count;
    }

    public void SpawnFromConfig(SnackConfig config)
    {
        if (config == null || !pools.TryGetValue(config, out List<GameObject> list))
        {
            return;
        }

        if (arm != null && arm.position.y >= config.spawnY)
        {
            return;
        }

        GameObject obj = GetInactive(list);
        if (obj == null)
        {
            return;
        }

        float x = Random.Range(config.minX, config.maxX);
        if (config.itemType == SnackItemType.Regular && !config.isHazard && shelfVisuals != null)
        {
            shelfVisuals.TryPickColumnAndAdvance(config, out x);
        }

        obj.transform.position = new Vector3(x, config.spawnY, 0f);
        obj.transform.rotation = Quaternion.identity;

        if (obj.TryGetComponent(out Snack snack))
        {
            snack.Config = config;
        }

        obj.SetActive(true);
    }

    public void ResetAndStopAll()
    {
        spawningEnabled = false;
        foreach (Coroutine routine in activeRoutines)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
        }
        activeRoutines.Clear();

        foreach (var kv in pools)
        {
            foreach (GameObject obj in kv.Value)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                }
            }
        }
    }

    private static GameObject GetInactive(List<GameObject> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && !list[i].activeInHierarchy)
            {
                return list[i];
            }
        }
        return null;
    }
}
