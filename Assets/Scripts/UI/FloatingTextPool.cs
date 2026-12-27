using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FloatingTextPool : MonoBehaviour
{
    public static FloatingTextPool Instance { get; private set; }

    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField] private int poolSize = 16;
    [SerializeField] private float floatDistance = 120f;
    [SerializeField] private float duration = 0.90f;
    [SerializeField] private float minVerticalSpacingPx = 76f;

    private class PopupItem
    {
        public GameObject go;
        public RectTransform rect;
        public TextMeshProUGUI text;
        public Vector2 startPos;
        public Color baseColor;
        public float elapsed;
        public float peakScale;
        public bool active;
    }

    private readonly List<PopupItem> pool = new List<PopupItem>();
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
        if (parent == null)
        {
            return;
        }

        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject($"Popup_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            go.SetActive(false);

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(520f, 130f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }
            tmp.fontSize = 38f;
            tmp.lineSpacing = -8f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color(0.05f, 0.08f, 0.11f, 1f);

            pool.Add(new PopupItem
            {
                go = go,
                rect = rect,
                text = tmp,
                active = false
            });
        }
    }

    public void SpawnAtWorld(Vector3 worldPos, string message, Color color, float scale = 1f)
    {
        if (targetCanvas == null)
        {
            return;
        }
        if (mainCam == null)
        {
            mainCam = Camera.main;
        }

        PopupItem item = GetInactive();
        if (item == null)
        {
            return;
        }

        RectTransform canvasRect = targetCanvas.GetComponent<RectTransform>();
        Vector2 screenPoint = mainCam != null
            ? (Vector2)mainCam.WorldToScreenPoint(worldPos)
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        Camera eventCam = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCam;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, eventCam, out Vector2 localPos);

        // Anti-overlap stagger so two simultaneous popups never collide into unreadable text like "-23-12"
        for (int pass = 0; pass < 4; pass++)
        {
            bool nudged = false;
            for (int i = 0; i < pool.Count; i++)
            {
                PopupItem other = pool[i];
                if (!other.active || other == item) continue;
                Vector2 diff = other.rect.anchoredPosition - localPos;
                if (Mathf.Abs(diff.x) < 210f && Mathf.Abs(diff.y) < minVerticalSpacingPx)
                {
                    localPos.y += minVerticalSpacingPx;
                    nudged = true;
                }
            }
            if (!nudged) break;
        }

        item.startPos = localPos;
        item.baseColor = color;
        item.elapsed = 0f;
        item.peakScale = Mathf.Max(0.5f, scale);
        item.active = true;

        item.rect.anchoredPosition = localPos;
        item.rect.localScale = Vector3.one * (0.65f * item.peakScale);
        item.text.text = message;
        item.text.color = color;
        item.go.transform.SetAsLastSibling();
        item.go.SetActive(true);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < pool.Count; i++)
        {
            PopupItem item = pool[i];
            if (!item.active)
            {
                continue;
            }

            item.elapsed += dt;
            float t = Mathf.Clamp01(item.elapsed / Mathf.Max(0.1f, duration));
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            item.rect.anchoredPosition = item.startPos + new Vector2(0f, floatDistance * easeOut);
            float scale = t < 0.25f
                ? Mathf.Lerp(0.65f, 1.15f, t / 0.25f) * item.peakScale
                : Mathf.Lerp(1.15f, 0.9f, (t - 0.25f) / 0.75f) * item.peakScale;
            item.rect.localScale = Vector3.one * scale;

            Color c = item.baseColor;
            c.a = t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
            item.text.color = c;

            if (t >= 1f)
            {
                item.active = false;
                item.go.SetActive(false);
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
                if (pool[i].go != null) pool[i].go.SetActive(false);
            }
        }
    }

    private PopupItem GetInactive()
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
