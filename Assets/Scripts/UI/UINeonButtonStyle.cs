using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Unified Hybrid 3-state button styling across ALL menus, submenus, Win & Loose screens:
/// - Normal: calm Obsidian/Indigo fill, subtle border (except START default = Laser Cobalt #004DFF outline).
/// - Hover:  exclusive Laser Cobalt (#004DFF) neon rim on hovered button; START outline turns OFF & dims label gently!
/// - Press:  Sunset Magenta (#FF007F) fill + Magenta neon rim, ONLY while pressed.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class UINeonButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Default State")]
    [SerializeField] private bool highlightOutlineByDefault = false;

    [Header("Hybrid Fill Colors (Obsidian / Deep Indigo / Sunset Magenta)")]
    [SerializeField] private Color normalFillColor = new Color(0.067f, 0.082f, 0.173f, 0.97f);     // Obsidian-Indigo
    [SerializeField] private Color defaultLitFillColor = new Color(0.098f, 0.110f, 0.220f, 0.98f); // #191C38 Deep Indigo
    [SerializeField] private Color pressedFillColor = new Color(1.000f, 0.000f, 0.498f, 1.00f);    // #FF007F Sunset Magenta (ONLY on Press!)
    [SerializeField] private Color disabledFillColor = new Color(0.043f, 0.051f, 0.106f, 0.72f);

    [Header("9-Sliced Laser Cobalt Neon LED Rim (Inspector)")]
    [SerializeField] private Sprite neonRimSprite;
    [SerializeField] private Vector2 rimOutset = new Vector2(10f, 10f);
    [SerializeField] private Color activeRimColor = new Color(0.000f, 0.302f, 1.000f, 1.00f);      // #004DFF Laser Cobalt
    [SerializeField] private Color pressedRimColor = new Color(1.000f, 0.000f, 0.498f, 1.00f);     // #FF007F Sunset Magenta
    [Range(0f, 1f)] [SerializeField] private float defaultRimAlpha = 0.94f;
    [Range(0f, 1f)] [SerializeField] private float hoverRimAlpha = 1.00f;
    [Range(0f, 0.6f)] [SerializeField] private float neonCoreWhiten = 0.16f;
    [Range(0.4f, 1f)] [SerializeField] private float dimmedLabelAlpha = 0.68f;

    [Header("Subtle Base Outline")]
    [SerializeField] private Color normalOutlineColor = new Color(0.220f, 0.251f, 0.439f, 0.65f);
    [SerializeField] private Vector2 innerOutlineDistance = new Vector2(2.4f, -2.4f);
    [SerializeField] private float musicBreathWeight = 0.10f;
    [SerializeField] private float colorLerpSpeed = 24f;

    private static UINeonButtonStyle activeHoveredButton;

    private Image targetImage;
    private Image neonRimImage;
    private Outline innerOutline;
    private Button button;
    private TextMeshProUGUI labelText;
    private Color baseLabelColor = Color.white;
    private bool isHovered;
    private bool isPressed;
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
        labelText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (labelText != null) baseLabelColor = labelText.color;

        var outlines = GetComponents<Outline>();
        innerOutline = (outlines != null && outlines.Length >= 1) ? outlines[0] : gameObject.AddComponent<Outline>();
        innerOutline.effectDistance = innerOutlineDistance;
        innerOutline.useGraphicAlpha = false;
        if (outlines != null && outlines.Length >= 2) outlines[1].enabled = false;

        Transform existingRim = transform.Find("NeonLedRim");
        neonRimImage = existingRim != null ? existingRim.GetComponent<Image>() : null;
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
        if (neonRimSprite != null) neonRimImage.sprite = neonRimSprite;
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
        defaultLitFillColor = fill;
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

        float energy = 0f;
        if (MenuMusicReactiveLights.Instance != null) energy = MenuMusicReactiveLights.Instance.NormalizedEnergy;
        else if (MusicReactiveVendingLEDs.Instance != null) energy = MusicReactiveVendingLEDs.Instance.NormalizedEnergy;

        float breath = 1f + energy * musicBreathWeight;
        Color targetFill = !interactable ? disabledFillColor : (isPressed ? pressedFillColor : (glowOutline ? defaultLitFillColor : normalFillColor));
        Color targetInner = normalOutlineColor;
        Color targetRim = new Color(1f, 1f, 1f, 0f);

        if (glowOutline)
        {
            Color baseCol = isPressed ? pressedRimColor : activeRimColor;
            Color rimCol = Color.Lerp(baseCol, Color.white, neonCoreWhiten);
            float rimAlpha = (isHovered || isPressed) ? hoverRimAlpha : defaultRimAlpha;
            rimCol.a = Mathf.Clamp01(rimAlpha * breath);
            targetRim = rimCol;
            targetInner = Color.Lerp(baseCol, Color.white, 0.25f);
        }

        float blend = Mathf.Clamp01(Time.unscaledDeltaTime * colorLerpSpeed);
        targetImage.color = Color.Lerp(targetImage.color, targetFill, blend);
        innerOutline.effectColor = Color.Lerp(innerOutline.effectColor, targetInner, blend);
        if (neonRimImage != null && neonRimImage.sprite != null)
        {
            neonRimImage.color = Color.Lerp(neonRimImage.color, targetRim, blend);
        }

        if (labelText != null)
        {
            float targetAlpha = !interactable ? 0.50f : ((highlightOutlineByDefault && otherHovered && !isHovered && !isPressed) ? dimmedLabelAlpha : baseLabelColor.a);
            Color lc = labelText.color;
            lc.a = Mathf.Lerp(lc.a, targetAlpha, blend);
            labelText.color = lc;
        }
    }

    private void ApplyImmediate()
    {
        if (targetImage == null || innerOutline == null) return;
        bool interactable = button == null || button.interactable;
        bool otherHovered = activeHoveredButton != null && activeHoveredButton != this && activeHoveredButton.isActiveAndEnabled;
        bool glowOutline = interactable && (isHovered || isPressed || (highlightOutlineByDefault && !otherHovered));
        IsOutlineLitNow = glowOutline;

        targetImage.color = !interactable ? disabledFillColor : (isPressed ? pressedFillColor : (glowOutline ? defaultLitFillColor : normalFillColor));
        innerOutline.effectDistance = innerOutlineDistance;

        if (glowOutline)
        {
            Color baseCol = isPressed ? pressedRimColor : activeRimColor;
            Color rimCol = Color.Lerp(baseCol, Color.white, neonCoreWhiten);
            rimCol.a = (isHovered || isPressed) ? hoverRimAlpha : defaultRimAlpha;
            innerOutline.effectColor = Color.Lerp(baseCol, Color.white, 0.25f);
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

        if (labelText != null)
        {
            Color lc = baseLabelColor;
            lc.a = !interactable ? 0.50f : ((highlightOutlineByDefault && otherHovered && !isHovered && !isPressed) ? dimmedLabelAlpha : baseLabelColor.a);
            labelText.color = lc;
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
        ApplyImmediate();
    }

    public void OnPointerUp(PointerEventData eventData) => isPressed = false;
}
