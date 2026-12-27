using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuRainSpawner : MonoBehaviour
{
    public static readonly List<Rigidbody2D> ActiveBodies = new List<Rigidbody2D>();
    public static readonly List<MenuFallingSnack> ActiveSnacks = new List<MenuFallingSnack>();

    [Header("Welche Snacks sollen einzeln fallen & sich stapeln?")]
    [SerializeField] private GameObject[] menuSnackPrefabs;

    [Header("Spawn-Bereich (World Space)")]
    [SerializeField] private float minX = -4.3f;
    [SerializeField] private float maxX = 4.3f;
    [SerializeField] private float spawnY = 10.6f;
    [SerializeField] private float recycleBelowY = -13.0f;

    [Header("Pooling & stark variierende Intervalle")]
    [Min(1)] [SerializeField] private int maxSnacks = 26;
    [Min(0.15f)] [SerializeField] private float minSpawnInterval = 0.45f;
    [Min(0.25f)] [SerializeField] private float maxSpawnInterval = 2.55f;
    [SerializeField] private int initialBurstCount = 0;
    [SerializeField] private float maxStackRecycleAge = 22f;

    [Header("Variierende Fallgeschwindigkeiten (Physik)")]
    [Min(0.1f)] [SerializeField] private float minGravityScale = 0.24f;
    [Min(0.15f)] [SerializeField] private float maxGravityScale = 0.88f;
    [SerializeField] private float initialHorizontalDrift = 0.75f;
    [SerializeField] private float linearDamping = 0.36f;
    [SerializeField] private float angularDamping = 0.50f;
    [SerializeField] private float initialSpinRange = 48f;

    [Header("Snack Size & Color Variation (Inspector)")]
    [Range(0.5f, 1.1f)] [SerializeField] private float minScaleMultiplier = 0.72f;
    [Range(0.75f, 1.25f)] [SerializeField] private float maxScaleMultiplier = 0.98f;
    [SerializeField] private bool enableColorVariation = true;
    [Range(0f, 1f)] [SerializeField] private float colorVariationStrength = 0.42f;
    [SerializeField] private Color[] colorVariationPalette =
    {
        Color.white,
        new Color(1.000f, 0.360f, 0.680f, 1f), // Berry Pink
        new Color(1.000f, 0.820f, 0.280f, 1f), // Citrus Gold
        new Color(0.280f, 0.880f, 1.000f, 1f), // Electric Cyan
        new Color(0.320f, 0.960f, 0.740f, 1f), // Neon Mint
        new Color(1.000f, 0.520f, 0.260f, 1f), // Tangerine Coral
        new Color(0.760f, 0.480f, 1.000f, 1f), // Violet Pop
    };

    private readonly List<GameObject> pool = new List<GameObject>();
    private readonly List<Rigidbody2D> poolBodies = new List<Rigidbody2D>();
    private readonly List<MenuFallingSnack> poolSnacks = new List<MenuFallingSnack>();
    private readonly List<SpriteRenderer> poolRenderers = new List<SpriteRenderer>();
    private bool isPausedForSubmenu;

    public int ActiveCount => ActiveBodies.Count;
    public float MinScaleMultiplier => minScaleMultiplier;
    public float MaxScaleMultiplier => maxScaleMultiplier;
    public bool EnableColorVariation => enableColorVariation;

    private void Start()
    {
        ActiveBodies.Clear();
        ActiveSnacks.Clear();
        MenuBackgroundPause.OnPauseChanged += HandlePauseChanged;
        isPausedForSubmenu = MenuBackgroundPause.IsPaused;

        if (menuSnackPrefabs == null || menuSnackPrefabs.Length == 0)
        {
            return;
        }

        BuildPool();
        StartCoroutine(RainRoutine());
        if (isPausedForSubmenu)
        {
            ApplyPausedVisibility(true);
        }
    }

    private void OnDestroy()
    {
        MenuBackgroundPause.OnPauseChanged -= HandlePauseChanged;
        ActiveBodies.Clear();
        ActiveSnacks.Clear();
    }

    private void HandlePauseChanged(bool paused)
    {
        isPausedForSubmenu = paused;
        ApplyPausedVisibility(paused);
    }

    private void ApplyPausedVisibility(bool paused)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] == null) continue;
            if (i < poolBodies.Count && poolBodies[i] != null)
            {
                poolBodies[i].simulated = !paused;
            }
            if (i < poolRenderers.Count && poolRenderers[i] != null)
            {
                poolRenderers[i].enabled = !paused;
            }
        }
    }

    private void BuildPool()
    {
        for (int i = 0; i < maxSnacks; i++)
        {
            GameObject prefab = menuSnackPrefabs[i % menuSnackPrefabs.Length];
            if (prefab == null)
            {
                continue;
            }

            GameObject obj = Instantiate(prefab, transform);
            obj.SetActive(false);

            Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = Random.Range(minGravityScale, Mathf.Max(minGravityScale, maxGravityScale));
                rb.linearDamping = linearDamping;
                rb.angularDamping = angularDamping;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
            }

            MenuFallingSnack mfs = obj.GetComponent<MenuFallingSnack>();
            if (mfs == null)
            {
                mfs = obj.AddComponent<MenuFallingSnack>();
            }
            mfs.Owner = this;

            pool.Add(obj);
            poolBodies.Add(rb);
            poolSnacks.Add(mfs);
            poolRenderers.Add(obj.GetComponent<SpriteRenderer>());
        }
    }

    private IEnumerator RainRoutine()
    {
        for (int i = 0; i < Mathf.Clamp(initialBurstCount, 0, pool.Count); i++)
        {
            SpawnSingleFromPool(spawnY - i * 1.4f);
        }

        while (true)
        {
            if (isPausedForSubmenu || MenuBackgroundPause.IsPaused)
            {
                yield return null;
                continue;
            }

            if (!SpawnSingleFromPool(spawnY))
            {
                RecycleOldestGroundedSnack();
            }

            // Strongly varied intervals: occasional quick flurry vs calm pause
            float wait;
            if (Random.value < 0.28f)
            {
                wait = Random.Range(minSpawnInterval, Mathf.Lerp(minSpawnInterval, maxSpawnInterval, 0.30f));
            }
            else
            {
                wait = Random.Range(minSpawnInterval, Mathf.Max(minSpawnInterval, maxSpawnInterval));
            }

            yield return new WaitForSeconds(wait);
        }
    }

    private bool SpawnSingleFromPool(float y)
    {
        int inactiveIdx = -1;
        int start = Random.Range(0, pool.Count);
        for (int i = 0; i < pool.Count; i++)
        {
            int idx = (start + i) % pool.Count;
            if (pool[idx] != null && !pool[idx].activeSelf)
            {
                inactiveIdx = idx;
                break;
            }
        }

        if (inactiveIdx < 0)
        {
            return false;
        }

        ActivateSnackAt(inactiveIdx, y);
        return true;
    }

    private void RecycleOldestGroundedSnack()
    {
        int oldestIdx = -1;
        float oldestAge = float.MinValue;
        float now = Time.unscaledTime;

        for (int i = 0; i < poolSnacks.Count; i++)
        {
            MenuFallingSnack mfs = poolSnacks[i];
            if (mfs == null || !mfs.gameObject.activeSelf || !mfs.HasTouchedGround)
            {
                continue;
            }
            float age = now - mfs.SpawnTimestamp;
            if (age >= maxStackRecycleAge && age > oldestAge)
            {
                oldestAge = age;
                oldestIdx = i;
            }
        }

        if (oldestIdx >= 0)
        {
            ActivateSnackAt(oldestIdx, spawnY);
        }
    }

    private void ActivateSnackAt(int idx, float y)
    {
        GameObject obj = pool[idx];
        Rigidbody2D rb = poolBodies[idx];
        MenuFallingSnack mfs = poolSnacks[idx];

        PlaceAtTop(obj, rb, mfs, y);
        obj.SetActive(true);

        if (rb != null && !ActiveBodies.Contains(rb))
        {
            ActiveBodies.Add(rb);
        }
        if (mfs != null && !ActiveSnacks.Contains(mfs))
        {
            ActiveSnacks.Add(mfs);
        }
    }

    public void RecycleSnack(MenuFallingSnack snack)
    {
        if (snack == null)
        {
            return;
        }

        ActiveSnacks.Remove(snack);
        if (snack.Body != null)
        {
            ActiveBodies.Remove(snack.Body);
        }
        snack.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (isPausedForSubmenu || MenuBackgroundPause.IsPaused) return;

        for (int i = 0; i < pool.Count; i++)
        {
            GameObject obj = pool[i];
            if (obj != null && obj.activeSelf && obj.transform.position.y < recycleBelowY)
            {
                PlaceAtTop(obj, poolBodies[i], poolSnacks[i], spawnY);
            }
        }
    }

    private void PlaceAtTop(GameObject obj, Rigidbody2D rb, MenuFallingSnack mfs, float y)
    {
        obj.transform.position = new Vector3(Random.Range(minX, maxX), y, 0f);
        obj.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-42f, 42f));

        float customGravity = Random.Range(minGravityScale, Mathf.Max(minGravityScale, maxGravityScale));

        if (mfs != null)
        {
            float scaleMult = Random.Range(minScaleMultiplier, Mathf.Max(minScaleMultiplier, maxScaleMultiplier));
            Color variantTint = Color.white;
            if (enableColorVariation && colorVariationPalette != null && colorVariationPalette.Length > 0)
            {
                Color pick = colorVariationPalette[Random.Range(0, colorVariationPalette.Length)];
                variantTint = Color.Lerp(Color.white, pick, colorVariationStrength);
                variantTint.a = 1f;
            }
            mfs.ResetForDrop();
            mfs.ApplySpawnVariation(scaleMult, variantTint);
            mfs.ConfigureDropPhysics(customGravity);
        }

        if (rb != null)
        {
            rb.gravityScale = customGravity;
            rb.linearVelocity = new Vector2(
                Random.Range(-initialHorizontalDrift, initialHorizontalDrift),
                Random.Range(-1.2f, -0.1f));
            rb.angularVelocity = Random.Range(-initialSpinRange, initialSpinRange);
            rb.WakeUp();
        }
    }
}
