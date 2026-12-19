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

    [Header("Legacy Single-Snack Fallback")]
    [SerializeField] private GameObject snackPrefab;
    [SerializeField] private int poolSize = 4;
    [SerializeField] private Transform spawnZone;
    [SerializeField] private float minX = -10.5f;
    [SerializeField] private float maxX = 4.9f;
    [SerializeField] private float spawnY = 16.5f;
    [SerializeField] private float startVerzoegerung = 1f;
    [SerializeField] private float minSpawnZeit = 1.2f;
    [SerializeField] private float maxSpawnZeit = 3.2f;

    private readonly Dictionary<SnackConfig, List<GameObject>> pools = new Dictionary<SnackConfig, List<GameObject>>();
    private readonly List<GameObject> legacyPool = new List<GameObject>();
    private readonly List<Coroutine> activeRoutines = new List<Coroutine>();
    private bool spawningEnabled = true;

    public List<SnackConfig> SnackConfigs => snackConfigs;

    public int TotalPooledInstances
    {
        get
        {
            int total = legacyPool.Count;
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

        if (snackConfigs != null && snackConfigs.Count > 0)
        {
            foreach (SnackConfig config in snackConfigs)
            {
                if (config == null || config.prefab == null)
                {
                    continue;
                }

                BuildPool(config);
                activeRoutines.Add(StartCoroutine(ConfigSpawnRoutine(config)));
            }
        }
        else if (snackPrefab != null)
        {
            for (int i = 0; i < poolSize; i++)
            {
                GameObject obj = Instantiate(snackPrefab, poolContainer);
                obj.SetActive(false);
                legacyPool.Add(obj);
            }
            activeRoutines.Add(StartCoroutine(LegacySpawnRoutine()));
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

    private IEnumerator ConfigSpawnRoutine(SnackConfig config)
    {
        if (config.startDelay > 0f)
        {
            yield return new WaitForSeconds(config.startDelay);
        }

        while (spawningEnabled)
        {
            float wait = UnityEngine.Random.Range(config.minSpawnInterval, Mathf.Max(config.minSpawnInterval, config.maxSpawnInterval));
            yield return new WaitForSeconds(wait);

            if (!spawningEnabled || !GameManager.IsRoundActive)
            {
                continue;
            }

            SpawnFromConfig(config);
        }
    }

    private IEnumerator LegacySpawnRoutine()
    {
        if (startVerzoegerung > 0f)
        {
            yield return new WaitForSeconds(startVerzoegerung);
        }

        while (spawningEnabled)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(minSpawnZeit, Mathf.Max(minSpawnZeit, maxSpawnZeit)));

            if (!spawningEnabled || !GameManager.IsRoundActive)
            {
                continue;
            }

            SpawnSnack();
        }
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

        float x = UnityEngine.Random.Range(config.minX, config.maxX);
        obj.transform.position = new Vector3(x, config.spawnY, 0f);
        obj.transform.rotation = Quaternion.identity;

        if (obj.TryGetComponent(out Snack snack))
        {
            snack.Config = config;
        }

        obj.SetActive(true);
    }

    public void SpawnSnack()
    {
        Vector3 pos = new Vector3(UnityEngine.Random.Range(minX, maxX), spawnY, 0f);
        if (spawnZone != null)
        {
            spawnZone.position = pos;
        }

        if (arm != null && arm.position.y >= pos.y)
        {
            return;
        }

        GameObject snack = GetInactive(legacyPool);
        if (snack != null)
        {
            snack.transform.position = pos;
            snack.transform.rotation = Quaternion.identity;
            snack.SetActive(true);
        }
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

        foreach (GameObject obj in legacyPool)
        {
            if (obj != null)
            {
                obj.SetActive(false);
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
