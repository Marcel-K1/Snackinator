using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopAndMetaUI : MonoBehaviour
{
    [Header("MainMenu Compact Header")]
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI missionText;
    [SerializeField] private TextMeshProUGUI highscoreBadgeText;
    [SerializeField] private TextMeshProUGUI highscoreExplainerText;
    [SerializeField] private Toggle tutorialToggle;

    [Header("Shop Panel")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private TextMeshProUGUI shopCoinsText;
    [SerializeField] private TextMeshProUGUI plateUpgradeText;
    [SerializeField] private Button plateUpgradeButton;
    [SerializeField] private TextMeshProUGUI magnetUpgradeText;
    [SerializeField] private Button magnetUpgradeButton;
    [SerializeField] private TextMeshProUGUI topScoresText;

    [Header("Skins (4 Buttons)")]
    [SerializeField] private Button[] skinButtons;
    [SerializeField] private TextMeshProUGUI[] skinButtonLabels;

    private void Start()
    {
        if (shopPanel != null)
        {
            shopPanel.SetActive(false);
        }
        if (tutorialToggle != null)
        {
            tutorialToggle.SetIsOnWithoutNotify(BonusTutorialManager.IsTutorialEnabled);
        }
        RefreshAll();
    }

    public void SetTutorialEnabled(bool enabled)
    {
        BonusTutorialManager.IsTutorialEnabled = enabled;
    }

    public void OpenShop()
    {
        if (shopPanel != null)
        {
            shopPanel.SetActive(true);
        }
        RefreshAll();
    }

    public void CloseShop()
    {
        if (shopPanel != null)
        {
            shopPanel.SetActive(false);
        }
        RefreshAll();
    }

    public void BuyPlateUpgrade()
    {
        ProgressionManager.TryBuyPlateUpgrade();
        RefreshAll();
    }

    public void BuyMagnetUpgrade()
    {
        ProgressionManager.TryBuyMagnetUpgrade();
        RefreshAll();
    }

    public void SelectSkin(int index)
    {
        ProgressionManager.TryBuyOrSelectSkin(index);
        RefreshAll();
    }

    public void RefreshAll()
    {
        ProgressionSaveData d = ProgressionManager.Data;
        int highScore = Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f));
        string coinLine = $"COINS: {d.coins}";

        if (coinsText != null)
        {
            coinsText.text = coinLine;
        }
        if (shopCoinsText != null)
        {
            shopCoinsText.text = coinLine;
        }
        if (highscoreBadgeText != null)
        {
            highscoreBadgeText.text = $"REKORD: {highScore}";
        }
        if (highscoreExplainerText != null)
        {
            highscoreExplainerText.text = string.Empty;
        }
        if (missionText != null)
        {
            missionText.text = $"ZIEL: {ProgressionManager.GetCurrentMissionDescription()} (+{ProgressionManager.GetCurrentMissionReward()} C)";
        }

        int plateCost = ProgressionManager.GetNextPlateUpgradeCost();
        if (plateUpgradeText != null)
        {
            plateUpgradeText.text = plateCost < 0
                ? $"TELLER-BREITE LV.{d.plateWidthLevel} (MAX)"
                : $"TELLER-BREITE LV.{d.plateWidthLevel}  (+8%)  —  {plateCost} C";
        }
        if (plateUpgradeButton != null)
        {
            plateUpgradeButton.interactable = plateCost >= 0 && d.coins >= plateCost;
        }

        int magnetCost = ProgressionManager.GetNextMagnetUpgradeCost();
        if (magnetUpgradeText != null)
        {
            magnetUpgradeText.text = magnetCost < 0
                ? $"MAGNET-DAUER LV.{d.magnetLevel} (MAX)"
                : $"MAGNET-DAUER LV.{d.magnetLevel}  (+1.5s)  —  {magnetCost} C";
        }
        if (magnetUpgradeButton != null)
        {
            magnetUpgradeButton.interactable = magnetCost >= 0 && d.coins >= magnetCost;
        }

        for (int i = 0; i < ProgressionManager.Skins.Length; i++)
        {
            SkinDefinition skin = ProgressionManager.Skins[i];
            bool unlocked = ProgressionManager.IsSkinUnlocked(i);
            bool active = d.selectedSkinIndex == i;

            if (skinButtonLabels != null && i < skinButtonLabels.Length && skinButtonLabels[i] != null)
            {
                if (active)
                {
                    skinButtonLabels[i].text = $"{skin.displayName}\n[AKTIV]";
                }
                else if (unlocked)
                {
                    skinButtonLabels[i].text = $"{skin.displayName}\n[WÄHLEN]";
                }
                else
                {
                    skinButtonLabels[i].text = $"{skin.displayName}\n{skin.cost} COINS";
                }
            }

            if (skinButtons != null && i < skinButtons.Length && skinButtons[i] != null)
            {
                skinButtons[i].interactable = !active && (unlocked || d.coins >= skin.cost);
            }
        }

        if (topScoresText != null)
        {
            var sb = new StringBuilder();
            if (d.topScores == null || d.topScores.Count == 0)
            {
                sb.Append("Noch keine Runs gespeichert.");
            }
            else
            {
                for (int i = 0; i < d.topScores.Count; i++)
                {
                    sb.AppendLine($"#{i + 1}   {d.topScores[i]} Pkt");
                }
            }
            topScoresText.text = sb.ToString().TrimEnd();
        }
    }
}
