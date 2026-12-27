using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pooled 2-phase coin-insert animation (pure coin artwork, ZERO floating text/pills!):
/// - Phase 1 (Approach): Coin arcs smoothly from catch world position to just left/front of the vertical coin slot,
///   rotating upright and foreshortening horizontally to align with the slit.
/// - Phase 2 (Slot Insert): Coin switches into a RectMask2D container whose right clip edge sits right down the
///   centerline of the coin slot, then slides cleanly into the slit and disappears inside with a golden flash + punch!
/// </summary>
public class CoinSlotInsertPool : MonoBehaviour
{
    public static CoinSlotInsertPool Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private Sprite coinSprite;
    [SerializeField] private Sprite slotFlashSprite;

    [Header("Coin Insert Tuning (Inspector)")]
    [Min(4)] [SerializeField] private int poolSize = 12;
    [Min(0.12f)] [SerializeField] private float approachDuration = 0.36f;
    [Min(0.10f)] [SerializeField] private float insertDuration = 0.24f;
    [SerializeField] private float coinSizePx = 56f;
    [SerializeField] private float approachOffsetXPx = -46f;
    [SerializeField] private float approachOffsetYPx = -6f;
    [SerializeField] private float insertDepthXPx = 22f;
    [SerializeField] private float arcHeightPx = 95f;
    [SerializeField] private float staggerDelay = 0.08f;
    [SerializeField] private float punchScale = 1.28f;
    [Min(0.05f)] [SerializeField] private float punchDuration = 0.22f;
    [SerializeField] private float flashDuration = 0.22f;

    private class CoinItem
    {
        public GameObject coinGo;
        public RectTransform coinRect;
        public Image coinImg;
        public GameObject maskGo;
        public RectTransform maskRect;
        public GameObject flashGo;
        public RectTransform flashRect;
        public Image flashImg;

        public Vector2 startLocal;
        public Vector2 controlLocal;
        public Vector2 entryOffset;
        public Transform worldSlot;
        public RectTransform uiSlot;
        public RectTransform punchTarget;
        public Action onInserted;

        public float delay;
        public float elapsed;
        public float flashTimer;
        public bool inPhase2;
        public bool inserted;
        public bool active;
    }

    private class PunchState
    {
        public Vector3 baseScale;
        public float timer;
        public float duration;
    }

    private readonly List<CoinItem> pool = new List<CoinItem>();
    private readonly Dictionary<RectTransform, PunchState> punchStates = new Dictionary<RectTransform, PunchState>();
    private readonly List<RectTransform> punchKeysCache = new List<RectTransform>();
    private RectTransform canvasRect;
    private Camera mainCam;

    public Sprite CoinSprite => coinSprite;
    public int PoolSize => poolSize;

    private void Awake()
    {
        Instance = this;
        mainCam = Camera.main;
        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
        }
        if (targetCanvas != null)
        {
            canvasRect = targetCanvas.GetComponent<RectTransform>();
        }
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
        RectTransform parent = canvasRect != null ? canvasRect : GetComponent<RectTransform>();
        if (parent == null) return;

