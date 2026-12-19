using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopAndMetaUI : MonoBehaviour
{
    [Header("MainMenu Compact Header")]
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI highscoreBadgeText;

    [Header("Shop Panel (Only Working Content!)")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private TextMeshProUGUI shopCoinsText;
    [SerializeField] private TextMeshProUGUI shopMissionText;
    [SerializeField] private TextMeshProUGUI plateUpgradeText;
    [SerializeField] private Button plateUpgradeButton;
    [SerializeField] private TextMeshProUGUI magnetUpgradeText;
    [SerializeField] private Button magnetUpgradeButton;

    [Header("Skins (4 Buttons)")]
    [SerializeField] private Button[] skinButtons;
    [SerializeField] private TextMeshProUGUI[] skinButtonLabels;

    [Header("Leaderboard Panel (Local Named Top 5)")]
    [SerializeField] private GameObject leaderboardPanel;
    [SerializeField] private TextMeshProUGUI leaderboardText;
    [SerializeField] private TextMeshProUGUI leaderboardStatsText;

    private void Start()
    {
        if (shopPanel != null)
        {
            shopPanel.SetActive(false);
        }
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(false);
        }
        RefreshAll();
    }

    public void OpenShop()
    {
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(false);
        }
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

    public void OpenLeaderboard()
    {
        if (shopPanel != null)
        {
            shopPanel.SetActive(false);
        }
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(true);
        }
        RefreshAll();
    }

    public void CloseLeaderboard()
    {
        if (leaderboardPanel != null)
        {
            leaderboardPanel.SetActive(false);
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
        if (shopMissionText != null)
        {
            shopMissionText.text = $"AKTIVE MISSION: {ProgressionManager.GetCurrentMissionDescription()} (+{ProgressionManager.GetCurrentMissionReward()} C)";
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
                    skinButtonLabels[i].text = $"{skin.displayName}\n{skin.cost} C";
                }
            }

            if (skinButtons != null && i < skinButtons.Length && skinButtons[i] != null)
            {
                skinButtons[i].interactable = !active && (unlocked || d.coins >= skin.cost);
            }
        }

        if (leaderboardText != null)
        {
            List<LeaderboardEntry> entries = ProgressionManager.GetLeaderboard();
            var sb = new StringBuilder();
            if (entries.Count == 0)
            {
                sb.Append("Noch keine Einträge gespeichert.\nSpiele eine Runde und trage deinen Namen ein!");
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    LeaderboardEntry e = entries[i];
                    string colorHex = i == 0 ? "#FFD23F" : (i == 1 ? "#7DF2FF" : "#E8F0FF");
                    sb.AppendLine($"<color={colorHex}>#{i + 1}   {e.playerName.ToUpperInvariant()}</color>   —   <b>{e.score} PKT</b>");
                }
            }
            leaderboardText.text = sb.ToString().TrimEnd();
        }

        if (leaderboardStatsText != null)
        {
            leaderboardStatsText.text = $"RUNS: {d.totalRuns}   |   SNACKS GEFANGEN: {d.totalSnacksCaught}";
        }
    }
}
