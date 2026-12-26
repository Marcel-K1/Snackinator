using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Unified 3-state button styling across ALL menus, submenus, Win & Loose screens:
/// - Normal: calm dark fill, subtle cool outline (except highlightOutlineByDefault on START).
/// - Hover:  calm dark fill stays dark; ONLY the 9-sliced neon LED rim lights up brightly.
/// - Press:  fill turns Hot Pink (#FF2D95) + bright neon LED rim, ONLY while pressed.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class UINeonButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Default State")]
    [SerializeField] private bool highlightOutlineByDefault = false;

    [Header("Fill Colors")]
    [SerializeField] private Color normalFillColor = new Color(0.075f, 0.105f, 0.220f, 0.96f); // Deep Indigo
    [SerializeField] private Color pressedFillColor = new Color(1.000f, 0.176f, 0.584f, 1.00f); // Hot Pink #FF2D95 (ONLY on Press!)
    [SerializeField] private Color disabledFillColor = new Color(0.045f, 0.062f, 0.130f, 0.72f);

    [Header("9-Sliced Pure-White Neon LED Rim (Inspector)")]
    [SerializeField] private Sprite neonRimSprite;
    [SerializeField] private Vector2 rimOutset = new Vector2(10f, 10f);
    [Range(0f, 1f)] [SerializeField] private float defaultRimAlpha = 0.92f;
    [Range(0f, 1f)] [SerializeField] private float hoverRimAlpha = 1.00f;
    [Range(0f, 0.6f)] [SerializeField] private float neonCoreWhiten = 0.18f;

    [Header("Subtle Base Outline & Palette")]
    [SerializeField] private Color normalOutlineColor = new Color(0.26f, 0.34f, 0.58f, 0.55f);
    [SerializeField] private Color[] neonOutlinePalette =
    {
        new Color(1.000f, 0.176f, 0.584f, 1.00f), // Hot Pink
        new Color(0.118f, 0.784f, 1.000f, 1.00f), // Electric Cyan
        new Color(1.000f, 0.722f, 0.180f, 1.00f), // Warm Gold
        new Color(0.157f, 0.898f, 0.753f, 1.00f), // Mint
        new Color(0.616f, 0.306f, 0.867f, 1.00f), // Violet
    };
    [SerializeField] private float cycleSpeed = 0.22f;
    [SerializeField] private Vector2 innerOutlineDistance = new Vector2(2.4f, -2.4f);
    [SerializeField] private float musicBreathWeight = 0.14f;
    [SerializeField] private float colorLerpSpeed = 24f;

    private static UINeonButtonStyle activeHoveredButton;

    private Image targetImage;
    private Image neonRimImage;
    private Outline innerOutline;
    private Button button;
    private bool isHovered;
    private bool isPressed;
    private float phase;
    private bool initialized;

    public bool HighlightOutlineByDefault => highlightOutlineByDefault;
    public bool IsHovered => isHovered;
    public bool IsPressed => isPressed;
    public bool IsOutlineLitNow { get; private set; }
    public Sprite NeonRimSprite => neonRimSprite;
    public Image NeonRimImage => neonRimImage;

    public static void ResetHoveredForTest() => activeHoveredButton = null;

    private void Awake()
    {
        EnsureRefs();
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
        if (activeHoveredButton == this) activeHoveredButton = null;
    }

    private void EnsureRefs()
    {
        if (initialized) return;
        initialized = true;
        targetImage = GetComponent<Image>();
        button = GetComponent<Button>();

        var outlines = GetComponents<Outline>();
        if (outlines != null && outlines.Length >= 1)
        {
            innerOutline = outlines[0];
        }
        else
        {
            innerOutline = gameObject.AddComponent<Outline>();
        }
        innerOutline.effectDistance = innerOutlineDistance;
        innerOutline.useGraphicAlpha = false;

        // Disable legacy second Outline if present from earlier version
        if (outlines != null && outlines.Length >= 2)
        {
            outlines[1].enabled = false;
        }

        // Pure-white 9-sliced neon rim child so dark button borders NEVER darken the LED color!
        Transform existingRim = transform.Find("NeonLedRim");
        if (existingRim != null)
        {
            neonRimImage = existingRim.GetComponent<Image>();
        }
        if (neonRimImage == null)
        {
            var rimGo = new GameObject("NeonLedRim", typeof(RectTransform), typeof(Image));
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.SetAsFirstSibling();
            neonRimImage = rimGo.GetComponent<Image>();
        }
        else
        {
            neonRimImage.transform.SetAsFirstSibling();
        }

        var rimRt = neonRimImage.rectTransform;
        rimRt.anchorMin = Vector2.zero;
        rimRt.anchorMax = Vector2.one;
        rimRt.offsetMin = new Vector2(-rimOutset.x, -rimOutset.y);
        rimRt.offsetMax = new Vector2(rimOutset.x, rimOutset.y);
        neonRimImage.raycastTarget = false;
        neonRimImage.type = Image.Type.Sliced;
        neonRimImage.pixelsPerUnitMultiplier = 1f;
        if (neonRimSprite != null)
        {
            neonRimImage.sprite = neonRimSprite;
        }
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
        if (targetImage == null || innerOutline == null) return;
        bool interactable = button == null || button.interactable;
        bool otherHovered = activeHoveredButton != null && activeHoveredButton != this && activeHoveredButton.isActiveAndEnabled;
        bool glowOutline = interactable && (isHovered || isPressed || (highlightOutlineByDefault && !otherHovered));
        IsOutlineLitNow = glowOutline;

        if (glowOutline)
        {
            phase = Mathf.Repeat(phase + Time.unscaledDeltaTime * cycleSpeed, 1f);
        }

        float energy = 0f;
        if (MenuMusicReactiveLights.Instance != null)
        {
            energy = MenuMusicReactiveLights.Instance.NormalizedEnergy;
        }
        else if (MusicReactiveVendingLEDs.Instance != null)
        {
            energy = MusicReactiveVendingLEDs.Instance.NormalizedEnergy;
        }

        float breath = 1f + energy * musicBreathWeight;
        Color targetFill = !interactable ? disabledFillColor : (isPressed ? pressedFillColor : normalFillColor);
        Color targetInner = normalOutlineColor;
        Color targetRim = new Color(1f, 1f, 1f, 0f);

        if (glowOutline)
        {
            Color baseNeon = EvaluateNeon(phase);
            Color rimCol = Color.Lerp(baseNeon, Color.white, neonCoreWhiten);
            float rimAlpha = (isHovered || isPressed) ? hoverRimAlpha : defaultRimAlpha;
            rimCol.a = Mathf.Clamp01(rimAlpha * breath);
            targetRim = rimCol;
            targetInner = baseNeon;
        }

        float blend = Mathf.Clamp01(Time.unscaledDeltaTime * colorLerpSpeed);
        targetImage.color = Color.Lerp(targetImage.color, targetFill, blend);
        innerOutline.effectColor = Color.Lerp(innerOutline.effectColor, targetInner, blend);
        if (neonRimImage != null && neonRimImage.sprite != null)
        {
            neonRimImage.color = Color.Lerp(neonRimImage.color, targetRim, blend);
        }
    }

    private void ApplyImmediate()
    {
        if (targetImage == null || innerOutline == null) return;
        bool interactable = button == null || button.interactable;
        bool otherHovered = activeHoveredButton != null && activeHoveredButton != this && activeHoveredButton.isActiveAndEnabled;
        bool glowOutline = interactable && (isHovered || isPressed || (highlightOutlineByDefault && !otherHovered));
        IsOutlineLitNow = glowOutline;

        targetImage.color = !interactable ? disabledFillColor : (isPressed ? pressedFillColor : normalFillColor);
        innerOutline.effectDistance = innerOutlineDistance;

        if (glowOutline)
        {
            Color baseNeon = EvaluateNeon(phase);
            Color rimCol = Color.Lerp(baseNeon, Color.white, neonCoreWhiten);
            rimCol.a = (isHovered || isPressed) ? hoverRimAlpha : defaultRimAlpha;
            innerOutline.effectColor = baseNeon;
            if (neonRimImage != null)
            {
                neonRimImage.enabled = neonRimImage.sprite != null;
                neonRimImage.color = rimCol;
            }
        }
        else
        {
            innerOutline.effectColor = normalOutlineColor;
            if (neonRimImage != null)
            {
                neonRimImage.enabled = neonRimImage.sprite != null;
                neonRimImage.color = new Color(1f, 1f, 1f, 0f);
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        activeHoveredButton = this;
        ApplyImmediate();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        if (activeHoveredButton == this) activeHoveredButton = null;
    }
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
