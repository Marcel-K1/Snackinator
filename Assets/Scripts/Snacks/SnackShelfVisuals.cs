using System;
using System.Collections.Generic;
using UnityEngine;

public class SnackShelfVisuals : MonoBehaviour
{
    [Header("Calibrated Shelf Columns (World X)")]
    [SerializeField] private float[] columnXs = { -7.85f, -1.70f, 4.45f };

    [Header("Calibrated 5 Shelf Resting Heights (World Y)")]
    [SerializeField] private float[] shelfYs = { 13.55f, 8.55f, 3.45f, -1.60f, -6.70f };
    [SerializeField] private float globalShelfYOffset = 0f;

    [Header("Advancing Snack Animation (Visible Early -> Perspective Rail Glide -> Drop)")]
    [Min(0.4f)] [SerializeField] private float advanceDuration = 1.65f;
    [Range(0.2f, 0.85f)] [SerializeField] private float startScaleFactor = 0.46f;
    [SerializeField] private Vector2 startOffset = new Vector2(0f, 0.68f);
    [SerializeField] private float perspectiveConvergeX = 0.24f;
    [Range(0.2f, 1f)] [SerializeField] private float startBrightness = 0.62f;
    [SerializeField] private int previewSortingOrder = 3;

    [Header("Front-Edge Telegraph (Crisp Immediate Drop At Edge)")]
    [Range(0.75f, 0.98f)] [SerializeField] private float frontTeeterThreshold = 0.90f;
    [SerializeField] private float frontTeeterAngleDeg = 3.5f;
    [SerializeField] private float highValueThreshold = 10f;
    [SerializeField] private float highValueScalePulse = 1.07f;

    [Header("Queued Grayscale State (Full Vibrant Color On Drop)")]
    [SerializeField] private Material shelfGrayscaleMaterial;
    [Range(0f, 1f)] [SerializeField] private float queuedDesaturation = 0.92f;
    [Range(0.3f, 1f)] [SerializeField] private float queuedBrightness = 0.72f;
    [SerializeField] private bool dimPreviewGlowWhileQueued = true;

    private static readonly int DesatId = Shader.PropertyToID("_Desaturate");
    private static readonly int BrightId = Shader.PropertyToID("_Brightness");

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
    public float[] ShelfYs => shelfYs;
    public int ActiveAdvanceCount => activeItems.Count;

    public float SnapToNearestShelfY(float rawY)
    {
        if (shelfYs == null || shelfYs.Length == 0)
        {
            return rawY + globalShelfYOffset;
        }
        float best = shelfYs[0];
        float bestDist = Mathf.Abs(rawY - best);
        for (int i = 1; i < shelfYs.Length; i++)
        {
            float d = Mathf.Abs(rawY - shelfYs[i]);
            if (d < bestDist)
            {
                bestDist = d;
                best = shelfYs[i];
            }
        }
        return best + globalShelfYOffset;
    }

