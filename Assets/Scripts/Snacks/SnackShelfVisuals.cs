using System;
using System.Collections.Generic;
using UnityEngine;

public class SnackShelfVisuals : MonoBehaviour
{
    [Header("Shelf Columns (World X)")]
    [SerializeField] private float[] columnXs = { -7.54f, -1.50f, 4.54f };

    [Header("Advancing Snack Animation (Small Back -> Full Front)")]
    [Min(0.2f)] [SerializeField] private float advanceDuration = 0.78f;
    [Range(0.1f, 0.8f)] [SerializeField] private float startScaleFactor = 0.24f;
    [SerializeField] private Vector2 startOffset = new Vector2(0f, 0.88f);
    [Range(0.1f, 1f)] [SerializeField] private float startBrightness = 0.34f;
    [SerializeField] private int previewSortingOrder = 3;

    private class AdvancingItem
    {
        public int slotKey;
        public float x;
        public float targetY;
        public float elapsed;
        public float duration;
        public Vector3 targetScale;
        public Color baseTint;
        public GameObject obj;
        public SpriteRenderer sr;
        public SpriteRenderer glowSr;
        public Color glowColor;
        public Action<float, float> onComplete;
    }

    private readonly List<AdvancingItem> activeItems = new List<AdvancingItem>();
    private readonly HashSet<int> occupiedSlots = new HashSet<int>();
    private readonly Stack<GameObject> previewPool = new Stack<GameObject>();
    private Sprite glowSprite;

    public float[] ColumnXs => columnXs;
    public int ActiveAdvanceCount => activeItems.Count;

    private void Awake()
    {
        // Load glow sprite fallback from existing bonus prefabs if needed later
    }

    public bool TryStartAdvance(SnackConfig config, Action<float, float> onComplete)
    {
        if (config == null || config.prefab == null || columnXs == null || columnXs.Length == 0)
        {
            return false;
        }

        int shelfKey = Mathf.RoundToInt(config.spawnY * 10f);
        var freeCols = new List<int>(columnXs.Length);
        for (int i = 0; i < columnXs.Length; i++)
        {
            int key = shelfKey * 16 + i;
            if (!occupiedSlots.Contains(key))
            {
                freeCols.Add(i);
            }
        }

        if (freeCols.Count == 0)
        {
            return false;
        }

        int pickedCol = freeCols[UnityEngine.Random.Range(0, freeCols.Count)];
        int slotKey = shelfKey * 16 + pickedCol;
        float x = columnXs[pickedCol];
        float targetY = config.spawnY;

        SpriteRenderer prefabSr = config.prefab.GetComponent<SpriteRenderer>();
        if (prefabSr == null || prefabSr.sprite == null)
        {
            return false;
        }

        GameObject go = GetPooledPreview();
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = prefabSr.sprite;
        sr.sortingLayerName = prefabSr.sortingLayerName;
        sr.sortingOrder = previewSortingOrder;

        // Optional bonus glow preview matching real item aura!
        Transform glowChild = go.transform.Find("PreviewGlow");
        SpriteRenderer glowSr = null;
        Color glowCol = Color.clear;
        BonusItemGlow prefabGlow = config.prefab.GetComponentInChildren<BonusItemGlow>(true);
        if (prefabGlow != null)
        {
            SpriteRenderer pgSr = prefabGlow.GetComponent<SpriteRenderer>();
            if (glowChild == null)
            {
                var gc = new GameObject("PreviewGlow");
                gc.transform.SetParent(go.transform, false);
                glowChild = gc.transform;
                glowChild.gameObject.AddComponent<SpriteRenderer>();
            }
            glowChild.gameObject.SetActive(true);
            glowChild.localPosition = Vector3.zero;
            glowChild.localScale = prefabGlow.transform.localScale;
            glowSr = glowChild.GetComponent<SpriteRenderer>();
            glowSr.sprite = pgSr != null ? pgSr.sprite : glowSprite;
            glowSr.sortingLayerName = prefabSr.sortingLayerName;
            glowSr.sortingOrder = previewSortingOrder - 1;
            glowCol = prefabGlow.GlowColor;
        }
        else if (glowChild != null)
        {
            glowChild.gameObject.SetActive(false);
        }

        var item = new AdvancingItem
        {
            slotKey = slotKey,
            x = x,
            targetY = targetY,
            elapsed = 0f,
            duration = Mathf.Max(0.2f, advanceDuration),
            targetScale = config.prefab.transform.localScale,
            baseTint = config.tintColor,
            obj = go,
            sr = sr,
            glowSr = glowSr,
            glowColor = glowCol,
            onComplete = onComplete
        };

        occupiedSlots.Add(slotKey);
        activeItems.Add(item);
        go.SetActive(true);
        ApplyItemProgress(item, 0f);
        return true;
    }

