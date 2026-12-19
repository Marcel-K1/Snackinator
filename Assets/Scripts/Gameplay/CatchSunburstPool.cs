using System.Collections.Generic;
using UnityEngine;

public class CatchSunburstPool : MonoBehaviour
{
    public static CatchSunburstPool Instance { get; private set; }

    [Header("Sunburst Visual")]
    [SerializeField] private Sprite sunburstSprite;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 7;

    [Header("Animation Tuning")]
    [Min(1)] [SerializeField] private int poolSize = 12;
    [Min(0.15f)] [SerializeField] private float duration = 0.58f;
    [SerializeField] private float rotationSpeedDeg = 58f;
    [SerializeField] private float startScale = 0.35f;
    [SerializeField] private float endScale = 1.30f;

    [Header("Palette")]
    [SerializeField] private Color regularColor = new Color(1f, 0.90f, 0.22f, 0.95f);
    [SerializeField] private Color powerUpColor = new Color(1f, 0.96f, 0.45f, 1f);
    [SerializeField] private Color hazardColor = new Color(1f, 0.45f, 0.16f, 0.85f);

    private class RayItem
    {
        public GameObject go;
        public Transform tr;
        public SpriteRenderer sr;
        public Color baseColor;
        public float elapsed;
        public float scaleMult;
        public float spinDir;
        public bool active;
    }

    private readonly List<RayItem> pool = new List<RayItem>();

    public Color RegularColor => regularColor;
    public Color PowerUpColor => powerUpColor;
    public Color HazardColor => hazardColor;

    private void Awake()
    {
        Instance = this;
        BuildPool();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void BuildPool()
    {
        var container = new GameObject("SunburstPool");
        container.transform.SetParent(transform, false);

        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject($"Sunburst_{i}");
            go.transform.SetParent(container.transform, false);
            go.SetActive(false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sunburstSprite;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;

            pool.Add(new RayItem
            {
                go = go,
                tr = go.transform,
                sr = sr,
                active = false
            });
        }
    }

    public void SpawnAt(Vector3 worldPos, Color color, float scaleMultiplier = 1f)
    {
        if (sunburstSprite == null)
        {
            return;
        }

        RayItem item = GetInactive();
        if (item == null)
        {
            return;
        }

        item.active = true;
        item.elapsed = 0f;
        item.baseColor = color;
        item.scaleMult = Mathf.Max(0.4f, scaleMultiplier);
        item.spinDir = Random.value < 0.5f ? 1f : -1f;

        item.tr.position = new Vector3(worldPos.x, worldPos.y, 0f);
        item.tr.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        item.tr.localScale = Vector3.one * (startScale * item.scaleMult);
        item.sr.color = color;
        item.go.SetActive(true);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < pool.Count; i++)
        {
            RayItem item = pool[i];
            if (!item.active)
            {
                continue;
            }

            item.elapsed += dt;
            float t = Mathf.Clamp01(item.elapsed / Mathf.Max(0.15f, duration));
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            // Smooth scale + calm controlled spin
            float s = Mathf.Lerp(startScale, endScale, easeOut) * item.scaleMult;
            item.tr.localScale = new Vector3(s, s, 1f);
            item.tr.Rotate(0f, 0f, rotationSpeedDeg * item.spinDir * dt);

            // Smooth alpha fade-out (no harsh flash)
            Color c = item.baseColor;
            float fadeIn = Mathf.Clamp01(t / 0.14f);
            float fadeOut = t < 0.35f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.35f) / 0.65f);
            c.a = item.baseColor.a * fadeIn * fadeOut;
            item.sr.color = c;

            if (t >= 1f)
            {
                item.active = false;
                item.go.SetActive(false);
            }
        }
    }

    private RayItem GetInactive()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].active)
            {
                return pool[i];
            }
        }
        return pool.Count > 0 ? pool[0] : null;
    }
}
