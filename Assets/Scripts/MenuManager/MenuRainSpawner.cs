using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuRainSpawner : MonoBehaviour
{
    [Header("Welche Snacks sollen fallen?")]
    [SerializeField] private GameObject[] menuSnackPrefabs;

    [Header("Spawn-Bereich (oben im Bild)")]
    [SerializeField] private float minX = -2.5f;
    [SerializeField] private float maxX = 2.5f;
    [SerializeField] private float spawnY = 6f;
    [SerializeField] private float recycleY = -12f;

    [Header("Zeit & Limits")]
    [SerializeField] private float startIntervall = 1.2f;
    [SerializeField] private float minIntervall = 0.25f;
    [SerializeField] private int maxSnacks = 24;

    private readonly List<GameObject> spawnedSnacks = new List<GameObject>();

    private void Start()
    {
        if (menuSnackPrefabs == null || menuSnackPrefabs.Length == 0)
        {
            return;
        }
        StartCoroutine(RainRoutine());
    }

    private void Update()
    {
        for (int i = 0; i < spawnedSnacks.Count; i++)
        {
            GameObject snack = spawnedSnacks[i];
            if (snack != null && snack.activeSelf && snack.transform.position.y < recycleY)
            {
                snack.transform.position = new Vector3(Random.Range(minX, maxX), spawnY, 0f);
                snack.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                if (snack.TryGetComponent(out Rigidbody2D rb))
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = Random.Range(-60f, 60f);
                }
            }
        }
    }

    private IEnumerator RainRoutine()
    {
        float currentInterval = startIntervall;

        while (spawnedSnacks.Count < maxSnacks)
        {
            int randomIndex = Random.Range(0, menuSnackPrefabs.Length);
            GameObject prefabToSpawn = menuSnackPrefabs[randomIndex];
            if (prefabToSpawn != null)
            {
                Vector3 spawnPos = new Vector3(Random.Range(minX, maxX), spawnY, 0f);
                Quaternion randomRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                GameObject obj = Instantiate(prefabToSpawn, spawnPos, randomRotation, transform);
                spawnedSnacks.Add(obj);
            }

            yield return new WaitForSeconds(currentInterval);

            if (currentInterval > minIntervall)
            {
                currentInterval = Mathf.Max(minIntervall, currentInterval - 0.05f);
            }
        }
    }
}