    private void Update()
    {
        if (activeItems.Count == 0)
        {
            return;
        }

        float dt = Time.deltaTime;
        for (int i = activeItems.Count - 1; i >= 0; i--)
        {
            AdvancingItem item = activeItems[i];
            if (item == null || item.obj == null)
            {
                if (item != null) occupiedSlots.Remove(item.slotKey);
                activeItems.RemoveAt(i);
                continue;
            }

            item.elapsed += dt;
            float rawT = Mathf.Clamp01(item.elapsed / item.duration);
            // Smooth EaseOutCubic: smoothly emerges from the back toward the viewer!
            float inv = 1f - rawT;
            float eased = 1f - inv * inv * inv;
            ApplyItemProgress(item, eased);

            if (rawT >= 1f)
            {
                float fx = item.x;
                float fy = item.targetY;
                Action<float, float> cb = item.onComplete;

                occupiedSlots.Remove(item.slotKey);
                activeItems.RemoveAt(i);
                ReturnToPool(item.obj);

                cb?.Invoke(fx, fy);
            }
        }
    }

    private void ApplyItemProgress(AdvancingItem item, float eased)
    {
        float posX = item.x + Mathf.Lerp(startOffset.x, 0f, eased);
        float posY = item.targetY + Mathf.Lerp(startOffset.y, 0f, eased);
        item.obj.transform.position = new Vector3(posX, posY, 0f);

        float scaleF = Mathf.Lerp(startScaleFactor, 1f, eased);
        item.obj.transform.localScale = item.targetScale * scaleF;

        float br = Mathf.Lerp(startBrightness, 1f, eased);
        float alpha = Mathf.Lerp(0.42f, 1f, eased);
        item.sr.color = new Color(item.baseTint.r * br, item.baseTint.g * br, item.baseTint.b * br, alpha);

        if (item.glowSr != null && item.glowSr.gameObject.activeSelf)
        {
            Color gc = item.glowColor;
            gc.a = item.glowColor.a * Mathf.Lerp(0.25f, 0.95f, eased);
            item.glowSr.color = gc;
        }
    }

    public void CancelAll()
    {
        for (int i = activeItems.Count - 1; i >= 0; i--)
        {
            if (activeItems[i]?.obj != null)
            {
                ReturnToPool(activeItems[i].obj);
            }
        }
        activeItems.Clear();
        occupiedSlots.Clear();
    }

    private GameObject GetPooledPreview()
    {
        while (previewPool.Count > 0)
        {
            GameObject pooled = previewPool.Pop();
            if (pooled != null)
            {
                return pooled;
            }
        }

        var go = new GameObject("AdvancingSnackPreview");
        go.transform.SetParent(transform, false);
        go.AddComponent<SpriteRenderer>();
        return go;
    }

    private void ReturnToPool(GameObject go)
    {
        if (go == null)
        {
            return;
        }
        go.SetActive(false);
        previewPool.Push(go);
    }
}
