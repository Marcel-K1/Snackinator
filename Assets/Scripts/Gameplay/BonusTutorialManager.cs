using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-5)]
public class BonusTutorialManager : MonoBehaviour
{
    public const string TutorialModeKey = "Snackinator_TutorialMode";

    public static BonusTutorialManager Instance { get; private set; }

    public static bool IsTutorialEnabled
    {
        get => PlayerPrefs.GetInt(TutorialModeKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(TutorialModeKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    [Header("Tutorial Popup UI")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Image itemIconImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI bodyText;
    [SerializeField] private Button continueButton;
    [SerializeField] private PauseMenu pauseMenu;

    private readonly HashSet<SnackItemType> explainedTypes = new HashSet<SnackItemType>();

    public bool IsPanelOpen { get; private set; }
    public bool HasExplained(SnackItemType type) => explainedTypes.Contains(type);

    private void Awake()
    {
        Instance = this;
        IsPanelOpen = false;
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
    }

    private void OnEnable()
    {
        Snack.OnSnackCaught += HandleSnackCaught;
    }

    private void OnDisable()
    {
        Snack.OnSnackCaught -= HandleSnackCaught;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsPanelOpen = false;
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null || !IsTutorialEnabled) return;

        SnackItemType type = snack.ItemType;
        if (type == SnackItemType.Regular || explainedTypes.Contains(type)) return;

        explainedTypes.Add(type);
        ShowPanelFor(type, snack.GetComponent<SpriteRenderer>()?.sprite);
    }

    private void ShowPanelFor(SnackItemType type, Sprite icon)
    {
        string titleKey = "tut_default_t";
        string bodyKey = "tut_default_b";
        Color titleColor = new Color(1.000f, 0.722f, 0.180f);

        switch (type)
        {
            case SnackItemType.MagnetPowerUp:
                titleKey = "tut_magnet_t"; bodyKey = "tut_magnet_b";
                titleColor = new Color(0.157f, 0.898f, 0.753f); // Mint
                break;
            case SnackItemType.TimeBonusPowerUp:
                titleKey = "tut_time_t"; bodyKey = "tut_time_b";
                titleColor = new Color(1.000f, 0.722f, 0.180f); // Amber
                break;
            case SnackItemType.Hazard:
                titleKey = "tut_hazard_t"; bodyKey = "tut_hazard_b";
                titleColor = new Color(1.000f, 0.200f, 0.267f); // Signal Red
                break;
            case SnackItemType.FeverPowerUp:
                titleKey = "tut_fever_t"; bodyKey = "tut_fever_b";
                titleColor = new Color(1.000f, 0.353f, 0.306f); // Coral
                break;
            case SnackItemType.ShrinkTrayMalus:
                titleKey = "tut_shrink_t"; bodyKey = "tut_shrink_b";
                titleColor = new Color(1.000f, 0.200f, 0.267f); // Signal Red
                break;
            case SnackItemType.SkewTrayMalus:
                titleKey = "tut_skew_t"; bodyKey = "tut_skew_b";
                titleColor = new Color(1.000f, 0.722f, 0.180f); // Amber
                break;
            case SnackItemType.ReturnCatchPowerUp:
                titleKey = "tut_return_t"; bodyKey = "tut_return_b";
                titleColor = new Color(0.157f, 0.898f, 0.753f); // Mint
                break;
        }

        if (itemIconImage != null)
        {
            itemIconImage.sprite = icon;
            itemIconImage.enabled = icon != null;
            itemIconImage.preserveAspect = true;
        }
        if (titleText != null)
        {
            titleText.text = LocalizationManager.Get(titleKey);
            titleText.color = titleColor;
        }
        if (bodyText != null)
        {
            bodyText.text = LocalizationManager.Get(bodyKey);
        }

        IsPanelOpen = true;
        Time.timeScale = 0f;
        if (tutorialPanel != null) tutorialPanel.SetActive(true);
    }

    public void ContinueGame()
    {
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
        IsPanelOpen = false;
        if (pauseMenu == null || !pauseMenu.GameIsPaused)
        {
            Time.timeScale = 1f;
        }
    }
}
