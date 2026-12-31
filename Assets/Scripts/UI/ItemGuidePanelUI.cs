using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// HELP submenu in MainMenu (live-localized EN + DE):
/// Displays both Snack energy values (Kilojoule) AND Bonus & Malus items cleanly.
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

    [Serializable]
    public struct SnackEnergyRow
    {
        public string nameKey;
        public int kilojoules;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI kjText;
    }

    [Header("Panel Wiring")]
    [SerializeField] private GameObject returnPanelRoot;
    [SerializeField] private GameObject optionsMenuRoot;
    [SerializeField] private TextMeshProUGUI headerText;
    [SerializeField] private TextMeshProUGUI snacksSectionHeader;
    [SerializeField] private TextMeshProUGUI itemsSectionHeader;
    [SerializeField] private Button backButton;
    [SerializeField] private SnackEnergyRow[] snackRows;
    [SerializeField] private GuideRow[] rows;

    [Header("Tag Colors (Hybrid Semantic)")]
    [SerializeField] private Color bonusTagColor = new Color(0.235f, 0.902f, 0.478f, 1f); // Semantic Bonus Green #3CE67A
    [SerializeField] private Color malusTagColor = new Color(1.000f, 0.000f, 0.498f, 1f); // Sunset Magenta #FF007F

    public SnackEnergyRow[] SnackRows => snackRows;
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
        if (returnPanelRoot != null) returnPanelRoot.SetActive(false);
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
        if (returnPanelRoot != null)
        {
            returnPanelRoot.SetActive(true);
            MenuBackgroundPause.SetPaused(false);
        }
        else if (optionsMenuRoot != null)
        {
            optionsMenuRoot.SetActive(true);
            MenuBackgroundPause.SetPaused(true);
        }
        else
        {
            MenuBackgroundPause.SetPaused(false);
        }
    }

    public void Refresh()
    {
        if (headerText != null)
        {
            headerText.text = LocalizationManager.Get("title_help");
        }
        if (snacksSectionHeader != null)
        {
            snacksSectionHeader.text = LocalizationManager.Get("hdr_help_snacks");
        }
        if (itemsSectionHeader != null)
        {
            itemsSectionHeader.text = LocalizationManager.Get("hdr_help_items");
        }
        if (snackRows != null)
        {
            for (int i = 0; i < snackRows.Length; i++)
            {
                var sr = snackRows[i];
                if (sr.nameText != null && !string.IsNullOrEmpty(sr.nameKey))
                {
                    sr.nameText.text = LocalizationManager.Get(sr.nameKey);
                }
                if (sr.kjText != null)
                {
                    sr.kjText.text = $"{sr.kilojoules} KJ";
                    sr.kjText.color = SnackinatorTheme.SunGold;
                }
            }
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
