using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pooled flying icon + signed delta text animation that launches from a catch position
/// (world or UI) along a smooth curved Bezier trajectory directly into a target HUD counter.
/// </summary>
public class FlyingDeltaPool : MonoBehaviour
{
    public static FlyingDeltaPool Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField] private Sprite pillBackgroundSprite;

    [Header("Flight Tuning (Inspector)")]
    [Min(4)] [SerializeField] private int poolSize = 20;
    [Min(0.2f)] [SerializeField] private float flightDuration = 0.85f;
    [SerializeField] private float arcHeightPx = 120f;
    [SerializeField] private float arcSideScatterPx = 105f;
    [SerializeField] private float baseIconSize = 56f;
    [SerializeField] private float targetPunchScale = 1.32f;
    [Min(0.05f)] [SerializeField] private float targetPunchDuration = 0.22f;

    private class FlyingItem
    {
        public GameObject go;
        public RectTransform rect;
        public Image bg;
        public Image icon;
        public TextMeshProUGUI label;
        public Color baseBgColor;
        public Vector2 startLocal;
        public Vector2 controlLocal;
        public Vector2 endLocal;
        public RectTransform targetRect;
        public Color baseColor;
        public float peakScale;
        public float duration;
        public float elapsed;
        public Action onArrive;
        public bool active;
    }

    private class PunchState
    {
        public Vector3 baseScale;
        public float timer;
        public float duration;
    }

    private readonly List<FlyingItem> pool = new List<FlyingItem>();
    private readonly Dictionary<RectTransform, PunchState> punchStates = new Dictionary<RectTransform, PunchState>();
    private readonly List<RectTransform> punchKeysCache = new List<RectTransform>();
    private Camera mainCam;

    private void Awake()
    {
        Instance = this;
        mainCam = Camera.main;
        if (targetCanvas == null)
        {
            targetCanvas = GetComponentInParent<Canvas>();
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
        RectTransform parent = targetCanvas != null ? targetCanvas.GetComponent<RectTransform>() : GetComponent<RectTransform>();
        if (parent == null) return;

        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject($"FlyingDelta_{i}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.SetActive(false);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(210f, 68f);

            // Subtle rounded dark pill backing so flying icons & numbers pop sharply over neon LEDs
            var bgImg = go.AddComponent<Image>();
            if (pillBackgroundSprite != null)
            {
                bgImg.sprite = pillBackgroundSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.pixelsPerUnitMultiplier = 1.6f;
            }
            bgImg.color = new Color(0.03f, 0.05f, 0.13f, 0.82f);
            bgImg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(-50f, 0f);
            iconRt.sizeDelta = new Vector2(baseIconSize, baseIconSize);
            var img = iconGo.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            var txtGo = new GameObject("DeltaText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchoredPosition = new Vector2(28f, 0f);
            txtRt.sizeDelta = new Vector2(140f, 58f);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.fontSize = 38f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.outlineWidth = 0.24f;
            tmp.outlineColor = new Color(0.03f, 0.05f, 0.12f, 1f);

            pool.Add(new FlyingItem
            {
                go = go,
                rect = rt,
                bg = bgImg,
                icon = img,
                label = tmp,
                active = false,
            });
        }
    }

    public void SpawnWorldToTarget(
        Vector3 worldPos,
        Sprite iconSprite,
        string deltaText,
        Color color,
        RectTransform targetRect,
        float scale = 1f,
        Action onArrive = null)
    {
        if (targetCanvas == null || targetRect == null)
        {
            onArrive?.Invoke();
            return;
        }
        if (mainCam == null) mainCam = Camera.main;

        Vector2 screenPt = mainCam != null
            ? (Vector2)mainCam.WorldToScreenPoint(worldPos)
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        SpawnScreenToTarget(screenPt, iconSprite, deltaText, color, targetRect, scale, onArrive);
    }

    public void SpawnUIToTarget(
        RectTransform fromRect,
        Sprite iconSprite,
        string deltaText,
        Color color,
        RectTransform targetRect,
        float scale = 1f,
        Action onArrive = null)
    {
        if (targetCanvas == null || fromRect == null || targetRect == null)
        {
            onArrive?.Invoke();
            return;
        }
        if (mainCam == null) mainCam = Camera.main;

        Camera cam = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCam;
        Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, fromRect.position);
        SpawnScreenToTarget(screenPt, iconSprite, deltaText, color, targetRect, scale, onArrive);
    }

    private void SpawnScreenToTarget(
        Vector2 screenStart,
        Sprite iconSprite,
        string deltaText,
        Color color,
        RectTransform targetRect,
        float scale,
        Action onArrive)
    {
        FlyingItem item = GetInactive();
        if (item == null)
        {
            onArrive?.Invoke();
            return;
        }

        RectTransform canvasRect = targetCanvas.GetComponent<RectTransform>();
        Camera cam = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCam;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenStart, cam, out Vector2 startLocal);

        Vector2 screenEnd = RectTransformUtility.WorldToScreenPoint(cam, targetRect.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenEnd, cam, out Vector2 endLocal);

        Vector2 mid = (startLocal + endLocal) * 0.5f;
        float side = UnityEngine.Random.Range(-arcSideScatterPx, arcSideScatterPx);
        Vector2 ctrl = new Vector2(mid.x + side, Mathf.Max(startLocal.y, endLocal.y) * 0.35f + mid.y * 0.65f + arcHeightPx);

        item.startLocal = startLocal;
        item.controlLocal = ctrl;
        item.endLocal = endLocal;
        item.targetRect = targetRect;
        item.baseColor = color;
        item.peakScale = Mathf.Max(0.6f, scale);
        item.duration = Mathf.Max(0.25f, flightDuration);
        item.elapsed = 0f;
        item.onArrive = onArrive;
        item.active = true;

        bool hasIcon = iconSprite != null;
        item.icon.gameObject.SetActive(hasIcon);
        if (hasIcon)
        {
            item.icon.sprite = iconSprite;
            item.icon.color = Color.white;
        }
        item.label.text = deltaText;
        item.label.color = color;
        item.label.rectTransform.anchoredPosition = hasIcon ? new Vector2(22f, 0f) : Vector2.zero;
        item.label.alignment = hasIcon ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;

        if (item.bg != null)
        {
            if (pillBackgroundSprite != null && item.bg.sprite != pillBackgroundSprite)
            {
                item.bg.sprite = pillBackgroundSprite;
                item.bg.type = Image.Type.Sliced;
                item.bg.pixelsPerUnitMultiplier = 1.6f;
            }
            Color bgCol = Color.Lerp(new Color(0.03f, 0.05f, 0.13f, 0.82f), new Color(color.r, color.g, color.b, 0.82f), 0.14f);
            item.baseBgColor = bgCol;
            item.bg.color = bgCol;
        }

        item.rect.anchoredPosition = startLocal;
        item.rect.localScale = Vector3.one * (0.7f * item.peakScale);
        item.go.transform.SetAsLastSibling();
        item.go.SetActive(true);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        RectTransform canvasRect = targetCanvas != null ? targetCanvas.GetComponent<RectTransform>() : null;
        Camera cam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? mainCam : null;

        for (int i = 0; i < pool.Count; i++)
        {
            FlyingItem item = pool[i];
            if (!item.active) continue;

            item.elapsed += dt;
            float t = Mathf.Clamp01(item.elapsed / item.duration);
            float eased = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;

            // Update end dynamically in case target bounced/moved
            if (canvasRect != null && item.targetRect != null)
            {
                Vector2 screenEnd = RectTransformUtility.WorldToScreenPoint(cam, item.targetRect.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenEnd, cam, out item.endLocal);
            }

            // Quadratic Bezier curve
            float omt = 1f - eased;
            Vector2 pos = omt * omt * item.startLocal + 2f * omt * eased * item.controlLocal + eased * eased * item.endLocal;
            item.rect.anchoredPosition = pos;

            float scale = t < 0.28f
                ? Mathf.Lerp(0.70f, 1.18f, t / 0.28f) * item.peakScale
                : Mathf.Lerp(1.18f, 0.72f, (t - 0.28f) / 0.72f) * item.peakScale;
            item.rect.localScale = Vector3.one * scale;

            float alpha = t < 0.75f ? 1f : Mathf.Lerp(1f, 0.15f, (t - 0.75f) / 0.25f);
            Color c = item.baseColor;
            c.a = alpha;
            item.label.color = c;
            if (item.bg != null)
            {
                Color bc = item.baseBgColor;
                bc.a = item.baseBgColor.a * alpha;
                item.bg.color = bc;
            }
            if (item.icon.gameObject.activeSelf)
            {
                item.icon.color = new Color(1f, 1f, 1f, alpha);
            }

            if (t >= 1f)
            {
                item.active = false;
                item.go.SetActive(false);
                if (item.targetRect != null)
                {
                    TriggerTargetPunch(item.targetRect);
                }
                Action cb = item.onArrive;
                item.onArrive = null;
                cb?.Invoke();
            }
        }

        UpdateTargetPunches(dt);
    }

    private void TriggerTargetPunch(RectTransform target)
    {
        if (!punchStates.TryGetValue(target, out PunchState ps))
        {
            ps = new PunchState { baseScale = target.localScale };
            punchStates[target] = ps;
        }
        ps.timer = targetPunchDuration;
        ps.duration = Mathf.Max(0.05f, targetPunchDuration);
    }

    private void UpdateTargetPunches(float dt)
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
                float punch = 1f + Mathf.Sin(norm * Mathf.PI) * (targetPunchScale - 1f);
                rt.localScale = ps.baseScale * punch;
            }
        }
    }

    public void HideAllActive()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && pool[i].active)
            {
                pool[i].active = false;
                pool[i].onArrive = null;
                if (pool[i].go != null) pool[i].go.SetActive(false);
            }
        }
    }

    private FlyingItem GetInactive()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].active) return pool[i];
        }
        return pool.Count > 0 ? pool[0] : null;
    }
}
