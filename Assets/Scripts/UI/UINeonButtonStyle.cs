using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Unified 3-state button styling across ALL menus, submenus, Win & Loose screens:
/// - Normal: calm dark fill, quiet subtle outline (except highlightOutlineByDefault on START).
/// - Hover:  calm dark fill stays dark; ONLY the outline glows subtly like the title.
/// - Press:  fill turns Hot Pink (#FF2D95) + illuminated outline.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class UINeonButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Default State")]
    [SerializeField] private bool highlightOutlineByDefault = false;

    [Header("Colors (Subtle Neon Matching Title Outline)")]
    [SerializeField] private Color normalFillColor = new Color(0.075f, 0.105f, 0.220f, 0.96f); // Deep Indigo
    [SerializeField] private Color pressedFillColor = new Color(1.000f, 0.176f, 0.584f, 1.00f); // Hot Pink #FF2D95 (ONLY on Press!)
    [SerializeField] private Color disabledFillColor = new Color(0.045f, 0.062f, 0.130f, 0.72f);
    [SerializeField] private Color normalOutlineColor = new Color(0.24f, 0.31f, 0.52f, 0.45f);
    [SerializeField] private Color[] neonOutlinePalette =
    {
        new Color(1.000f, 0.176f, 0.584f, 0.80f), // Hot Pink
        new Color(0.118f, 0.784f, 1.000f, 0.80f), // Electric Cyan
        new Color(1.000f, 0.722f, 0.180f, 0.78f), // Warm Gold
        new Color(0.157f, 0.898f, 0.753f, 0.80f), // Mint
        new Color(0.616f, 0.306f, 0.867f, 0.80f), // Violet
    };
    [SerializeField] private float cycleSpeed = 0.26f;
    [SerializeField] private Vector2 outlineDistance = new Vector2(3.0f, -3.0f);
    [SerializeField] private float colorLerpSpeed = 16f;

    private Image targetImage;
    private Outline outline;
    private Button button;
    private bool isHovered;
    private bool isPressed;
    private float phase;
    private bool initialized;

    public bool HighlightOutlineByDefault => highlightOutlineByDefault;
    public bool IsHovered => isHovered;
    public bool IsPressed => isPressed;

    private void Awake()
    {
        EnsureRefs();
        // Disable built-in Button tint transitions so UINeonButtonStyle owns visual states cleanly!
        if (button != null && button.transition == Selectable.Transition.ColorTint)
        {
            button.transition = Selectable.Transition.None;
        }
        ApplyImmediate();
    }

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;
        EnsureRefs();
        ApplyImmediate();
    }

    private void OnDisable()
    {
        isHovered = false;
        isPressed = false;
    }

    private void EnsureRefs()
    {
        if (initialized) return;
        initialized = true;
        targetImage = GetComponent<Image>();
        button = GetComponent<Button>();
        outline = GetComponent<Outline>();
        if (outline == null)
        {
            outline = gameObject.AddComponent<Outline>();
        }
        outline.effectDistance = outlineDistance;
        outline.useGraphicAlpha = false;
    }

    public void SetHighlightOutlineByDefault(bool value)
    {
        highlightOutlineByDefault = value;
        EnsureRefs();
        ApplyImmediate();
    }

    public void SetBaseFillColor(Color fill)
    {
        normalFillColor = fill;
        EnsureRefs();
        if (!isPressed && targetImage != null)
        {
            targetImage.color = (button != null && !button.interactable) ? disabledFillColor : normalFillColor;
        }
    }

    private void Update()
    {
        if (targetImage == null || outline == null) return;
        bool interactable = button == null || button.interactable;
        bool glowOutline = interactable && (highlightOutlineByDefault || isHovered || isPressed);

        if (glowOutline)
        {
            phase = Mathf.Repeat(phase + Time.unscaledDeltaTime * cycleSpeed, 1f);
        }

        Color targetFill = !interactable ? disabledFillColor : (isPressed ? pressedFillColor : normalFillColor);
        Color targetOutline = glowOutline ? EvaluateNeon(phase) : normalOutlineColor;

        float blend = Mathf.Clamp01(Time.unscaledDeltaTime * colorLerpSpeed);
        targetImage.color = Color.Lerp(targetImage.color, targetFill, blend);
        outline.effectColor = Color.Lerp(outline.effectColor, targetOutline, blend);
    }

    private void ApplyImmediate()
    {
        if (targetImage == null || outline == null) return;
        bool interactable = button == null || button.interactable;
        bool glowOutline = interactable && (highlightOutlineByDefault || isHovered || isPressed);
        targetImage.color = !interactable ? disabledFillColor : (isPressed ? pressedFillColor : normalFillColor);
        outline.effectColor = glowOutline ? EvaluateNeon(phase) : normalOutlineColor;
        outline.effectDistance = outlineDistance;
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
    public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isPressed = true;
    }
    public void OnPointerUp(PointerEventData eventData) => isPressed = false;

    private Color EvaluateNeon(float t)
    {
        if (neonOutlinePalette == null || neonOutlinePalette.Length == 0) return Color.cyan;
        if (neonOutlinePalette.Length == 1) return neonOutlinePalette[0];
        float seg = Mathf.Repeat(t, 1f) * neonOutlinePalette.Length;
        int i0 = Mathf.FloorToInt(seg) % neonOutlinePalette.Length;
        int i1 = (i0 + 1) % neonOutlinePalette.Length;
        return Color.Lerp(neonOutlinePalette[i0], neonOutlinePalette[i1], seg - Mathf.Floor(seg));
    }
}
