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
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }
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
        if (Instance == this)
        {
            Instance = null;
        }
        IsPanelOpen = false;
    }

    private void HandleSnackCaught(Snack snack)
    {
        if (snack == null || !IsTutorialEnabled)
        {
            return;
        }

        SnackItemType type = snack.ItemType;
        if (type == SnackItemType.Regular || explainedTypes.Contains(type))
        {
            return;
        }

        explainedTypes.Add(type);
        ShowPanelFor(type, snack.GetComponent<SpriteRenderer>()?.sprite);
    }

    private void ShowPanelFor(SnackItemType type, Sprite icon)
    {
        string title;
        string body;
        Color titleColor;

        switch (type)
        {
            case SnackItemType.MagnetPowerUp:
                title = "SNACK-MAGNET";
                body = "Zieht für kurze Zeit automatisch alle nahen Snacks direkt auf dein Tablett!";
                titleColor = new Color(0.180f, 0.769f, 0.714f); // #2EC4B6
                break;

            case SnackItemType.TimeBonusPowerUp:
                title = "ZEIT-BONUS (+5s)";
                body = "Schenkt dir +5 Sekunden Extra-Zeit und +25 Bonuspunkte für einen höheren Rekord!";
                titleColor = new Color(0.961f, 0.651f, 0.137f); // #F5A623
                break;

            case SnackItemType.Hazard:
                title = "ACHTUNG: GAMMELDOSE!";
                body = "Weiche rot glühenden Dosen aus! Sie brechen deine Combo und kosten -3s & -15 Punkte.";
                titleColor = new Color(0.910f, 0.365f, 0.290f); // #E85D4A
                break;

            case SnackItemType.FeverPowerUp:
                title = "OVERDRIVE (x2)!";
                body = "Verdoppelt für kurze Zeit alle Snack-Punkte zusätzlich zum Combo-Multiplikator!";
                titleColor = new Color(0.961f, 0.651f, 0.137f); // #F5A623
                break;

            default:
                title = "BONUS-ITEM";
                body = "Spezial-Item eingesammelt!";
                titleColor = new Color(1f, 0.85f, 0.25f);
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
            titleText.text = title;
            titleText.color = titleColor;
        }
        if (bodyText != null)
        {
            bodyText.text = body;
        }

        IsPanelOpen = true;
        Time.timeScale = 0f;
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
        }
    }

    public void ContinueGame()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }
        IsPanelOpen = false;
        if (pauseMenu == null || !pauseMenu.GameIsPaused)
        {
            Time.timeScale = 1f;
        }
    }
}
