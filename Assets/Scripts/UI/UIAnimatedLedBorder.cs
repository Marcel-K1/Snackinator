using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class UIAnimatedLedBorder : MonoBehaviour
{
    [Header("Smooth Continuous LED Strip Frame (No Bulbs!)")]
    [SerializeField] private float stripThickness = 6f;
    [SerializeField] private float outset = 4f;
    [Min(1)] [SerializeField] private int segmentsPerLongEdge = 5;
    [Min(1)] [SerializeField] private int segmentsPerShortEdge = 2;
    [SerializeField] private float chaseSpeed = 0.65f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private float minAlpha = 0.62f;
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private float beatPulseStrength = 0.35f;
    [SerializeField] private Sprite stripSprite;

    [Header("Colorful 80s Full-Spectrum Neon Palette")]
    [SerializeField] private Color[] neonColors =
    {
        new Color(1.000f, 0.176f, 0.584f, 1f), // Hot Pink #FF2D95
        new Color(0.118f, 0.784f, 1.000f, 1f), // Neon Cyan #1EC8FF
        new Color(1.000f, 0.722f, 0.180f, 1f), // Warm Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Emerald Mint #28E5C0
        new Color(1.000f, 0.420f, 0.208f, 1f), // Coral Orange #FF6B35
        new Color(0.616f, 0.306f, 0.867f, 1f), // Electric Violet #9D4EDD
    };

    private readonly List<Image> segments = new List<Image>();

    private void Awake()
    {
        CleanupLegacy();
        BuildSmoothFrame();
    }

    private void OnEnable()
    {
        CleanupLegacy();
        if (segments.Count == 0)
        {
            BuildSmoothFrame();
        }
        UpdateColors(0f);
    }

    private void CleanupLegacy()
    {
        foreach (string oldName in new[] { "LedLightChain", "AnimatedLedBorder" })
        {
            Transform old = transform.Find(oldName);
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
        }
    }

    public void BuildSmoothFrame()
    {
        Transform existing = transform.Find("SmoothLedFrame");
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        var frameGo = new GameObject("SmoothLedFrame", typeof(RectTransform));
        frameGo.transform.SetParent(transform, false);
        frameGo.transform.SetAsLastSibling();
        var frt = frameGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(-outset, -outset);
        frt.offsetMax = new Vector2(outset, outset);

        segments.Clear();

        // Walk clockwise perimeter with seamless overlapping smooth LED bars
        // 1. Top edge (L -> R)
        for (int i = 0; i < segmentsPerLongEdge; i++)
        {
            float x0 = i / (float)segmentsPerLongEdge;
            float x1 = (i + 1) / (float)segmentsPerLongEdge;
            CreateBar(frameGo.transform, $"T_{i}", new Vector2(x0, 1f), new Vector2(x1, 1f), new Vector2(0.5f, 1f), new Vector2(4f, stripThickness));
        }
        // 2. Right edge (T -> B)
        for (int i = 0; i < segmentsPerShortEdge; i++)
        {
            float y1 = 1f - i / (float)segmentsPerShortEdge;
            float y0 = 1f - (i + 1) / (float)segmentsPerShortEdge;
            CreateBar(frameGo.transform, $"R_{i}", new Vector2(1f, y0), new Vector2(1f, y1), new Vector2(1f, 0.5f), new Vector2(stripThickness, 4f));
        }
        // 3. Bottom edge (R -> L)
        for (int i = 0; i < segmentsPerLongEdge; i++)
        {
            float x1 = 1f - i / (float)segmentsPerLongEdge;
            float x0 = 1f - (i + 1) / (float)segmentsPerLongEdge;
            CreateBar(frameGo.transform, $"B_{i}", new Vector2(x0, 0f), new Vector2(x1, 0f), new Vector2(0.5f, 0f), new Vector2(4f, stripThickness));
        }
        // 4. Left edge (B -> T)
        for (int i = 0; i < segmentsPerShortEdge; i++)
        {
            float y0 = i / (float)segmentsPerShortEdge;
            float y1 = (i + 1) / (float)segmentsPerShortEdge;
            CreateBar(frameGo.transform, $"L_{i}", new Vector2(0f, y0), new Vector2(0f, y1), new Vector2(0f, 0.5f), new Vector2(stripThickness, 4f));
        }
    }

    private void CreateBar(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizeDelta;

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        if (stripSprite != null)
        {
            img.sprite = stripSprite;
            img.type = Image.Type.Simple;
        }
        segments.Add(img);
    }

    private void Update()
    {
        if (segments.Count == 0)
        {
            Transform frame = transform.Find("SmoothLedFrame");
            if (frame != null)
            {
                for (int i = 0; i < frame.childCount; i++)
                {
                    if (frame.GetChild(i).TryGetComponent(out Image im)) segments.Add(im);
                }
            }
            if (segments.Count == 0) return;
        }

        float time = Application.isPlaying ? Time.unscaledTime : 0f;
        UpdateColors(time);
    }

    private void UpdateColors(float time)
    {
        int count = segments.Count;
        if (count == 0) return;

        float beat = (Application.isPlaying && MenuMusicReactiveLights.Instance != null) ? MenuMusicReactiveLights.Instance.BeatFlash : 0f;
        float energy = (Application.isPlaying && MenuMusicReactiveLights.Instance != null) ? MenuMusicReactiveLights.Instance.NormalizedEnergy : 0.45f;
        float basePhase = time * chaseSpeed + phaseOffset;

        for (int i = 0; i < count; i++)
        {
            Image img = segments[i];
            if (img == null) continue;
            float norm = i / (float)count;
            // Seamless clockwise neon wave + bright chaser highlight
            float comet = 0.5f + 0.5f * Mathf.Sin((norm - basePhase) * Mathf.PI * 2f);
            float lift = Mathf.Pow(comet, 2.0f);
            Color c = EvaluateNeon(Mathf.Repeat(norm - basePhase * 0.45f, 1f));
            c = Color.Lerp(c, Color.white, lift * 0.28f + beat * 0.24f);
            c.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, 0.35f + lift * 0.50f + energy * 0.25f + beat * beatPulseStrength));
            img.color = c;
        }
    }

    private Color EvaluateNeon(float t)
    {
        if (neonColors == null || neonColors.Length == 0) return Color.white;
        if (neonColors.Length == 1) return neonColors[0];
        float seg = Mathf.Repeat(t, 1f) * neonColors.Length;
        int i0 = Mathf.FloorToInt(seg) % neonColors.Length;
        int i1 = (i0 + 1) % neonColors.Length;
        return Color.Lerp(neonColors[i0], neonColors[i1], seg - Mathf.Floor(seg));
    }
}
