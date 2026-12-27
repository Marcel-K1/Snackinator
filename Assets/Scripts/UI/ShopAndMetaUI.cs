using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopAndMetaUI : MonoBehaviour
{
    [Header("MainMenu Header")]
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI highscoreBadgeText;
    [SerializeField] private TextMeshProUGUI quickLangLabel;
    [SerializeField] private MenuRobotCatcher menuRobotCatcher;

    [Header("Difficulty Mode Selector (Unlocked by Highscore)")]
    [SerializeField] private Button[] difficultyButtons;
    [SerializeField] private TextMeshProUGUI[] difficultyLabels;
    [SerializeField] private Image[] difficultyBackgrounds;

    [Header("Shop Panel (Only Working Content!)")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private TextMeshProUGUI shopCoinsText;
    [SerializeField] private TextMeshProUGUI shopMissionText;
    [SerializeField] private TextMeshProUGUI plateUpgradeText;
    [SerializeField] private Button plateUpgradeButton;
    [SerializeField] private TextMeshProUGUI magnetUpgradeText;
    [SerializeField] private Button magnetUpgradeButton;
    [SerializeField] private TextMeshProUGUI bonusChanceUpgradeText;
    [SerializeField] private Button bonusChanceUpgradeButton;

    [Header("Robot & Tray Skins (4 Buttons)")]
    [SerializeField] private Button[] skinButtons;
    [SerializeField] private TextMeshProUGUI[] skinButtonLabels;

    [Header("Vending Machine Themes (3 Buttons)")]
    [SerializeField] private Button[] themeButtons;
    [SerializeField] private TextMeshProUGUI[] themeButtonLabels;

    [Header("Records / Missions / Badges Panel")]
    [SerializeField] private GameObject leaderboardPanel;
    [SerializeField] private TextMeshProUGUI leaderboardText;
    [SerializeField] private TextMeshProUGUI leaderboardStatsText;
    [SerializeField] private GameObject leaderboardTabContent;
    [SerializeField] private GameObject missionsTabContent;
    [SerializeField] private GameObject achievementsTabContent;
    [SerializeField] private TextMeshProUGUI dailyMissionsText;
    [SerializeField] private TextMeshProUGUI achievementsText;
    [SerializeField] private Image[] tabButtonBackgrounds;

    [Header("Hybrid Palette Colors (SnackinatorTheme)")]
    [SerializeField] private Color activeAccent = new Color(0.000f, 0.302f, 1.000f, 1f);  // Laser Cobalt #004DFF
    [SerializeField] private Color secondaryFill = new Color(0.098f, 0.110f, 0.220f, 1f); // Deep Indigo #191C38
    [SerializeField] private Color lockedFill = new Color(0.051f, 0.059f, 0.125f, 1f);    // #0D0F20
    [SerializeField] private Color darkInk = new Color(0.961f, 0.969f, 1.000f, 1f);       // Ice White #F5F7FF
    [SerializeField] private Color creamInk = new Color(0.961f, 0.969f, 1.000f, 1f);      // Ice White #F5F7FF
    [SerializeField] private Color mutedInk = new Color(0.541f, 0.576f, 0.749f, 1f);      // Muted Lavender #8A93BF

    private int activeRekordeTab;

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        if (menuRobotCatcher == null)
        {
            menuRobotCatcher = FindAnyObjectByType<MenuRobotCatcher>();
        }
        if (shopPanel != null) shopPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        UINeonButtonStyle.ResetFocusState();
        ApplyRekordeTab(0);
        RefreshAll();
    }

    private void HandleLanguageChanged(GameLanguage lang)
    {
        RefreshAll();
    }

    public void ToggleLanguage()
    {
        LocalizationManager.ToggleLanguage();
        RefreshAll();
    }

    public void OpenShop()
    {
        UINeonButtonStyle.ResetFocusState();
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(true);
        MenuBackgroundPause.SetPaused(true);
        RefreshAll();
    }

    public void CloseShop()
    {
        UINeonButtonStyle.ResetFocusState();
        if (shopPanel != null) shopPanel.SetActive(false);
        MenuBackgroundPause.RefreshFromCanvas(shopPanel != null ? shopPanel.transform.parent : null);
        RefreshAll();
    }

    public void OpenLeaderboard()
    {
        UINeonButtonStyle.ResetFocusState();
        if (shopPanel != null) shopPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(true);
        MenuBackgroundPause.SetPaused(true);
        ApplyRekordeTab(activeRekordeTab);
        RefreshAll();
    }

    public void CloseLeaderboard()
    {
        UINeonButtonStyle.ResetFocusState();
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        MenuBackgroundPause.RefreshFromCanvas(leaderboardPanel != null ? leaderboardPanel.transform.parent : null);
        RefreshAll();
    }

    public void ShowLeaderboardTab() { ApplyRekordeTab(0); RefreshAll(); }
    public void ShowMissionsTab() { ApplyRekordeTab(1); RefreshAll(); }
    public void ShowAchievementsTab() { ApplyRekordeTab(2); RefreshAll(); }

    private void ApplyRekordeTab(int tab)
    {
        activeRekordeTab = Mathf.Clamp(tab, 0, 2);
        if (leaderboardTabContent != null) leaderboardTabContent.SetActive(activeRekordeTab == 0);
        if (missionsTabContent != null) missionsTabContent.SetActive(activeRekordeTab == 1);
        if (achievementsTabContent != null) achievementsTabContent.SetActive(activeRekordeTab == 2);

        if (tabButtonBackgrounds != null)
        {
            for (int i = 0; i < tabButtonBackgrounds.Length; i++)
            {
                if (tabButtonBackgrounds[i] != null)
                {
                    bool isActive = (i == activeRekordeTab);
                    if (tabButtonBackgrounds[i].TryGetComponent(out UINeonButtonStyle bs))
                    {
                        bs.SetSelectedState(isActive);
                    }
                    else
                    {
                        tabButtonBackgrounds[i].color = isActive ? activeAccent : secondaryFill;
                    }
                }
            }
        }
    }

    public void SelectDifficulty(int modeIndex)
    {
        if (ProgressionManager.GetSelectedDifficulty() == (GameDifficultyMode)modeIndex)
        {
            return;
        }
        ProgressionManager.TrySelectDifficulty((GameDifficultyMode)modeIndex);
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

    public void BuyBonusChanceUpgrade()
    {
        ProgressionManager.TryBuyBonusChanceUpgrade();
        RefreshAll();
    }

    public void SelectSkin(int index)
    {
        ProgressionManager.TryBuyOrSelectSkin(index);
        if (menuRobotCatcher != null)
        {
            menuRobotCatcher.RefreshSkin();
        }
        RefreshAll();
    }

    public void SelectMachineTheme(int index)
    {
        ProgressionManager.TryBuyOrSelectMachineTheme(index);
        RefreshAll();
    }

    public void RefreshAll()
    {
        ProgressionSaveData d = ProgressionManager.Data;
        int displayHighScore = Mathf.Max(ProgressionManager.GetEffectiveHighScore(), Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f)));
        string coinLine = LocalizationManager.Format("lbl_coins_fmt", d.coins);

        if (coinsText != null) coinsText.text = coinLine;
        if (shopCoinsText != null) shopCoinsText.text = coinLine;
        if (highscoreBadgeText != null) highscoreBadgeText.text = LocalizationManager.Format("lbl_record_fmt", displayHighScore);
        if (quickLangLabel != null) quickLangLabel.text = LocalizationManager.Get("lbl_lang_short");
        if (shopMissionText != null)
        {
            shopMissionText.text = LocalizationManager.Format(
                "shop_mission_fmt",
                ProgressionManager.GetCurrentMissionDescription(),
                ProgressionManager.GetCurrentMissionReward());
        }

        RefreshDifficultyButtons();
        RefreshUpgrades(d);
        RefreshSkins(d);
        RefreshThemes(d);
        RefreshLeaderboardPanel(d);
    }

    private void RefreshDifficultyButtons()
    {
        GameDifficultyMode selected = ProgressionManager.GetSelectedDifficulty();
        for (int i = 0; i < ProgressionManager.Difficulties.Length; i++)
        {
            DifficultyDefinition def = ProgressionManager.Difficulties[i];
            bool unlocked = ProgressionManager.IsDifficultyUnlocked(def.mode);
            bool active = selected == def.mode;

            if (difficultyLabels != null && i < difficultyLabels.Length && difficultyLabels[i] != null)
            {
                if (!unlocked)
                {
                    difficultyLabels[i].text = LocalizationManager.Format("diff_lock_fmt", def.displayName, def.unlockHighscore);
                    difficultyLabels[i].color = mutedInk;
                }
                else if (active)
                {
                    difficultyLabels[i].text = $"{def.displayName}\nx{def.scoreMultiplier:0.##}";
                    difficultyLabels[i].color = darkInk;
                }
                else
                {
                    difficultyLabels[i].text = $"{def.displayName}\nx{def.scoreMultiplier:0.##}";
                    difficultyLabels[i].color = creamInk;
                }
            }

            if (difficultyBackgrounds != null && i < difficultyBackgrounds.Length && difficultyBackgrounds[i] != null)
            {
                if (difficultyBackgrounds[i].TryGetComponent(out UINeonButtonStyle bs))
                {
                    bs.SetSelectedState(unlocked && active);
                }
                else
                {
                    difficultyBackgrounds[i].color = !unlocked ? lockedFill : (active ? activeAccent : secondaryFill);
                }
            }

            if (difficultyButtons != null && i < difficultyButtons.Length && difficultyButtons[i] != null)
            {
                difficultyButtons[i].interactable = unlocked;
            }
        }
    }

    private void RefreshUpgrades(ProgressionSaveData d)
    {
        int plateCost = ProgressionManager.GetNextPlateUpgradeCost();
        if (plateUpgradeText != null)
        {
            plateUpgradeText.text = plateCost < 0
                ? LocalizationManager.Format("upg_plate_max", d.plateWidthLevel)
                : LocalizationManager.Format("upg_plate_cost", d.plateWidthLevel, plateCost);
        }
        if (plateUpgradeButton != null)
        {
            plateUpgradeButton.interactable = plateCost >= 0 && d.coins >= plateCost;
        }

        int magnetCost = ProgressionManager.GetNextMagnetUpgradeCost();
        if (magnetUpgradeText != null)
        {
            magnetUpgradeText.text = magnetCost < 0
                ? LocalizationManager.Format("upg_magnet_max", d.magnetLevel)
                : LocalizationManager.Format("upg_magnet_cost", d.magnetLevel, magnetCost);
        }
        if (magnetUpgradeButton != null)
        {
            magnetUpgradeButton.interactable = magnetCost >= 0 && d.coins >= magnetCost;
        }

        int bonusCost = ProgressionManager.GetNextBonusChanceUpgradeCost();
        if (bonusChanceUpgradeText != null)
        {
            bonusChanceUpgradeText.text = bonusCost < 0
                ? LocalizationManager.Format("upg_bonus_max", d.bonusChanceLevel)
                : LocalizationManager.Format("upg_bonus_cost", d.bonusChanceLevel, bonusCost);
        }
        if (bonusChanceUpgradeButton != null)
        {
            bonusChanceUpgradeButton.interactable = bonusCost >= 0 && d.coins >= bonusCost;
        }
    }

    private void RefreshSkins(ProgressionSaveData d)
    {
        string activeTag = LocalizationManager.Get("lbl_active");
        string selectTag = LocalizationManager.Get("lbl_select");
        for (int i = 0; i < ProgressionManager.Skins.Length; i++)
        {
            SkinDefinition skin = ProgressionManager.Skins[i];
            bool unlocked = ProgressionManager.IsSkinUnlocked(i);
            bool active = d.selectedSkinIndex == i;

            if (skinButtonLabels != null && i < skinButtonLabels.Length && skinButtonLabels[i] != null)
            {
                if (active) skinButtonLabels[i].text = $"{skin.displayName}\n{activeTag}";
                else if (unlocked) skinButtonLabels[i].text = $"{skin.displayName}\n{selectTag}";
                else skinButtonLabels[i].text = $"{skin.displayName}\n{skin.cost} C";
            }

            if (skinButtons != null && i < skinButtons.Length && skinButtons[i] != null)
            {
                skinButtons[i].interactable = !active && (unlocked || d.coins >= skin.cost);
            }
        }
    }

    private void RefreshThemes(ProgressionSaveData d)
    {
        string activeTag = LocalizationManager.Get("lbl_active");
        string selectTag = LocalizationManager.Get("lbl_select");
        for (int i = 0; i < ProgressionManager.MachineThemes.Length; i++)
        {
            MachineThemeDefinition theme = ProgressionManager.MachineThemes[i];
            bool unlocked = ProgressionManager.IsMachineThemeUnlocked(i);
            bool active = d.selectedMachineThemeIndex == i;

            if (themeButtonLabels != null && i < themeButtonLabels.Length && themeButtonLabels[i] != null)
            {
                if (active) themeButtonLabels[i].text = $"{theme.displayName}\n{activeTag}";
                else if (unlocked) themeButtonLabels[i].text = $"{theme.displayName}\n{selectTag}";
                else themeButtonLabels[i].text = $"{theme.displayName}\n{theme.cost} C";
            }

            if (themeButtons != null && i < themeButtons.Length && themeButtons[i] != null)
            {
                themeButtons[i].interactable = !active && (unlocked || d.coins >= theme.cost);
            }
        }
    }

    private void RefreshLeaderboardPanel(ProgressionSaveData d)
    {
        string pts = LocalizationManager.Get("lbl_pts_short");

        if (leaderboardText != null)
        {
            List<LeaderboardEntry> entries = ProgressionManager.GetLeaderboard();
            var sb = new StringBuilder();
            if (entries.Count == 0)
            {
                sb.Append(LocalizationManager.Get("lb_empty"));
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    LeaderboardEntry e = entries[i];
                    string colorHex = i == 0 ? SnackinatorTheme.HexSunGold : (i == 1 ? SnackinatorTheme.HexCobalt : SnackinatorTheme.HexIceWhite);
                    sb.AppendLine($"<color={colorHex}>#{i + 1}  {e.playerName.ToUpperInvariant()}</color>  —  <b>{e.score} {pts}</b>");
                }
            }
            leaderboardText.text = sb.ToString().TrimEnd();
        }

        if (leaderboardStatsText != null)
        {
            int achCount = ProgressionManager.GetUnlockedAchievementCount();
            leaderboardStatsText.text = LocalizationManager.Format("lb_stats_fmt", d.totalRuns, d.totalSnacksCaught, achCount, ProgressionManager.Achievements.Length);
        }

        if (dailyMissionsText != null)
        {
            List<DailyMissionProgress> dailies = ProgressionManager.GetDailyMissions();
            var sb = new StringBuilder();
            sb.AppendLine($"<color=#FFB82E>{LocalizationManager.Format("hdr_run_mission", ProgressionManager.GetCurrentMissionReward())}</color>");
            sb.AppendLine(ProgressionManager.GetCurrentMissionDescription());
            sb.AppendLine();
            sb.AppendLine($"<color={SnackinatorTheme.HexCobalt}>{LocalizationManager.Get("hdr_daily")}</color>");
            for (int i = 0; i < dailies.Count; i++)
            {
                DailyMissionProgress dm = dailies[i];
                string status = dm.completed ? "<color=#3CE67A>[OK]</color>" : $"[{dm.progress}/{dm.target}]";
                sb.AppendLine($"{status}  {ProgressionManager.GetDailyMissionDisplayText(dm)} (+{dm.rewardCoins} C)");
            }
            dailyMissionsText.text = sb.ToString().TrimEnd();
        }

        if (achievementsText != null)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < ProgressionManager.Achievements.Length; i++)
            {
                AchievementDefinition ach = ProgressionManager.Achievements[i];
                bool unlocked = ProgressionManager.IsAchievementUnlocked(ach.id);
                string tag = unlocked ? "<color=#3CE67A>[OK]</color>" : $"<color={SnackinatorTheme.HexMuted}>[--]</color>";
                string titleCol = unlocked ? SnackinatorTheme.HexAmber : SnackinatorTheme.HexMuted;
                sb.AppendLine($"{tag}  <color={titleCol}>{ProgressionManager.GetAchievementTitle(ach)}</color>  —  {ProgressionManager.GetAchievementDescription(ach)} (+{ach.rewardCoins} C)");
            }
            achievementsText.text = sb.ToString().TrimEnd();
        }
    }
}