    public int GetClosestColumnIndex(float worldX)
    {
        if (columnXs == null || columnXs.Length == 0) return 0;
        int bestIdx = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < columnXs.Length; i++)
        {
            float d = Mathf.Abs(worldX - columnXs[i]);
            if (d < bestDist) { bestDist = d; bestIdx = i; }
        }
        return bestIdx;
    }

    public bool IsColumnFree(float spawnY, int colIdx)
    {
        if (columnXs == null || colIdx < 0 || colIdx >= columnXs.Length) return false;
        int shelfKey = Mathf.RoundToInt(SnapToNearestShelfY(spawnY) * 10f);
        return !occupiedSlots.Contains(shelfKey * 16 + colIdx);
    }

    public bool TryStartAdvance(SnackConfig config, Action<float, float> onComplete)
    {
        return TryStartAdvanceInColumn(config, -1, advanceDuration, onComplete);
    }

    public bool TryStartAdvanceInColumn(SnackConfig config, int preferredColumn, Action<float, float> onComplete)
    {
        return TryStartAdvanceInColumn(config, preferredColumn, advanceDuration, onComplete);
    }

    public bool TryStartAdvanceInColumn(SnackConfig config, int preferredColumn, float customDuration, Action<float, float> onComplete)
    {
        Color defaultTint = config != null ? config.tintColor : Color.white;
        return TryStartAdvanceInColumn(config, preferredColumn, customDuration, 1f, defaultTint, onComplete);
    }

    public bool TryStartAdvanceInColumn(SnackConfig config, int preferredColumn, float customDuration, float scaleMultiplier, Color variantTint, Action<float, float> onComplete)
    {
        if (config == null || config.prefab == null || columnXs == null || columnXs.Length == 0)
        {
            return false;
        }

        float targetY = SnapToNearestShelfY(config.spawnY);
        int shelfKey = Mathf.RoundToInt(targetY * 10f);
        int pickedCol = -1;

        if (preferredColumn >= 0 && preferredColumn < columnXs.Length)
        {
            int prefKey = shelfKey * 16 + preferredColumn;
            if (!occupiedSlots.Contains(prefKey)) pickedCol = preferredColumn;
        }

        if (pickedCol < 0)
        {
            var freeCols = new List<int>(columnXs.Length);
            for (int i = 0; i < columnXs.Length; i++)
            {
                if (!occupiedSlots.Contains(shelfKey * 16 + i)) freeCols.Add(i);
            }
            if (freeCols.Count == 0) return false;
            pickedCol = freeCols[UnityEngine.Random.Range(0, freeCols.Count)];
        }

        int slotKey = shelfKey * 16 + pickedCol;
        float x = columnXs[pickedCol];

        SpriteRenderer prefabSr = config.prefab.GetComponent<SpriteRenderer>();
        if (prefabSr == null || prefabSr.sprite == null) return false;

        GameObject go = GetPooledPreview();
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = prefabSr.sprite;
        sr.sortingLayerName = prefabSr.sortingLayerName;
        sr.sortingOrder = previewSortingOrder;
        if (shelfGrayscaleMaterial != null)
        {
            shelfGrayscaleMaterial.SetFloat(DesatId, queuedDesaturation);
            shelfGrayscaleMaterial.SetFloat(BrightId, queuedBrightness);
            sr.sharedMaterial = shelfGrayscaleMaterial;
        }
        else
        {
            sr.sharedMaterial = prefabSr.sharedMaterial;
        }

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
            duration = Mathf.Max(0.4f, customDuration > 0f ? customDuration : advanceDuration),
            targetScale = config.prefab.transform.localScale * Mathf.Clamp(scaleMultiplier, 0.4f, 2.0f),
            baseTint = variantTint,
            isHighlighted = highlight,
            obj = go,
            sr = sr,
            glowSr = glowSr,
            glowColor = glowCol,
            onComplete = onComplete
        };

        occupiedSlots.Add(slotKey);
        activeItems.Add(item);
        go.transform.rotation = Quaternion.identity;
        go.SetActive(true);
        ApplyItemProgress(item, 0f, 0f);
        return true;
    }

    private void Update()
    {
        if (activeItems.Count == 0) return;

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
            // Crisp steady rail advance with slight acceleration right off the front lip — NO lingering!
            float eased = Mathf.Pow(rawT, 1.15f);
            ApplyItemProgress(item, rawT, eased);

            // Instant unambiguous drop the very frame the snack arrives at the front edge!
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

    private void ApplyItemProgress(AdvancingItem item, float rawT, float eased)
    {
        // Perspective rail convergence: outer columns start slightly angled toward central vanishing X
        float vanishX = (columnXs != null && columnXs.Length >= 2) ? (columnXs[0] + columnXs[columnXs.Length - 1]) * 0.5f : -1.70f;
        float railBackShiftX = (vanishX - item.x) * perspectiveConvergeX * 0.22f;
        float posX = item.x + Mathf.Lerp(startOffset.x + railBackShiftX, 0f, eased);
        float posY = item.targetY + Mathf.Lerp(startOffset.y, 0f, eased);
        item.obj.transform.position = new Vector3(posX, posY, 0f);

        float scaleF = Mathf.Lerp(startScaleFactor, 1f, eased);
        float angleZ = 0f;

        if (rawT >= frontTeeterThreshold)
        {
            float teeterT = (rawT - frontTeeterThreshold) / Mathf.Max(0.01f, 1f - frontTeeterThreshold);
            angleZ = Mathf.Sin(teeterT * Mathf.PI * 3.5f) * frontTeeterAngleDeg * teeterT;
            scaleF *= Mathf.Lerp(1f, item.isHighlighted ? highValueScalePulse : 1.05f, teeterT);
        }

        item.obj.transform.localScale = item.targetScale * scaleF;
        item.obj.transform.localEulerAngles = new Vector3(0f, 0f, angleZ);

        float br = Mathf.Lerp(item.isHighlighted ? Mathf.Min(1f, startBrightness + 0.10f) : startBrightness, 1f, eased);
        float alpha = Mathf.Lerp(item.isHighlighted ? 0.80f : 0.72f, 1f, eased);
        // While queued in the shelf before dropping, stay clearly grayed-out/desaturated!
        if (shelfGrayscaleMaterial != null)
        {
            item.sr.color = new Color(br, br, br, alpha);
        }
        else
        {
            float gray = (item.baseTint.r * 0.299f + item.baseTint.g * 0.587f + item.baseTint.b * 0.114f) * br;
            item.sr.color = new Color(gray, gray, gray, alpha);
        }

        if (item.glowSr != null && item.glowSr.gameObject.activeSelf)
        {
            if (dimPreviewGlowWhileQueued)
            {
                item.glowSr.color = new Color(0.68f, 0.72f, 0.78f, item.glowColor.a * Mathf.Lerp(0.18f, 0.34f, eased));
            }
            else
            {
                Color gc = item.glowColor;
                gc.a = item.glowColor.a * Mathf.Lerp(0.55f, 1.0f, eased);
                item.glowSr.color = gc;
            }
        }
    }

    public void CancelAll()
    {
        for (int i = activeItems.Count - 1; i >= 0; i--)
        {
            if (activeItems[i]?.obj != null) ReturnToPool(activeItems[i].obj);
        }
        activeItems.Clear();
        occupiedSlots.Clear();
    }

    private GameObject GetPooledPreview()
    {
        while (previewPool.Count > 0)
        {
            GameObject pooled = previewPool.Pop();
            if (pooled != null) return pooled;
        }

        var go = new GameObject("AdvancingSnackPreview");
        go.transform.SetParent(transform, false);
        go.AddComponent<SpriteRenderer>();
        return go;
    }

    private void ReturnToPool(GameObject go)
    {
        if (go == null) return;
        go.transform.rotation = Quaternion.identity;
        go.SetActive(false);
        previewPool.Push(go);
    }
}
