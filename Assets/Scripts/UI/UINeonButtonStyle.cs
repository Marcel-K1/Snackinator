using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Unified Hybrid 3-state button styling across ALL menus, submenus, Win & Loose screens:
/// - Normal: calm Obsidian/Indigo fill, subtle border (except START default = Laser Cobalt #004DFF outline).
/// - Hover/Focus: exclusive Laser Cobalt (#004DFF) neon rim on focused button; START turns OFF
///   and stays OFF across gaps/exits until START itself is hovered again or menu re-enables!
/// - Press:  Sunset Magenta (#FF007F) fill + Magenta neon rim, ONLY while pressed.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class UINeonButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Header("Default & Active Toggle State")]
    [SerializeField] private bool highlightOutlineByDefault = false;
    [SerializeField] private bool disableAutomaticNavigation = true;
    [SerializeField] private bool isSelectedState = false;
    [SerializeField] private Color selectedFillColor = new Color(0.135f, 0.105f, 0.285f, 0.98f);   // Sleek Deep Indigo-Plum
    [SerializeField] private Color selectedOutlineColor = new Color(1.000f, 0.690f, 0.000f, 1.00f); // Amber Gold #FFB000
    [Range(0f, 1f)] [SerializeField] private float selectedRimAlpha = 0.86f;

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

    [Header("Random Colorful Hybrid Outline Accents (NO generic turquoise)")]
    [SerializeField] private bool useRandomAccentOutline = true;
    [SerializeField] private Color[] randomAccentPalette =
    {
        new Color(0.000f, 0.302f, 1.000f, 1f), // Laser Cobalt #004DFF
        new Color(1.000f, 0.000f, 0.498f, 1f), // Sunset Magenta #FF007F
        new Color(1.000f, 0.690f, 0.000f, 1f), // Amber Glow #FFB000
        new Color(0.553f, 0.000f, 1.000f, 1f), // Ultra-Violet #8D00FF
        new Color(1.000f, 0.898f, 0.000f, 1f), // Sun Gold #FFE500
        new Color(1.000f, 0.239f, 0.353f, 1f), // Coral Neon #FF3D5A
    };

    [Header("Curated Random Press/Selection Colors (NOT hardcoded Pink!)")]
    [SerializeField] private bool useRandomPressColor = true;
    [SerializeField] private Color[] randomPressPalette =
    {
        new Color(0.000f, 0.302f, 1.000f, 1f), // Laser Cobalt #004DFF
        new Color(0.902f, 0.000f, 0.404f, 1f), // Sunset Magenta #E60067
        new Color(0.553f, 0.000f, 1.000f, 1f), // Ultra-Violet #8D00FF
        new Color(0.851f, 0.467f, 0.000f, 1f), // Deep Amber-Orange #D97700
        new Color(0.902f, 0.180f, 0.302f, 1f), // Coral Crimson #E62E4D
        new Color(0.267f, 0.200f, 1.000f, 1f), // Royal Cobalt-Violet #4433FF
    };

    [Header("Subtle Base Outline")]
    [SerializeField] private Color normalOutlineColor = new Color(0.220f, 0.251f, 0.439f, 0.65f);
    [SerializeField] private Vector2 innerOutlineDistance = new Vector2(2.4f, -2.4f);
    [SerializeField] private float musicBreathWeight = 0.10f;
    [SerializeField] private float colorLerpSpeed = 24f;

    private static event System.Action OnFocusStateChanged;
    private static UINeonButtonStyle activePointerButton;
    private static UINeonButtonStyle activeSelectedButton;
    private static bool defaultOutlineSuppressed;
    private static int lastRandomAccentIndex = -1;
    private static int lastRandomPressIndex = -1;

    private Image targetImage;
    private Image neonRimImage;
    private Outline innerOutline;
    private Button button;
    private TextMeshProUGUI labelText;
    private Color baseLabelColor = Color.white;
    private Color currentRimColor;
    private bool hasCurrentRimColor;
    private Color currentPressColor;
    private bool hasCurrentPressColor;
    private bool isHovered;
    private bool isPressed;
    private bool isKeyboardSelected;
    private bool initialized;

    public bool HighlightOutlineByDefault => highlightOutlineByDefault;
    public bool IsSelectedState => isSelectedState;
    public Color CurrentAccentColor => hasCurrentRimColor ? currentRimColor : activeRimColor;
    public Color CurrentPressColor => hasCurrentPressColor ? currentPressColor : pressedFillColor;
    public bool IsHovered => isHovered;
    public bool IsPressed => isPressed;
    public bool IsOutlineLitNow { get; private set; }
    public Sprite NeonRimSprite => neonRimSprite;
    public Image NeonRimImage => neonRimImage;

    public static void ResetHoveredForTest() => ResetFocusState();

    public static void ResetFocusState()
    {
        activePointerButton = null;
        activeSelectedButton = null;
        defaultOutlineSuppressed = false;
        OnFocusStateChanged?.Invoke();
    }

    private void Awake()
    {
        EnsureRefs();
        if (button != null)
        {
            if (button.transition == Selectable.Transition.ColorTint)
            {
                button.transition = Selectable.Transition.None;
            }
            if (disableAutomaticNavigation)
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }
        ApplyImmediate();
    }

    private void OnEnable()
    {
        OnFocusStateChanged += HandleFocusStateChanged;
        isHovered = false;
        isPressed = false;
        isKeyboardSelected = false;
        if (activePointerButton != null && !activePointerButton.isActiveAndEnabled) activePointerButton = null;
        if (activeSelectedButton != null && !activeSelectedButton.isActiveAndEnabled) activeSelectedButton = null;
        if (highlightOutlineByDefault)
        {
            defaultOutlineSuppressed = false;
        }
        EnsureRefs();
        SyncRimGeometry();
        ApplyImmediate();
    }

    private void OnDisable()
    {
        OnFocusStateChanged -= HandleFocusStateChanged;
        isHovered = false;
        isPressed = false;
        isKeyboardSelected = false;
        if (activePointerButton == this) activePointerButton = null;
        if (activeSelectedButton == this) activeSelectedButton = null;
    }

    private void HandleFocusStateChanged()
    {
        ApplyImmediate();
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
        if (outlines != null && outlines.Length > 0)
        {
            innerOutline = outlines[0];
            for (int i = 0; i < outlines.Length; i++)
            {
                if (outlines[i] != null) outlines[i].enabled = false;
            }
        }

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

        SyncRimGeometry();
    }

    private void SyncRimGeometry()
    {
        if (neonRimImage == null) return;
        float btnPpu = (targetImage != null && targetImage.pixelsPerUnitMultiplier > 0.01f)
            ? targetImage.pixelsPerUnitMultiplier
            : 1f;
        var rimRt = neonRimImage.rectTransform;
        rimRt.anchorMin = Vector2.zero;
        rimRt.anchorMax = Vector2.one;
        float ox = rimOutset.x / btnPpu;
        float oy = rimOutset.y / btnPpu;
        rimRt.offsetMin = new Vector2(-ox, -oy);
        rimRt.offsetMax = new Vector2(ox, oy);
        neonRimImage.raycastTarget = false;
        neonRimImage.type = Image.Type.Sliced;
        neonRimImage.fillCenter = false;
        neonRimImage.pixelsPerUnitMultiplier = btnPpu;
        if (neonRimSprite != null) neonRimImage.sprite = neonRimSprite;
    }

    public void SyncRimNow()
    {
        EnsureRefs();
        SyncRimGeometry();
        ApplyImmediate();
    }

    public void SetHighlightOutlineByDefault(bool value)
    {
        highlightOutlineByDefault = value;
        EnsureRefs();
        SyncRimGeometry();
        ApplyImmediate();
    }

    public void SetSelectedState(bool selected)
    {
        isSelectedState = selected;
        EnsureRefs();
        SyncRimGeometry();
        ApplyImmediate();
    }

    private Color PickNextAccentColor()
    {
        if (useRandomAccentOutline && randomAccentPalette != null && randomAccentPalette.Length > 0)
        {
            int nextIdx;
            if (randomAccentPalette.Length == 1)
            {
                nextIdx = 0;
            }
            else
            {
                nextIdx = Random.Range(0, randomAccentPalette.Length);
                if (nextIdx == lastRandomAccentIndex)
                {
                    nextIdx = (nextIdx + 1) % randomAccentPalette.Length;
                }
            }
            lastRandomAccentIndex = nextIdx;
            currentRimColor = randomAccentPalette[nextIdx];
            hasCurrentRimColor = true;
            return currentRimColor;
        }
        currentRimColor = activeRimColor;
        hasCurrentRimColor = true;
        return currentRimColor;
    }

    private Color PickNextPressColor()
    {
        if (useRandomPressColor && randomPressPalette != null && randomPressPalette.Length > 0)
        {
            int nextIdx;
            if (randomPressPalette.Length == 1)
            {
                nextIdx = 0;
            }
            else
            {
                nextIdx = Random.Range(0, randomPressPalette.Length);
                if (nextIdx == lastRandomPressIndex)
                {
                    nextIdx = (nextIdx + 1) % randomPressPalette.Length;
                }
            }
            lastRandomPressIndex = nextIdx;
            currentPressColor = randomPressPalette[nextIdx];
            hasCurrentPressColor = true;
            currentRimColor = currentPressColor;
            hasCurrentRimColor = true;
            return currentPressColor;
        }
        currentPressColor = pressedFillColor;
        hasCurrentPressColor = true;
        return currentPressColor;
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

    private bool IsDefaultSuppressed()
    {
        if (!highlightOutlineByDefault) return false;
        bool otherFocused =
            (activePointerButton != null && activePointerButton != this && activePointerButton.isActiveAndEnabled) ||
            (activeSelectedButton != null && activeSelectedButton != this && activeSelectedButton.isActiveAndEnabled);
        return otherFocused || defaultOutlineSuppressed;
    }

    private void Update()
    {
        if (targetImage == null) return;
        bool interactable = button == null || button.interactable;
        bool suppressed = IsDefaultSuppressed();
        bool glowOutline = interactable && (isHovered || isPressed || isKeyboardSelected || (highlightOutlineByDefault && !suppressed));
        IsOutlineLitNow = glowOutline;

        float energy = 0f;
        if (MenuMusicReactiveLights.Instance != null) energy = MenuMusicReactiveLights.Instance.NormalizedEnergy;
        else if (MusicReactiveVendingLEDs.Instance != null) energy = MusicReactiveVendingLEDs.Instance.NormalizedEnergy;

        float breath = 1f + energy * musicBreathWeight;
        Color activePressCol = hasCurrentPressColor ? currentPressColor : pressedFillColor;
        Color restFill = isSelectedState ? selectedFillColor : normalFillColor;
        Color targetFill = !interactable ? disabledFillColor : (isPressed ? activePressCol : (glowOutline ? (isSelectedState ? selectedFillColor : defaultLitFillColor) : restFill));
        Color targetRim = new Color(1f, 1f, 1f, 0f);

        if (glowOutline)
        {
            Color accent = hasCurrentRimColor ? currentRimColor : activeRimColor;
            Color baseCol = isPressed ? activePressCol : accent;
            Color rimCol = Color.Lerp(baseCol, Color.white, neonCoreWhiten);
            float rimAlpha = (isHovered || isPressed || isKeyboardSelected) ? hoverRimAlpha : defaultRimAlpha;
            rimCol.a = Mathf.Clamp01(rimAlpha * breath);
            targetRim = rimCol;
        }
        else if (interactable && isSelectedState)
        {
            Color selCol = Color.Lerp(selectedOutlineColor, Color.white, neonCoreWhiten * 0.6f);
            selCol.a = Mathf.Clamp01(selectedRimAlpha * (0.94f + energy * musicBreathWeight * 0.5f));
            targetRim = selCol;
        }

        float blend = Mathf.Clamp01(Time.unscaledDeltaTime * colorLerpSpeed);
        targetImage.color = Color.Lerp(targetImage.color, targetFill, blend);
        if (innerOutline != null && innerOutline.enabled) innerOutline.enabled = false;
        if (neonRimImage != null && neonRimImage.sprite != null)
        {
            neonRimImage.color = Color.Lerp(neonRimImage.color, targetRim, blend);
        }

        if (labelText != null)
        {
            float targetAlpha = !interactable ? 0.50f : ((suppressed && !isHovered && !isPressed) ? dimmedLabelAlpha : baseLabelColor.a);
            Color lc = labelText.color;
            lc.a = Mathf.Lerp(lc.a, targetAlpha, blend);
            labelText.color = lc;
        }
    }

    private void ApplyImmediate()
    {
        if (targetImage == null) return;
        bool interactable = button == null || button.interactable;
        bool suppressed = IsDefaultSuppressed();
        bool glowOutline = interactable && (isHovered || isPressed || isKeyboardSelected || (highlightOutlineByDefault && !suppressed));
        IsOutlineLitNow = glowOutline;

        Color activePressCol = hasCurrentPressColor ? currentPressColor : pressedFillColor;
        Color restFill = isSelectedState ? selectedFillColor : normalFillColor;
        targetImage.color = !interactable ? disabledFillColor : (isPressed ? activePressCol : (glowOutline ? (isSelectedState ? selectedFillColor : defaultLitFillColor) : restFill));
        if (innerOutline != null && innerOutline.enabled) innerOutline.enabled = false;

        if (glowOutline)
        {
            Color accent = hasCurrentRimColor ? currentRimColor : activeRimColor;
            Color baseCol = isPressed ? activePressCol : accent;
            Color rimCol = Color.Lerp(baseCol, Color.white, neonCoreWhiten);
            rimCol.a = (isHovered || isPressed || isKeyboardSelected) ? hoverRimAlpha : defaultRimAlpha;
            if (neonRimImage != null)
            {
                neonRimImage.enabled = neonRimImage.sprite != null;
                neonRimImage.color = rimCol;
            }
        }
        else if (interactable && isSelectedState)
        {
            Color selCol = Color.Lerp(selectedOutlineColor, Color.white, neonCoreWhiten * 0.6f);
            selCol.a = selectedRimAlpha;
            if (neonRimImage != null)
            {
                neonRimImage.enabled = neonRimImage.sprite != null;
                neonRimImage.color = selCol;
            }
        }
        else
        {
            if (neonRimImage != null)
            {
                neonRimImage.enabled = neonRimImage.sprite != null;
                neonRimImage.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        if (labelText != null)
        {
            Color lc = baseLabelColor;
            lc.a = !interactable ? 0.50f : ((suppressed && !isHovered && !isPressed) ? dimmedLabelAlpha : baseLabelColor.a);
            labelText.color = lc;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        activePointerButton = this;
        PickNextAccentColor();
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        activeSelectedButton = null;
        defaultOutlineSuppressed = !highlightOutlineByDefault;
        ApplyImmediate();
        OnFocusStateChanged?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        if (activePointerButton == this) activePointerButton = null;
        // Intentionally do NOT clear defaultOutlineSuppressed here so START stays OFF
        // when moving across gaps or empty space until START itself is hovered again!
        ApplyImmediate();
        OnFocusStateChanged?.Invoke();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isPressed = true;
        activePointerButton = this;
        PickNextPressColor();
        defaultOutlineSuppressed = !highlightOutlineByDefault;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        activeSelectedButton = null;
        ApplyImmediate();
        OnFocusStateChanged?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        ApplyImmediate();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (activePointerButton != null && activePointerButton != this) return;
        isKeyboardSelected = true;
        activeSelectedButton = this;
        defaultOutlineSuppressed = !highlightOutlineByDefault;
        ApplyImmediate();
        OnFocusStateChanged?.Invoke();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isKeyboardSelected = false;
        if (activeSelectedButton == this) activeSelectedButton = null;
        ApplyImmediate();
        OnFocusStateChanged?.Invoke();
    }
}
