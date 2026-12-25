using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class UIAnimatedLedBorder : MonoBehaviour
{
    [Header("LED Light Chain (Lichterkette)")]
    [SerializeField] private float bulbSize = 9f;
    [SerializeField] private float bulbSpacing = 28f;
    [SerializeField] private float outset = 5f;
    [SerializeField] private float chaseSpeed = 3.2f;
    [SerializeField] private float waveDensity = 0.18f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private float minAlpha = 0.42f;
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private float beatPulseStrength = 0.40f;
    [SerializeField] private Sprite bulbSprite;

    [Header("80s Neon Palette (Red, Purple, Blue + Amber & Mint)")]
    [SerializeField] private Color[] neonColors =
    {
        new Color(1.000f, 0.180f, 0.333f, 1f), // Signal Red #FF2E55
        new Color(0.710f, 0.216f, 0.949f, 1f), // Electric Purple #B537F2
        new Color(0.180f, 0.545f, 1.000f, 1f), // Retro Neon Blue #2E8BFF
        new Color(1.000f, 0.722f, 0.180f, 1f), // Warm Amber #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Crisp Mint #28E5C0
    };

    private readonly List<Image> bulbs = new List<Image>();
    private readonly List<Vector3> bulbBaseScales = new List<Vector3>();
    private RectTransform targetRect;
    private Vector2 lastBuiltSize;

    private void Awake()
    {
        targetRect = GetComponent<RectTransform>();
        // Clean up legacy flat bar border if present
        Transform legacy = transform.Find("AnimatedLedBorder");
        if (legacy != null)
        {
            Destroy(legacy.gameObject);
        }
        RebuildChain();
    }

    private void OnEnable()
    {
        if (bulbs.Count == 0)
        {
            RebuildChain();
        }
    }

    public void RebuildChain()
    {
        if (targetRect == null) targetRect = GetComponent<RectTransform>();
        Rect r = targetRect.rect;
        float w = Mathf.Max(40f, r.width + outset * 2f);
        float h = Mathf.Max(30f, r.height + outset * 2f);
        lastBuiltSize = new Vector2(r.width, r.height);

        Transform holder = transform.Find("LedLightChain");
        if (holder != null)
        {
            Destroy(holder.gameObject);
        }

        var holderGo = new GameObject("LedLightChain", typeof(RectTransform));
        holderGo.transform.SetParent(transform, false);
        holderGo.transform.SetAsLastSibling();
        var hrt = holderGo.GetComponent<RectTransform>();
        hrt.anchorMin = Vector2.zero;
        hrt.anchorMax = Vector2.one;
        hrt.offsetMin = new Vector2(-outset, -outset);
        hrt.offsetMax = new Vector2(outset, outset);

        bulbs.Clear();
        bulbBaseScales.Clear();

        float step = Mathf.Max(14f, bulbSpacing);
        int topCount = Mathf.Max(4, Mathf.RoundToInt(w / step));
        int sideCount = Mathf.Max(2, Mathf.RoundToInt(h / step));

        // Walk perimeter clockwise: Top (L->R), Right (T->B), Bottom (R->L), Left (B->T)
        for (int i = 0; i < topCount; i++)
        {
            float tx = i / (float)topCount;
            CreateBulb(holderGo.transform, new Vector2(tx, 1f), bulbs.Count);
        }
        for (int i = 0; i < sideCount; i++)
        {
            float ty = 1f - i / (float)sideCount;
            CreateBulb(holderGo.transform, new Vector2(1f, ty), bulbs.Count);
        }
        for (int i = 0; i < topCount; i++)
        {
            float tx = 1f - i / (float)topCount;
            CreateBulb(holderGo.transform, new Vector2(tx, 0f), bulbs.Count);
        }
        for (int i = 0; i < sideCount; i++)
        {
            float ty = i / (float)sideCount;
            CreateBulb(holderGo.transform, new Vector2(0f, ty), bulbs.Count);
        }
    }

    private void CreateBulb(Transform parent, Vector2 anchor, int index)
    {
        var go = new GameObject($"Bulb_{index}", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(bulbSize, bulbSize);

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        if (bulbSprite != null)
        {
            img.sprite = bulbSprite;
        }
        bulbs.Add(img);
        bulbBaseScales.Add(Vector3.one);
    }

    private void Update()
    {
        if (targetRect != null && (Mathf.Abs(targetRect.rect.width - lastBuiltSize.x) > 4f || Mathf.Abs(targetRect.rect.height - lastBuiltSize.y) > 4f))
        {
            if (targetRect.rect.width > 10f && targetRect.rect.height > 10f)
            {
                RebuildChain();
            }
        }

        int count = bulbs.Count;
        if (count == 0) return;

        float beat = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.BeatFlash : 0f;
        float energy = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.NormalizedEnergy : 0.4f;
        float t = Time.unscaledTime * chaseSpeed + phaseOffset * 10f;

        for (int i = 0; i < count; i++)
        {
            Image img = bulbs[i];
            if (img == null) continue;

            // Smooth marquee chase + alternating bright diode peak
            float wave = 0.5f + 0.5f * Mathf.Sin((i * 0.9f) - t);
            float sharp = Mathf.Pow(wave, 2.2f);
            float palT = Mathf.Repeat(i * waveDensity - t * 0.045f + phaseOffset, 1f);
            Color c = EvaluateNeon(palT);
            c = Color.Lerp(c, Color.white, sharp * 0.35f + beat * 0.25f);
            c.a = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, sharp * 0.72f + energy * 0.22f + beat * beatPulseStrength));
            img.color = c;

            float sc = Mathf.Lerp(0.76f, 1.32f, sharp * 0.78f + beat * 0.28f);
            img.transform.localScale = bulbBaseScales[i] * sc;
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
