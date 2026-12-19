using System.Collections.Generic;
using UnityEngine;

public class SnackShelfVisuals : MonoBehaviour
{
    [Header("Shelf Layout (World Space)")]
    [SerializeField] private float[] columnXs = { -7.0f, -1.9f, 3.2f };
    [Min(2)] [SerializeField] private int depthCount = 3;
    [SerializeField] private Vector2 depthOffsetStep = new Vector2(0f, 0.52f);
    [SerializeField] private float[] depthScales = { 0.82f, 0.64f, 0.48f };
    [SerializeField] private float[] depthBrightness = { 0.95f, 0.66f, 0.42f };
    [SerializeField] private int baseSortingOrder = -3;
    [SerializeField] private float advanceDuration = 0.36f;

    private class ColumnState
    {
        public float x;
        public float baseY;
        public Transform[] slots;
        public SpriteRenderer[] renderers;
        public Vector3 baseItemScale;
        public float advanceTimer; // > 0 means sliding forward from back to front
    }

    private readonly Dictionary<SnackConfig, List<ColumnState>> shelfColumns = new Dictionary<SnackConfig, List<ColumnState>>();

    public float[] ColumnXs => columnXs;

    public void InitializeShelves(List<SnackConfig> configs)
    {
        ClearExisting();
        if (configs == null || columnXs == null || columnXs.Length == 0)
        {
            return;
        }

        int levels = Mathf.Clamp(depthCount, 2, 3);

        for (int i = 0; i < configs.Count; i++)
        {
            SnackConfig cfg = configs[i];
            if (cfg == null || cfg.prefab == null || cfg.itemType != SnackItemType.Regular || cfg.isHazard)
            {
                continue;
            }

            SpriteRenderer prefabSr = cfg.prefab.GetComponent<SpriteRenderer>();
            if (prefabSr == null || prefabSr.sprite == null)
            {
                continue;
            }

            var cols = new List<ColumnState>(columnXs.Length);
            Vector3 prefabScale = cfg.prefab.transform.localScale;
            string sortingLayer = prefabSr.sortingLayerName;

            for (int c = 0; c < columnXs.Length; c++)
            {
                var state = new ColumnState
                {
                    x = columnXs[c],
                    baseY = cfg.spawnY,
                    baseItemScale = prefabScale,
                    slots = new Transform[levels],
                    renderers = new SpriteRenderer[levels],
                    advanceTimer = 0f
                };

                for (int d = 0; d < levels; d++)
                {
                    var slotObj = new GameObject($"Shelf_{cfg.snackId}_C{c}_D{d}");
                    slotObj.transform.SetParent(transform, false);

                    var sr = slotObj.AddComponent<SpriteRenderer>();
                    sr.sprite = prefabSr.sprite;
                    sr.sortingLayerName = sortingLayer;
                    sr.sortingOrder = baseSortingOrder - d;

                    state.slots[d] = slotObj.transform;
                    state.renderers[d] = sr;
                }

                ApplyColumnTransforms(state, 1f, cfg.tintColor);
                cols.Add(state);
            }

            shelfColumns[cfg] = cols;
        }
    }

    public bool TryPickColumnAndAdvance(SnackConfig cfg, out float spawnX)
    {
        spawnX = cfg != null ? Random.Range(cfg.minX, cfg.maxX) : 0f;
        if (cfg == null || !shelfColumns.TryGetValue(cfg, out List<ColumnState> cols) || cols.Count == 0)
        {
            return false;
        }

        int colIdx = Random.Range(0, cols.Count);
        ColumnState col = cols[colIdx];
        spawnX = col.x;
        col.advanceTimer = advanceDuration;
        ApplyColumnTransforms(col, 0f, cfg.tintColor);
        return true;
    }

    private void Update()
    {
        if (shelfColumns.Count == 0)
        {
            return;
        }

        float dt = Time.deltaTime;
        foreach (var kv in shelfColumns)
        {
            SnackConfig cfg = kv.Key;
            Color tint = cfg != null ? cfg.tintColor : Color.white;
            List<ColumnState> cols = kv.Value;

            for (int i = 0; i < cols.Count; i++)
            {
                ColumnState col = cols[i];
                if (col.advanceTimer <= 0f)
                {
                    continue;
                }

                col.advanceTimer = Mathf.Max(0f, col.advanceTimer - dt);
                float t = 1f - (col.advanceTimer / Mathf.Max(0.01f, advanceDuration));
                float eased = t * t * (3f - 2f * t); // SmoothStep
                ApplyColumnTransforms(col, eased, tint);
            }
        }
    }

    private void ApplyColumnTransforms(ColumnState col, float progress, Color baseTint)
    {
        int levels = col.slots.Length;
        for (int d = 0; d < levels; d++)
        {
            // When progress=0, slot d starts at depth d+1 (back) and slides forward to depth d!
            float depthF = Mathf.Lerp(d + 1, d, progress);

            Vector3 targetPos = new Vector3(
                col.x + depthOffsetStep.x * depthF,
                col.baseY + depthOffsetStep.y * depthF,
                0f);
            col.slots[d].position = targetPos;

            float s0 = depthScales[Mathf.Clamp(d, 0, depthScales.Length - 1)];
            float s1 = depthScales[Mathf.Clamp(d + 1, 0, depthScales.Length - 1)];
            float sc = Mathf.Lerp(s1, s0, progress);
            col.slots[d].localScale = col.baseItemScale * sc;

            float b0 = depthBrightness[Mathf.Clamp(d, 0, depthBrightness.Length - 1)];
            float b1 = depthBrightness[Mathf.Clamp(d + 1, 0, depthBrightness.Length - 1)];
            float br = Mathf.Lerp(b1, b0, progress);

            // Fade in the rearmost replenishing snack smoothly
            float alpha = (d == levels - 1) ? Mathf.Lerp(0.15f, 1f, progress) : 1f;
            col.renderers[d].color = new Color(baseTint.r * br, baseTint.g * br, baseTint.b * br, alpha);
        }
    }

    private void ClearExisting()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
        shelfColumns.Clear();
    }
}