        for (int i = 0; i < poolSize; i++)
        {
            // Mask container aligned with right edge on the coin-slot centerline (pivot = 1, 0.5)
            var maskGo = new GameObject($"CoinInsertMask_{i}", typeof(RectTransform), typeof(RectMask2D));
            maskGo.transform.SetParent(parent, false);
            var maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.pivot = new Vector2(1f, 0.5f);
            maskRt.sizeDelta = new Vector2(120f, 128f);
            maskGo.SetActive(false);

            // Pure golden coin image (NO text, NO box!)
            var coinGo = new GameObject($"CoinInsert_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            coinGo.transform.SetParent(parent, false);
            var coinRt = coinGo.GetComponent<RectTransform>();
            coinRt.sizeDelta = new Vector2(coinSizePx, coinSizePx);
            var coinImg = coinGo.GetComponent<Image>();
            coinImg.sprite = coinSprite;
            coinImg.preserveAspect = true;
            coinImg.raycastTarget = false;
            coinImg.color = Color.white;
            coinGo.SetActive(false);

            // Golden vertical slit glint flash
            var flashGo = new GameObject($"CoinSlotFlash_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flashGo.transform.SetParent(parent, false);
            var flashRt = flashGo.GetComponent<RectTransform>();
            flashRt.sizeDelta = new Vector2(26f, 66f);
            var flashImg = flashGo.GetComponent<Image>();
            flashImg.sprite = slotFlashSprite;
            flashImg.raycastTarget = false;
            flashImg.color = new Color(1.000f, 0.898f, 0.000f, 0f);
            flashGo.SetActive(false);

            pool.Add(new CoinItem
            {
                coinGo = coinGo,
                coinRect = coinRt,
                coinImg = coinImg,
                maskGo = maskGo,
                maskRect = maskRt,
                flashGo = flashGo,
                flashRect = flashRt,
                flashImg = flashImg,
                active = false,
            });
        }
    }

    public void SpawnCoinInsertFromWorld(
        Vector3 worldPos,
        int count,
        Transform worldSlotTransform,
        RectTransform uiSlotRect,
        RectTransform punchTargetRect,
        Action onInserted = null)
    {
        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
            if (targetCanvas != null) canvasRect = targetCanvas.GetComponent<RectTransform>();
        }
        if (canvasRect == null || (worldSlotTransform == null && uiSlotRect == null))
        {
            onInserted?.Invoke();
            return;
        }
        if (mainCam == null) mainCam = Camera.main;

        int visualBurst = Mathf.Clamp(count, 1, 3);
        Camera uiCam = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCam;

        Vector2 screenStart = mainCam != null
            ? (Vector2)mainCam.WorldToScreenPoint(worldPos)
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenStart, uiCam, out Vector2 startLocal);

