using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Clean, live-localized (EN + DE) Bonus & Malus item overview panel inside Settings.
/// Shows icon, BONUS/MALUS tag, item title, and concise effect/duration description.
/// </summary>
public class ItemGuidePanelUI : MonoBehaviour
{
    [Serializable]
    public struct GuideRow
    {
        public string titleKey;
        public string descKey;
        public bool isMalus;
        public TextMeshProUGUI tagText;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descText;
    }

    [Header("Panel Wiring")]
    [SerializeField] private GameObject optionsMenuRoot;
    [SerializeField] private TextMeshProUGUI headerText;
    [SerializeField] private Button backButton;
    [SerializeField] private GuideRow[] rows;

    [Header("Tag Colors (Hybrid Semantic)")]
    [SerializeField] private Color bonusTagColor = new Color(0.235f, 0.902f, 0.478f, 1f); // Semantic Bonus Green #3CE67A
    [SerializeField] private Color malusTagColor = new Color(1.000f, 0.000f, 0.498f, 1f); // Sunset Magenta #FF007F

    public GuideRow[] Rows => rows;
    public Button BackButton => backButton;

    private void Awake()
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(Close);
        }
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        Refresh();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(GameLanguage lang) => Refresh();

    public void Open()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        UINeonButtonStyle.ResetFocusState();
        MenuBackgroundPause.SetPaused(true);
        if (optionsMenuRoot != null) optionsMenuRoot.SetActive(false);
        gameObject.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        UINeonButtonStyle.ResetFocusState();
        gameObject.SetActive(false);
        if (optionsMenuRoot != null) optionsMenuRoot.SetActive(true);
        MenuBackgroundPause.SetPaused(optionsMenuRoot != null);
    }

    public void Refresh()
    {
        if (headerText != null)
        {
            headerText.text = LocalizationManager.Get("title_items_guide");
        }
        if (rows == null) return;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            if (r.tagText != null)
            {
                r.tagText.text = LocalizationManager.Get(r.isMalus ? "tag_malus" : "tag_bonus");
                r.tagText.color = r.isMalus ? malusTagColor : bonusTagColor;
            }
            if (r.titleText != null && !string.IsNullOrEmpty(r.titleKey))
            {
                r.titleText.text = LocalizationManager.Get(r.titleKey);
            }
            if (r.descText != null && !string.IsNullOrEmpty(r.descKey))
            {
                r.descText.text = LocalizationManager.Get(r.descKey);
            }
        }
    }
}
