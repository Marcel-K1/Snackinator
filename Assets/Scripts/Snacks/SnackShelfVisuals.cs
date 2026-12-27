using System;
using System.Collections.Generic;
using UnityEngine;

public class SnackShelfVisuals : MonoBehaviour
{
    public enum ShelfPreviewPhase
    {
        Advancing,
        PoppingOut
    }

    [Header("Calibrated Shelf Columns (World X)")]
    [SerializeField] private float[] columnXs = { -7.85f, -1.70f, 4.45f };

    [Header("Calibrated 5 Shelf Resting Heights (World Y)")]
    [SerializeField] private float[] shelfYs = { 13.55f, 8.55f, 3.45f, -1.60f, -6.70f };
    [SerializeField] private float globalShelfYOffset = 0f;

    [Header("Advancing Hologram Snack Animation (Visible Early -> Perspective Rail Glide)")]
    [Min(0.4f)] [SerializeField] private float advanceDuration = 1.65f;
    [Range(0.2f, 0.85f)] [SerializeField] private float startScaleFactor = 0.48f;
    [SerializeField] private Vector2 startOffset = new Vector2(0f, 0.68f);
    [SerializeField] private float perspectiveConvergeX = 0.24f;
    [Range(0.2f, 1f)] [SerializeField] private float startBrightness = 0.85f;
    [SerializeField] private int previewSortingOrder = 3;

    [Header("Pop-Out Fill Animation (Transparent Neon Outline -> Full Texture -> Drop)")]
    [Min(0.10f)] [SerializeField] private float popOutDuration = 0.24f;
    [Range(1.05f, 1.45f)] [SerializeField] private float popOutScaleOvershoot = 1.22f;
    [Range(0.02f, 0.45f)] [SerializeField] private float queuedInnerAlpha = 0.14f;
    [Range(1.0f, 6.0f)] [SerializeField] private float outlineWidthPx = 3.2f;
    [Range(1.0f, 3.2f)] [SerializeField] private float outlineGlowBoost = 1.95f;
    [SerializeField] private Material shelfGrayscaleMaterial;
    [SerializeField] private Color bonusOutlineColor = new Color(0.235f, 0.902f, 0.478f, 1f);  // #3CE67A Semantic Green
    [SerializeField] private Color hazardOutlineColor = new Color(1.000f, 0.161f, 0.290f, 1f); // #FF294A Signal Red
    [SerializeField] private Color[] regularOutlinePalette =
    {
        new Color(0.000f, 0.400f, 1.000f, 1f), // Laser Cobalt
        new Color(1.000f, 0.000f, 0.498f, 1f), // Sunset Magenta
        new Color(1.000f, 0.690f, 0.000f, 1f), // Amber Glow
        new Color(0.553f, 0.000f, 1.000f, 1f), // Ultra-Violet
        new Color(1.000f, 0.898f, 0.000f, 1f), // Sun Gold
    };

    [Header("Front-Edge Telegraph")]
    [Range(0.75f, 0.98f)] [SerializeField] private float frontTeeterThreshold = 0.88f;
    [SerializeField] private float frontTeeterAngleDeg = 4.0f;
    [SerializeField] private float highValueThreshold = 10f;
    [SerializeField] private float highValueScalePulse = 1.08f;
    [SerializeField] private bool dimPreviewGlowWhileQueued = false;

    private static readonly int DesatId = Shader.PropertyToID("_Desaturate");
    private static readonly int BrightId = Shader.PropertyToID("_Brightness");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
    private static readonly int OutlineGlowId = Shader.PropertyToID("_OutlineGlow");
    private static readonly int InnerAlphaId = Shader.PropertyToID("_InnerAlpha");
    private static readonly int FillProgressId = Shader.PropertyToID("_FillProgress");

    private class AdvancingItem
    {
        public int slotKey;
        public ShelfPreviewPhase phase;
        public float x;
        public float targetY;
        public float elapsed;
        public float duration;
        public float popElapsed;
        public Vector3 targetScale;
        public Color baseTint;
        public Color outlineColor;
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
    private MaterialPropertyBlock mpb;