        for (int b = 0; b < visualBurst; b++)
        {
            CoinItem item = GetInactive();
            if (item == null)
            {
                if (b == 0) onInserted?.Invoke();
                break;
            }

            Vector2 slotLocal = ResolveSlotLocal(worldSlotTransform, uiSlotRect, uiCam);
            Vector2 entryOffset = new Vector2(approachOffsetXPx, approachOffsetYPx);
            Vector2 entryLocal = slotLocal + entryOffset;

            Vector2 burstStart = startLocal + new Vector2(UnityEngine.Random.Range(-18f, 18f), UnityEngine.Random.Range(-10f, 18f));
            Vector2 mid = (burstStart + entryLocal) * 0.5f;
            float scatterX = UnityEngine.Random.Range(-55f, 40f);
            Vector2 ctrl = new Vector2(mid.x + scatterX, Mathf.Max(burstStart.y, entryLocal.y) * 0.35f + mid.y * 0.65f + arcHeightPx);

            item.startLocal = burstStart;
            item.controlLocal = ctrl;
            item.entryOffset = entryOffset;
            item.worldSlot = worldSlotTransform;
            item.uiSlot = uiSlotRect;
            item.punchTarget = punchTargetRect;
            item.onInserted = b == 0 ? onInserted : null;
            item.delay = b * staggerDelay;
            item.elapsed = 0f;
            item.flashTimer = 0f;
            item.inPhase2 = false;
            item.inserted = false;
            item.active = true;

            if (item.coinRect.parent != canvasRect)
            {
                item.coinRect.SetParent(canvasRect, false);
            }
            item.coinImg.sprite = coinSprite;
            item.coinImg.color = Color.white;
            item.coinRect.sizeDelta = new Vector2(coinSizePx, coinSizePx);
            item.coinRect.anchoredPosition = burstStart;
            item.coinRect.localScale = Vector3.one * 0.72f;
            item.coinRect.localEulerAngles = Vector3.zero;
            item.coinGo.transform.SetAsLastSibling();
            item.coinGo.SetActive(item.delay <= 0.001f);
            item.maskGo.SetActive(false);
            item.flashGo.SetActive(false);
        }
    }

    private Vector2 ResolveSlotLocal(Transform worldSlot, RectTransform uiSlot, Camera uiCam)
    {
        if (uiSlot != null)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(uiCam, uiSlot.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, uiCam, out Vector2 lp);
            return lp;
        }
        if (worldSlot != null)
        {
            if (mainCam == null) mainCam = Camera.main;
            Vector2 sp = mainCam != null
                ? (Vector2)mainCam.WorldToScreenPoint(worldSlot.position)
                : new Vector2(Screen.width * 0.9f, Screen.height * 0.45f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, uiCam, out Vector2 lp);
            return lp;
        }
        return Vector2.zero;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (canvasRect == null && targetCanvas != null)
        {
            canvasRect = targetCanvas.GetComponent<RectTransform>();
        }
        Camera uiCam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? mainCam : null;

        for (int i = 0; i < pool.Count; i++)
        {
            CoinItem item = pool[i];
            if (!item.active) continue;

            if (item.delay > 0f)
            {
                item.delay -= dt;
                if (item.delay <= 0f)
                {
                    item.coinGo.SetActive(true);
                }
                continue;
            }

            Vector2 slotLocal = ResolveSlotLocal(item.worldSlot, item.uiSlot, uiCam);

            if (!item.inserted)
            {
                item.elapsed += dt;

                if (!item.inPhase2)
                {
                    float t = Mathf.Clamp01(item.elapsed / Mathf.Max(0.05f, approachDuration));
                    float eased = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                    Vector2 entryLocal = slotLocal + item.entryOffset;

                    float omt = 1f - eased;
                    Vector2 pos = omt * omt * item.startLocal + 2f * omt * eased * item.controlLocal + eased * eased * entryLocal;
                    item.coinRect.anchoredPosition = pos;

                    // Turn coin sideways during the second half of Phase 1 to align with the vertical slot!
                    float turnT = Mathf.Clamp01((t - 0.45f) / 0.55f);
                    float scaleX = Mathf.Lerp(1.0f, 0.56f, turnT);
                    float scaleY = t < 0.30f ? Mathf.Lerp(0.72f, 1.12f, t / 0.30f) : Mathf.Lerp(1.12f, 1.0f, (t - 0.30f) / 0.70f);
                    item.coinRect.localScale = new Vector3(scaleX, scaleY, 1f);
                    item.coinRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(26f, 0f, turnT));

                    if (t >= 1f)
                    {
                        item.inPhase2 = true;
                        item.elapsed = 0f;
                        // Position mask right edge dead-on the slot centerline
                        item.maskRect.anchoredPosition = slotLocal;
                        item.maskGo.transform.SetAsLastSibling();
                        item.maskGo.SetActive(true);

                        item.coinRect.SetParent(item.maskRect, false);
                        // In maskRect local space (pivot = 1, 0.5), x = 0 is the right clipping edge (slot centerline!)
                        item.coinRect.anchorMin = new Vector2(1f, 0.5f);
                        item.coinRect.anchorMax = new Vector2(1f, 0.5f);
                        item.coinRect.pivot = new Vector2(0.5f, 0.5f);
                        item.coinRect.anchoredPosition = new Vector2(item.entryOffset.x, item.entryOffset.y);
                        item.coinRect.localEulerAngles = Vector3.zero;
                        item.coinGo.SetActive(true);
                    }
                }
                else
                {
                    // Phase 2: Slide smoothly into the masked vertical coin slit (easeInCubic)
                    item.maskRect.anchoredPosition = slotLocal;
                    float t = Mathf.Clamp01(item.elapsed / Mathf.Max(0.05f, insertDuration));
                    float eased = t * t * t;

                    float x = Mathf.Lerp(item.entryOffset.x, insertDepthXPx, eased);
                    float y = Mathf.Lerp(item.entryOffset.y, 0f, eased);
                    item.coinRect.anchoredPosition = new Vector2(x, y);

                    float scaleX = Mathf.Lerp(0.56f, 0.22f, eased);
                    float scaleY = Mathf.Lerp(1.0f, 0.88f, eased);
                    item.coinRect.localScale = new Vector3(scaleX, scaleY, 1f);

                    if (t >= 1f)
                    {
                        item.inserted = true;
                        item.coinGo.SetActive(false);
                        item.maskGo.SetActive(false);
                        item.coinRect.SetParent(canvasRect, false);
                        item.coinRect.anchorMin = new Vector2(0.5f, 0.5f);
                        item.coinRect.anchorMax = new Vector2(0.5f, 0.5f);

                        // Arrival golden vertical slit flash + punch
                        item.flashTimer = flashDuration;
                        item.flashRect.anchoredPosition = slotLocal;
                        item.flashGo.transform.SetAsLastSibling();
                        item.flashGo.SetActive(true);
                        item.flashRect.localScale = Vector3.one;

                        if (item.punchTarget != null)
                        {
                            TriggerPunch(item.punchTarget);
                        }
                        Action cb = item.onInserted;
                        item.onInserted = null;
                        cb?.Invoke();
                    }
                }
            }
            else
            {
                item.flashTimer -= dt;
                item.flashRect.anchoredPosition = slotLocal;
                if (item.flashTimer <= 0f)
                {
                    item.flashGo.SetActive(false);
                    item.active = false;
                }
                else
                {
                    float norm = item.flashTimer / Mathf.Max(0.01f, flashDuration);
                    float s = Mathf.Lerp(1.5f, 0.7f, norm);
                    item.flashRect.localScale = new Vector3(s, s * 1.15f, 1f);
                    item.flashImg.color = new Color(1.000f, 0.898f, 0.100f, Mathf.Sin(norm * Mathf.PI) * 0.95f);
                }
            }
        }

        UpdatePunches(dt);
    }

    private void TriggerPunch(RectTransform target)
    {
        if (!punchStates.TryGetValue(target, out PunchState ps))
        {
            ps = new PunchState { baseScale = target.localScale };
            punchStates[target] = ps;
        }
        ps.timer = punchDuration;
        ps.duration = Mathf.Max(0.05f, punchDuration);
    }

    private void UpdatePunches(float dt)
    {
        if (punchStates.Count == 0) return;
        punchKeysCache.Clear();
        foreach (var k in punchStates.Keys) punchKeysCache.Add(k);

        for (int i = 0; i < punchKeysCache.Count; i++)
        {
            RectTransform rt = punchKeysCache[i];
            if (rt == null)
            {
                punchStates.Remove(rt);
                continue;
            }
            PunchState ps = punchStates[rt];
            ps.timer -= dt;
            if (ps.timer <= 0f)
            {
                rt.localScale = ps.baseScale;
                punchStates.Remove(rt);
            }
            else
            {
                float norm = ps.timer / ps.duration;
                float p = 1f + Mathf.Sin(norm * Mathf.PI) * (punchScale - 1f);
                rt.localScale = ps.baseScale * p;
            }
        }
    }

    public void HideAllActive()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            CoinItem item = pool[i];
            if (item == null || !item.active) continue;
            item.active = false;
            item.onInserted = null;
            if (item.coinGo != null)
            {
                if (canvasRect != null && item.coinRect.parent != canvasRect)
                {
                    item.coinRect.SetParent(canvasRect, false);
                    item.coinRect.anchorMin = new Vector2(0.5f, 0.5f);
                    item.coinRect.anchorMax = new Vector2(0.5f, 0.5f);
                }
                item.coinGo.SetActive(false);
            }
            if (item.maskGo != null) item.maskGo.SetActive(false);
            if (item.flashGo != null) item.flashGo.SetActive(false);
        }
    }

    private CoinItem GetInactive()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].active) return pool[i];
        }
        return pool.Count > 0 ? pool[0] : null;
    }
}
