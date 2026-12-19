using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuRainSpawner : MonoBehaviour
{
    public static readonly List<Rigidbody2D> ActiveBodies = new List<Rigidbody2D>();

    [Header("Welche Snacks sollen fallen & sich stapeln?")]
    [SerializeField] private GameObject[] menuSnackPrefabs;

    [Header("Spawn-Bereich (World Space)")]
    [SerializeField] private float minX = -4.2f;
    [SerializeField] private float maxX = 4.2f;
    [SerializeField] private float spawnY = 10.6f;
    [SerializeField] private float recycleBelowY = -13.0f;

    [Header("Pooling & Tempo")]
    [Min(1)] [SerializeField] private int maxSnacks = 26;
    [Min(0.1f)] [SerializeField] private float spawnInterval = 0.55f;
    [SerializeField] private int initialBurstCount = 5;

    [Header("Physik (langsames Fallen & Stapeln)")]
    [SerializeField] private float gravityScale = 0.38f;
    [SerializeField] private float linearDamping = 0.42f;
    [SerializeField] private float angularDamping = 0.55f;
    [SerializeField] private float initialSpinRange = 35f;

    private readonly List<GameObject> pool = new List<GameObject>();
    private readonly List<Rigidbody2D> poolBodies = new List<Rigidbody2D>();
    private int nextToActivate;

    public int ActiveCount => ActiveBodies.Count;

    private void Start()
    {
        ActiveBodies.Clear();

        if (menuSnackPrefabs == null || menuSnackPrefabs.Length == 0)
        {
            return;
        }

        BuildPool();
        StartCoroutine(RainRoutine());
    }

    private void OnDestroy()
    {
        ActiveBodies.Clear();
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

            if (obj.TryGetComponent(out Rigidbody2D rb))
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = gravityScale;
                rb.linearDamping = linearDamping;
                rb.angularDamping = angularDamping;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
                poolBodies.Add(rb);
            }
            else
            {
                poolBodies.Add(null);
            }

            pool.Add(obj);
        }
    }

    private IEnumerator RainRoutine()
    {
        int burst = Mathf.Clamp(initialBurstCount, 0, pool.Count);
        for (int i = 0; i < burst; i++)
        {
            ActivateNext(spawnY - i * 1.1f);
        }

        while (nextToActivate < pool.Count)
        {
            yield return new WaitForSeconds(spawnInterval);
            ActivateNext(spawnY);
        }
    }

    private void ActivateNext(float y)
    {
        if (nextToActivate >= pool.Count)
        {
            return;
        }

        int idx = nextToActivate++;
        GameObject obj = pool[idx];
        Rigidbody2D rb = poolBodies[idx];

        if (obj == null)
        {
            return;
        }

        PlaceAtTop(obj, rb, y);
        obj.SetActive(true);

        if (rb != null && !ActiveBodies.Contains(rb))
        {
            ActiveBodies.Add(rb);
        }
    }

    private void Update()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            GameObject obj = pool[i];
            if (obj != null && obj.activeSelf && obj.transform.position.y < recycleBelowY)
            {
                PlaceAtTop(obj, poolBodies[i], spawnY);
            }
        }
    }

    private void PlaceAtTop(GameObject obj, Rigidbody2D rb, float y)
    {
        obj.transform.position = new Vector3(Random.Range(minX, maxX), y, 0f);
        obj.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.6f, -0.1f));
            rb.angularVelocity = Random.Range(-initialSpinRange, initialSpinRange);
            rb.WakeUp();
        }
    }
}
