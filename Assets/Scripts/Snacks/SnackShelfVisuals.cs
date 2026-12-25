using System;
using System.Collections.Generic;
using UnityEngine;

public class SnackShelfVisuals : MonoBehaviour
{
    [Header("Shelf Columns (World X)")]
    [SerializeField] private float[] columnXs = { -7.2f, -1.5f, 4.2f };

    [Header("Advancing Snack Animation (Small Back -> Full Front)")]
    [Min(0.2f)] [SerializeField] private float advanceDuration = 0.72f;
    [Range(0.1f, 0.8f)] [SerializeField] private float startScaleFactor = 0.28f;
    [SerializeField] private Vector2 startOffset = new Vector2(0f, 0.85f);
    [Range(0.1f, 1f)] [SerializeField] private float startBrightness = 0.42f;
    [SerializeField] private int previewSortingOrder = 3;

    [Header("Telegraph Highlight for High-Value & Bonus Items")]
    [SerializeField] private float highValueThreshold = 10f;
    [SerializeField] private float highValueScalePulse = 1.08f;

    private class AdvancingItem
    {
        public int slotKey;
        public float x;
        public float targetY;
        public float elapsed;
        public float duration;
        public Vector3 targetScale;
        public Color baseTint;
        public bool isHighlighted;
        public GameObject obj;
        public SpriteRenderer sr;
        public SpriteRenderer glowSr;
        public Color glowColor;
        public Action<float, float> onComplete;
    }

    private readonly List<AdvancingItem> activeItems = new List<AdvancingItem>();
    private readonly HashSet<int> occupiedSlots = new HashSet<int>();
    private readonly Stack<GameObject> previewPool = new Stack<GameObject>();

    public float[] ColumnXs => columnXs;
    public int ActiveAdvanceCount => activeItems.Count;

    public int GetClosestColumnIndex(float worldX)
    {
        if (columnXs == null || columnXs.Length == 0)
        {
            return 0;
        }
        int bestIdx = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < columnXs.Length; i++)
        {
            float d = Mathf.Abs(worldX - columnXs[i]);
            if (d < bestDist)
            {
                bestDist = d;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    public bool IsColumnFree(float spawnY, int colIdx)
    {
        if (columnXs == null || colIdx < 0 || colIdx >= columnXs.Length)
        {
            return false;
        }
        int shelfKey = Mathf.RoundToInt(spawnY * 10f);
        return !occupiedSlots.Contains(shelfKey * 16 + colIdx);
    }

    public bool TryStartAdvance(SnackConfig config, Action<float, float> onComplete)
    {
        return TryStartAdvanceInColumn(config, -1, onComplete);
    }

    public bool TryStartAdvanceInColumn(SnackConfig config, int preferredColumn, Action<float, float> onComplete)
    {
        if (config == null || config.prefab == null || columnXs == null || columnXs.Length == 0)
        {
            return false;
        }

        int shelfKey = Mathf.RoundToInt(config.spawnY * 10f);
        int pickedCol = -1;

        if (preferredColumn >= 0 && preferredColumn < columnXs.Length)
        {
            int prefKey = shelfKey * 16 + preferredColumn;
            if (!occupiedSlots.Contains(prefKey))
            {
                pickedCol = preferredColumn;
            }
        }

        if (pickedCol < 0)
        {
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
            pickedCol = freeCols[UnityEngine.Random.Range(0, freeCols.Count)];
        }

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

        // Matching emerald/crimson bonus glow telegraph during shelf advance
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
            glowSr.sprite = pgSr != null ? pgSr.sprite : null;
            glowSr.sortingLayerName = prefabSr.sortingLayerName;
            glowSr.sortingOrder = previewSortingOrder - 1;
            glowCol = prefabGlow.GlowColor;
        }
        else if (glowChild != null)
        {
            glowChild.gameObject.SetActive(false);
        }

        bool highlight = config.points >= highValueThreshold || config.itemType != SnackItemType.Regular || config.IsHazardItem;

        var item = new AdvancingItem
        {
            slotKey = slotKey,
            x = x,
            targetY = targetY,
            elapsed = 0f,
            duration = Mathf.Max(0.2f, advanceDuration),
            targetScale = config.prefab.transform.localScale,
            baseTint = config.tintColor,
            isHighlighted = highlight,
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
        if (item.isHighlighted && eased > 0.65f)
        {
            float pulseT = Mathf.Sin(((eased - 0.65f) / 0.35f) * Mathf.PI);
            scaleF *= Mathf.Lerp(1f, highValueScalePulse, pulseT);
        }
        item.obj.transform.localScale = item.targetScale * scaleF;

        float br = Mathf.Lerp(item.isHighlighted ? Mathf.Min(1f, startBrightness + 0.16f) : startBrightness, 1f, eased);
        float alpha = Mathf.Lerp(item.isHighlighted ? 0.62f : 0.48f, 1f, eased);
        item.sr.color = new Color(item.baseTint.r * br, item.baseTint.g * br, item.baseTint.b * br, alpha);

        if (item.glowSr != null && item.glowSr.gameObject.activeSelf)
        {
            Color gc = item.glowColor;
            gc.a = item.glowColor.a * Mathf.Lerp(0.45f, 1.0f, eased);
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
