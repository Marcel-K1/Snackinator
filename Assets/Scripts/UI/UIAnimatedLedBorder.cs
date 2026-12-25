using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class UIAnimatedLedBorder : MonoBehaviour
{
    [Header("LED Strip Appearance")]
    [SerializeField] private float borderThickness = 6f;
    [SerializeField] private float outset = 3f;
    [SerializeField] private float chaseSpeed = 0.48f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private float minAlpha = 0.62f;
    [SerializeField] private float maxAlpha = 1.0f;
    [SerializeField] private float beatPulseStrength = 0.35f;
    [SerializeField] private Sprite stripSprite;

    [Header("Vibrant 80s Disco Colors (No Blue/Purple Monotony!)")]
    [SerializeField] private Color[] discoColors =
    {
        new Color(1.000f, 0.353f, 0.306f, 1f), // Coral #FF5A4E
        new Color(1.000f, 0.722f, 0.180f, 1f), // Amber Gold #FFB82E
        new Color(0.157f, 0.898f, 0.753f, 1f), // Mint / Turq #28E5C0
        new Color(1.000f, 0.957f, 0.839f, 1f), // Warm White #FFF4D6
        new Color(1.000f, 0.200f, 0.267f, 1f), // Signal Red #FF3344
    };

    private Image[] edges;

    private void Awake()
    {
        EnsureEdges();
    }

    private void EnsureEdges()
    {
        Transform holder = transform.Find("AnimatedLedBorder");
        if (holder == null)
        {
            var go = new GameObject("AnimatedLedBorder", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            go.transform.SetAsLastSibling();
            var hrt = go.GetComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = new Vector2(-outset, -outset);
            hrt.offsetMax = new Vector2(outset, outset);
            holder = go.transform;
        }

        edges = new Image[4];
        edges[0] = CreateOrGetEdge(holder, "LED_Top",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, borderThickness));
        edges[1] = CreateOrGetEdge(holder, "LED_Right",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(borderThickness, 0f));
        edges[2] = CreateOrGetEdge(holder, "LED_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, borderThickness));
        edges[3] = CreateOrGetEdge(holder, "LED_Left",   new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(borderThickness, 0f));
    }

    private Image CreateOrGetEdge(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 sizeDelta)
    {
        Transform existing = parent.Find(name);
        GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
        if (existing == null) go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizeDelta;

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        if (stripSprite != null && img.sprite == null)
        {
            img.sprite = stripSprite;
            img.type = Image.Type.Simple;
        }
        return img;
    }

    private void Update()
    {
        if (edges == null || edges.Length < 4)
        {
            return;
        }

        float beat = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.BeatFlash : 0f;
        float energy = MenuMusicReactiveLights.Instance != null ? MenuMusicReactiveLights.Instance.NormalizedEnergy : 0.35f;
        float t = Time.unscaledTime * chaseSpeed + phaseOffset;
        float alpha = Mathf.Clamp01(Mathf.Lerp(minAlpha, maxAlpha, energy * 0.65f + beat * beatPulseStrength));

        for (int i = 0; i < 4; i++)
        {
            Image img = edges[i];
            if (img == null) continue;
            Color c = EvaluateDisco(t + i * 0.22f);
            c = Color.Lerp(c, Color.white, beat * 0.24f);
            c.a = alpha;
            img.color = c;
        }
    }

    private Color EvaluateDisco(float t)
    {
        if (discoColors == null || discoColors.Length == 0) return Color.white;
        if (discoColors.Length == 1) return discoColors[0];
        float seg = Mathf.Repeat(t, 1f) * discoColors.Length;
        int i0 = Mathf.FloorToInt(seg) % discoColors.Length;
        int i1 = (i0 + 1) % discoColors.Length;
        return Color.Lerp(discoColors[i0], discoColors[i1], seg - Mathf.Floor(seg));
    }
}
