using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BonusItemGlow : MonoBehaviour
{
    [SerializeField] private Color glowColor = new Color(0.16f, 1f, 0.45f, 0.88f);
    [SerializeField] private float minScale = 1.05f;
    [SerializeField] private float maxScale = 1.38f;
    [SerializeField] private float minAlpha = 0.56f;
    [SerializeField] private float maxAlpha = 0.94f;
    [SerializeField] private float pulseSpeed = 4.2f;

    private SpriteRenderer sr;
    private Vector3 baseLocalScale = Vector3.one;
    private float phase;

    public Color GlowColor
    {
        get => glowColor;
        set => glowColor = value;
    }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseLocalScale = transform.localScale;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (sr == null)
        {
            return;
        }

        float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed + phase);
        float sc = Mathf.Lerp(minScale, maxScale, p);
        transform.localScale = baseLocalScale * sc;

        Color c = glowColor;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, p);
        sr.color = c;
    }
}