    public float[] ColumnXs => columnXs;
    public float[] ShelfYs => shelfYs;
    public float PopOutDuration => popOutDuration;
    public int ActiveAdvanceCount => activeItems.Count;
    public int ActivePopOutCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < activeItems.Count; i++)
            {
                if (activeItems[i] != null && activeItems[i].phase == ShelfPreviewPhase.PoppingOut) count++;
            }
            return count;
        }
    }

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
    }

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
        sr.sharedMaterial = shelfGrayscaleMaterial != null ? shelfGrayscaleMaterial : prefabSr.sharedMaterial;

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
        Color outlineCol = PickOutlineColor(config);

        var item = new AdvancingItem
        {
            slotKey = slotKey,
            phase = ShelfPreviewPhase.Advancing,
            x = x,
            targetY = targetY,
            elapsed = 0f,
            duration = Mathf.Max(0.4f, customDuration > 0f ? customDuration : advanceDuration),
            popElapsed = 0f,
            targetScale = config.prefab.transform.localScale * Mathf.Clamp(scaleMultiplier, 0.4f, 2.0f),
            baseTint = variantTint,
            outlineColor = outlineCol,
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
        ApplyItemProgress(item, 0f, 0f, 0f);
        return true;
    }

    private Color PickOutlineColor(SnackConfig config)
    {
        if (config.IsHazardItem || config.IsMalusItem) return hazardOutlineColor;
        if (config.itemType != SnackItemType.Regular) return bonusOutlineColor;
        if (regularOutlinePalette != null && regularOutlinePalette.Length > 0)
        {
            return regularOutlinePalette[UnityEngine.Random.Range(0, regularOutlinePalette.Length)];
        }
        return new Color(0.0f, 0.45f, 1.0f, 1f);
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

            if (item.phase == ShelfPreviewPhase.Advancing)
            {
                item.elapsed += dt;
                float rawT = Mathf.Clamp01(item.elapsed / item.duration);
                float eased = Mathf.Pow(rawT, 1.15f);
                ApplyItemProgress(item, rawT, eased, 0f);

                if (rawT >= 1f)
                {
                    item.phase = ShelfPreviewPhase.PoppingOut;
                    item.popElapsed = 0f;
                }
            }
            else
            {
                item.popElapsed += dt;
                float popT = Mathf.Clamp01(item.popElapsed / Mathf.Max(0.06f, popOutDuration));
                ApplyItemProgress(item, 1f, 1f, popT);

                // Release real falling Snack ONLY once the Pop-Out texture fill completes!
                if (popT >= 1f)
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
    }

    private void ApplyItemProgress(AdvancingItem item, float rawT, float eased, float popT)
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();

        // Perspective rail convergence
        float vanishX = (columnXs != null && columnXs.Length >= 2) ? (columnXs[0] + columnXs[columnXs.Length - 1]) * 0.5f : -1.70f;
        float railBackShiftX = (vanishX - item.x) * perspectiveConvergeX * 0.22f;
        float posX = item.x + Mathf.Lerp(startOffset.x + railBackShiftX, 0f, eased);
        float posY = item.targetY + Mathf.Lerp(startOffset.y, 0f, eased);
        if (item.phase == ShelfPreviewPhase.PoppingOut)
        {
            // Tiny anticipation hop forward during Pop-Out fill!
            posY += Mathf.Sin(popT * Mathf.PI) * 0.26f;
        }
        item.obj.transform.position = new Vector3(posX, posY, 0f);

        float scaleF = Mathf.Lerp(startScaleFactor, 1f, eased);
        float angleZ = 0f;

        if (item.phase == ShelfPreviewPhase.Advancing && rawT >= frontTeeterThreshold)
        {
            float teeterT = (rawT - frontTeeterThreshold) / Mathf.Max(0.01f, 1f - frontTeeterThreshold);
            angleZ = Mathf.Sin(teeterT * Mathf.PI * 3.5f) * frontTeeterAngleDeg * teeterT;
            scaleF *= Mathf.Lerp(1f, item.isHighlighted ? highValueScalePulse : 1.05f, teeterT);
        }
        else if (item.phase == ShelfPreviewPhase.PoppingOut)
        {
            float punch = Mathf.Sin(popT * Mathf.PI);
            scaleF *= Mathf.Lerp(1f, popOutScaleOvershoot, punch);
        }

        item.obj.transform.localScale = item.targetScale * scaleF;
        item.obj.transform.localEulerAngles = new Vector3(0f, 0f, angleZ);

        // Apply Transparent Neon-Outline -> Rising Full-Texture Fill via cached MPB
        item.sr.color = new Color(item.baseTint.r, item.baseTint.g, item.baseTint.b, 1f);
        mpb.SetFloat(DesatId, 0f);
        mpb.SetFloat(BrightId, Mathf.Lerp(startBrightness, 1.08f, popT));
        mpb.SetColor(OutlineColorId, item.outlineColor);
        mpb.SetFloat(OutlineWidthId, outlineWidthPx);
        mpb.SetFloat(OutlineGlowId, outlineGlowBoost + Mathf.Sin(popT * Mathf.PI) * 0.9f);
        mpb.SetFloat(InnerAlphaId, queuedInnerAlpha);
        mpb.SetFloat(FillProgressId, item.phase == ShelfPreviewPhase.PoppingOut ? popT : 0f);
        item.sr.SetPropertyBlock(mpb);

        if (item.glowSr != null && item.glowSr.gameObject.activeSelf)
        {
            Color gc = item.glowColor;
            float baseGlowA = dimPreviewGlowWhileQueued ? 0.25f : 0.45f;
            gc.a = item.glowColor.a * (item.phase == ShelfPreviewPhase.PoppingOut ? Mathf.Lerp(baseGlowA, 1.0f, popT) : Mathf.Lerp(baseGlowA * 0.7f, baseGlowA * 1.3f, eased));
            item.glowSr.color = gc;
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
