using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameDifficultyMode
{
    Normal = 0,
    Turbo = 1,
    Chaos = 2
}

[Serializable]
public class LeaderboardEntry
{
    public string playerName = "Gast";
    public int score = 0;

    public LeaderboardEntry() { }

    public LeaderboardEntry(string playerName, int score)
    {
        this.playerName = playerName;
        this.score = score;
    }
}

[Serializable]
public class DailyMissionProgress
{
    public string missionId = string.Empty;
    public string description = string.Empty;
    public int target = 1;
    public int progress = 0;
    public int rewardCoins = 20;
    public bool completed = false;
    public bool isSingleRun = false;

    public DailyMissionProgress() { }

    public DailyMissionProgress(string missionId, string description, int target, int rewardCoins, bool isSingleRun)
    {
        this.missionId = missionId;
        this.description = description;
        this.target = Mathf.Max(1, target);
        this.progress = 0;
        this.rewardCoins = rewardCoins;
        this.completed = false;
        this.isSingleRun = isSingleRun;
    }
}

[Serializable]
public class ProgressionSaveData
{
    public int schemaVersion = 2;
    public int coins = 0;
    public int plateWidthLevel = 0;
    public int magnetLevel = 0;
    public int bonusChanceLevel = 0;
    public int selectedSkinIndex = 0;
    public List<int> unlockedSkins = new List<int> { 0 };
    public int selectedMachineThemeIndex = 0;
    public List<int> unlockedMachineThemes = new List<int> { 0 };
    public int selectedDifficulty = 0;
    public int highestScoreRecorded = 0;
    public List<int> topScores = new List<int>();
    public List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();
    public int totalRuns = 0;
    public int totalSnacksCaught = 0;
    public int totalPowerUpsCaught = 0;
    public int bestComboEver = 0;
    public int feverActivations = 0;
    public bool tutorialSeen = false;
    public int activeMissionIndex = 0;
    public List<string> unlockedAchievements = new List<string>();
    public string dailyDateKey = string.Empty;
    public List<DailyMissionProgress> dailyMissions = new List<DailyMissionProgress>();
}

public struct DifficultyDefinition
{
    public GameDifficultyMode mode;
    public string displayName;
    public int unlockHighscore;
    public float spawnRateMultiplier;
    public float fallSpeedMultiplier;
    public float armSpeedMultiplier;
    public float hazardRateMultiplier;
    public float scoreMultiplier;
    public float coinMultiplier;

    public DifficultyDefinition(
        GameDifficultyMode mode,
        string displayName,
        int unlockHighscore,
        float spawnRateMultiplier,
        float fallSpeedMultiplier,
        float armSpeedMultiplier,
        float hazardRateMultiplier,
        float scoreMultiplier,
        float coinMultiplier)
    {
        this.mode = mode;
        this.displayName = displayName;
        this.unlockHighscore = unlockHighscore;
        this.spawnRateMultiplier = spawnRateMultiplier;
        this.fallSpeedMultiplier = fallSpeedMultiplier;
        this.armSpeedMultiplier = armSpeedMultiplier;
        this.hazardRateMultiplier = hazardRateMultiplier;
        this.scoreMultiplier = scoreMultiplier;
        this.coinMultiplier = coinMultiplier;
    }
}

public struct MachineThemeDefinition
{
    public int index;
    public string displayName;
    public int cost;
    public Color machineTint;
    public Color primaryLedColor;
    public Color secondaryLedColor;
    public Color feverLedColor;

    public MachineThemeDefinition(
        int index,
        string displayName,
        int cost,
        Color machineTint,
        Color primaryLedColor,
        Color secondaryLedColor,
        Color feverLedColor)
    {
        this.index = index;
        this.displayName = displayName;
        this.cost = cost;
        this.machineTint = machineTint;
        this.primaryLedColor = primaryLedColor;
        this.secondaryLedColor = secondaryLedColor;
        this.feverLedColor = feverLedColor;
    }
}

public struct AchievementDefinition
{
    public string id;
    public string title;
    public string description;
    public int rewardCoins;

    public AchievementDefinition(string id, string title, string description, int rewardCoins)
    {
        this.id = id;
        this.title = title;
        this.description = description;
        this.rewardCoins = rewardCoins;
    }
}

public struct SkinDefinition
{
    public int index;
    public string displayName;
    public int cost;
    public Color color;

    public SkinDefinition(int index, string displayName, int cost, Color color)
    {
        this.index = index;
        this.displayName = displayName;
        this.cost = cost;
        this.color = color;
    }
}

public struct RunSummary
{
    public int finalScore;
    public int bestCombo;
    public int coinsEarned;
    public int missionBonusCoins;
    public int dailyMissionBonusCoins;
    public int achievementBonusCoins;
    public bool missionCompleted;
    public string completedMissionName;
    public bool beatBest;
    public int coinsBefore;
    public int coinsAfter;
    public int coinsInserted;
    public int coinDelta;
    public List<string> newlyUnlockedAchievements;
    public List<string> newlyUnlockedDifficulties;
}

public static class ProgressionManager
{
    public const int CurrentSchemaVersion = 2;
    public const string DefaultSaveKey = "Snackinator_SaveV2";
    public const string LegacySaveKeyV1 = "Snackinator_SaveV1";
    public const string LastRunSummaryKey = "LastRunSummary";

    private static string activeSaveKey = DefaultSaveKey;
    private static ProgressionSaveData cachedData;

    public static readonly int[] PlateUpgradeCosts = { 30, 60, 100, 150, 220 };
    public static readonly int[] MagnetUpgradeCosts = { 35, 70, 110, 160, 230 };
    public static readonly int[] BonusChanceUpgradeCosts = { 40, 80, 130, 190, 260 };

    public static readonly DifficultyDefinition[] Difficulties =
    {
        new DifficultyDefinition(GameDifficultyMode.Normal, "Raspberry PI",  0,   1.00f, 1.00f, 1.00f, 1.00f, 1.00f, 1.00f),
        new DifficultyDefinition(GameDifficultyMode.Turbo,  "Intel Pentium", 250, 1.24f, 1.20f, 1.18f, 1.25f, 1.25f, 1.25f),
        new DifficultyDefinition(GameDifficultyMode.Chaos,  "Quantum Dot",   550, 1.45f, 1.36f, 1.32f, 1.55f, 1.50f, 1.50f),
    };

    public static readonly SkinDefinition[] Skins =
    {
        new SkinDefinition(0, "Retro Cream",   0,   Color.white),
        new SkinDefinition(1, "Petrol Mint",   40,  new Color(0.494f, 0.910f, 0.875f, 1f)), // #7EE8DF
        new SkinDefinition(2, "Amber Gold",    80,  new Color(1.000f, 0.824f, 0.459f, 1f)), // #FFD275
        new SkinDefinition(3, "Coral Classic", 120, new Color(1.000f, 0.608f, 0.533f, 1f)), // #FF9B88
    };

    public static readonly MachineThemeDefinition[] MachineThemes =
    {
        new MachineThemeDefinition(
            0, "80s Petrol", 0,
            Color.white,
            new Color(0.180f, 0.769f, 0.714f, 1f), // #2EC4B6
            new Color(0.961f, 0.651f, 0.137f, 1f), // #F5A623
            new Color(0.910f, 0.365f, 0.290f, 1f)  // #E85D4A
        ),
        new MachineThemeDefinition(
            1, "Amber Diner", 60,
            new Color(1.000f, 0.902f, 0.800f, 1f), // #FFE6CC
            new Color(0.961f, 0.651f, 0.137f, 1f), // #F5A623
            new Color(0.910f, 0.365f, 0.290f, 1f), // #E85D4A
            new Color(1.000f, 0.882f, 0.412f, 1f)  // #FFE169
        ),
        new MachineThemeDefinition(
            2, "Midnight Mint", 100,
            new Color(0.847f, 0.961f, 0.933f, 1f), // #D8F5EE
            new Color(0.204f, 0.898f, 0.722f, 1f), // #34E5B8
            new Color(0.420f, 0.878f, 1.000f, 1f), // #6BE0FF
            new Color(1.000f, 0.702f, 0.278f, 1f)  // #FFB347
        ),
    };

    public static readonly AchievementDefinition[] Achievements =
    {
        new AchievementDefinition("first_run",   "ERSTER EINWURF", "Spiele deine erste Runde",       15),
        new AchievementDefinition("snack_50",    "SNACK-SAMMLER",  "Fange 50 Snacks gesamt",         25),
        new AchievementDefinition("combo_5",     "KOMBO-STARTER",  "Erreiche eine 5er-Combo",        20),
        new AchievementDefinition("combo_12",    "KOMBO-MEISTER",  "Erreiche eine 12er-Combo",       45),
        new AchievementDefinition("fever_first", "OVERDRIVE",      "Aktiviere den Fever-Modus",      25),
        new AchievementDefinition("score_250",   "TURBO-PILOT",    "250 KJ (Intel Pentium frei)",    35),
        new AchievementDefinition("score_550",   "CHAOS-LEGENDE",  "550 KJ (Quantum Dot frei)",      60),
        new AchievementDefinition("shop_first",  "UPGRADE-PROFI",  "Kaufe 1 Upgrade oder Theme",     20),
    };

    private static readonly (string key, int reward)[] Missions =
    {
        ("mis_0", 25),
        ("mis_1", 35),
        ("mis_2", 30),
        ("mis_3", 25),
        ("mis_4", 50),
    };

    private static readonly (string id, int target, int reward, bool singleRun)[] DailyPool =
    {
        ("d_snacks_run15",   15,  25, true),
        ("d_combo_5",        5,   25, true),
        ("d_powerups_2",     2,   30, false),
        ("d_score_200",      200, 30, true),
        ("d_runs_2",         2,   20, false),
        ("d_snacks_total40", 40,  35, false),
    };

    public static ProgressionSaveData Data
    {
        get
        {
            if (cachedData == null)
            {
                Load();
            }
            return cachedData;
        }
    }

    public static void OverrideSaveKeyForTests(string testKey)
    {
        activeSaveKey = string.IsNullOrEmpty(testKey) ? DefaultSaveKey : testKey;
        cachedData = null;
    }

    public static void Load()
    {
        string json = PlayerPrefs.GetString(activeSaveKey, string.Empty);
        bool migratedFromV1 = false;

        if (string.IsNullOrEmpty(json) && activeSaveKey == DefaultSaveKey)
        {
            string legacyJson = PlayerPrefs.GetString(LegacySaveKeyV1, string.Empty);
            if (!string.IsNullOrEmpty(legacyJson))
            {
                json = legacyJson;
                migratedFromV1 = true;
            }
        }

        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                cachedData = JsonUtility.FromJson<ProgressionSaveData>(json);
            }
            catch
            {
                cachedData = new ProgressionSaveData();
            }
        }

        if (cachedData == null)
        {
            cachedData = new ProgressionSaveData();
        }

        EnsureDefaults(cachedData);

        if (migratedFromV1)
        {
            cachedData.schemaVersion = CurrentSchemaVersion;
            Save();
        }
    }

    private static void EnsureDefaults(ProgressionSaveData d)
    {
        d.schemaVersion = CurrentSchemaVersion;
        if (d.unlockedSkins == null || d.unlockedSkins.Count == 0)
        {
            d.unlockedSkins = new List<int> { 0 };
        }
        if (d.unlockedMachineThemes == null || d.unlockedMachineThemes.Count == 0)
        {
            d.unlockedMachineThemes = new List<int> { 0 };
        }
        if (d.topScores == null)
        {
            d.topScores = new List<int>();
        }
        if (d.leaderboard == null)
        {
            d.leaderboard = new List<LeaderboardEntry>();
        }
        if (d.unlockedAchievements == null)
        {
            d.unlockedAchievements = new List<string>();
        }
        if (d.dailyMissions == null)
        {
            d.dailyMissions = new List<DailyMissionProgress>();
        }

        if (d.leaderboard.Count == 0 && d.topScores.Count > 0)
        {
            string fallbackName = NormalizePlayerName(PlayerPrefs.GetString("Player", "Spieler"));
            for (int i = 0; i < d.topScores.Count; i++)
            {
                if (d.topScores[i] > 0)
                {
                    d.leaderboard.Add(new LeaderboardEntry(fallbackName, d.topScores[i]));
                }
            }
            SortAndTrimLeaderboard(d);
        }

        if (d.topScores.Count > 0 && d.topScores[0] > d.highestScoreRecorded)
        {
            d.highestScoreRecorded = d.topScores[0];
        }

        d.selectedSkinIndex = Mathf.Clamp(d.selectedSkinIndex, 0, Skins.Length - 1);
        d.selectedMachineThemeIndex = Mathf.Clamp(d.selectedMachineThemeIndex, 0, MachineThemes.Length - 1);
        d.selectedDifficulty = Mathf.Clamp(d.selectedDifficulty, 0, Difficulties.Length - 1);
        if (!IsDifficultyUnlocked((GameDifficultyMode)d.selectedDifficulty, d))
        {
            d.selectedDifficulty = (int)GameDifficultyMode.Normal;
        }

        EnsureDailyMissions(d, DateTime.Now.ToString("yyyy-MM-dd"));
    }

    public static void EnsureDailyMissionsForDateForTest(string dateKey)
    {
        EnsureDailyMissions(Data, dateKey);
        Save();
    }

    private static void EnsureDailyMissions(ProgressionSaveData d, string dateKey)
    {
        if (d.dailyDateKey == dateKey && d.dailyMissions != null && d.dailyMissions.Count == 3)
        {
            return;
        }

        d.dailyDateKey = dateKey;
        d.dailyMissions = new List<DailyMissionProgress>(3);

        // Deterministic daily pick so restarting the app keeps today's 3 missions stable
        int hash = 17;
        for (int i = 0; i < dateKey.Length; i++)
        {
            hash = hash * 31 + dateKey[i];
        }
        int startIdx = Mathf.Abs(hash) % DailyPool.Length;

        for (int slot = 0; slot < 3; slot++)
        {
            var def = DailyPool[(startIdx + slot * 2) % DailyPool.Length];
            d.dailyMissions.Add(new DailyMissionProgress(def.id, LocalizationManager.Get(def.id), def.target, def.reward, def.singleRun));
        }
    }

    public static string GetDailyMissionDisplayText(DailyMissionProgress dm)
    {
        if (dm == null) return string.Empty;
        string loc = LocalizationManager.Get(dm.missionId);
        return loc == dm.missionId ? dm.description : loc;
    }

    public static string GetAchievementTitle(AchievementDefinition ach)
    {
        string k = $"ach_{ach.id}_t";
        string loc = LocalizationManager.Get(k);
        return loc == k ? ach.title : loc;
    }

    public static string GetAchievementDescription(AchievementDefinition ach)
    {
        string k = $"ach_{ach.id}_d";
        string loc = LocalizationManager.Get(k);
        return loc == k ? ach.description : loc;
    }

    public static List<DailyMissionProgress> GetDailyMissions()
    {
        EnsureDailyMissions(Data, DateTime.Now.ToString("yyyy-MM-dd"));
        return Data.dailyMissions;
    }

    public static string NormalizePlayerName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return "Gast";
        }
        string trimmed = rawName.Trim();
        return trimmed.Length > 14 ? trimmed.Substring(0, 14) : trimmed;
    }

    public static List<LeaderboardEntry> GetLeaderboard()
    {
        if (Data.leaderboard == null)
        {
            Data.leaderboard = new List<LeaderboardEntry>();
        }
        return new List<LeaderboardEntry>(Data.leaderboard);
    }

    public static bool QualifiesForLeaderboard(int score)
    {
        if (score <= 0)
        {
            return false;
        }
        List<LeaderboardEntry> list = Data.leaderboard;
        if (list == null || list.Count < 5)
        {
            return true;
        }
        return score >= list[list.Count - 1].score;
    }

    public static void SaveNamedScore(string playerName, int score)
    {
        ProgressionSaveData d = Data;
        string cleanName = NormalizePlayerName(playerName);
        int clampedScore = Mathf.Max(0, score);

        if (activeSaveKey == DefaultSaveKey)
        {
            PlayerPrefs.SetString("Player", cleanName);
            float currentHigh = PlayerPrefs.GetFloat(GameManager.HighScoreKey, 0f);
            if (clampedScore >= currentHigh && clampedScore > 0)
            {
                PlayerPrefs.SetFloat(GameManager.HighScoreKey, clampedScore);
            }
        }

        if (clampedScore > 0)
        {
            if (d.leaderboard == null)
            {
                d.leaderboard = new List<LeaderboardEntry>();
            }
            d.leaderboard.Add(new LeaderboardEntry(cleanName, clampedScore));
            SortAndTrimLeaderboard(d);

            // Keep legacy topScores list mirrored
            d.topScores.Clear();
            for (int i = 0; i < d.leaderboard.Count; i++)
            {
                d.topScores.Add(d.leaderboard[i].score);
            }
            if (clampedScore > d.highestScoreRecorded)
            {
                d.highestScoreRecorded = clampedScore;
            }
        }

        Save();
    }

    private static void SortAndTrimLeaderboard(ProgressionSaveData d)
    {
        d.leaderboard.Sort((a, b) => b.score.CompareTo(a.score));
        if (d.leaderboard.Count > 5)
        {
            d.leaderboard.RemoveRange(5, d.leaderboard.Count - 5);
        }
    }

    public static void Save()
    {
        if (cachedData == null)
        {
            cachedData = new ProgressionSaveData();
        }
        cachedData.schemaVersion = CurrentSchemaVersion;
        PlayerPrefs.SetString(activeSaveKey, JsonUtility.ToJson(cachedData));
        PlayerPrefs.SetFloat(PowerUpController.MagnetUpgradeKey, cachedData.magnetLevel * 1.5f);
        PlayerPrefs.Save();
    }

    // --- Highscore & Difficulty Modes ---

    public static int GetEffectiveHighScore()
    {
        return GetEffectiveHighScore(Data);
    }

    private static int GetEffectiveHighScore(ProgressionSaveData d)
    {
        int best = d.highestScoreRecorded;
        if (d.topScores != null && d.topScores.Count > 0 && d.topScores[0] > best)
        {
            best = d.topScores[0];
        }
        return best;
    }

    public static int GetSyncedBestKilojoules()
    {
        int best = GetEffectiveHighScore();
        if (activeSaveKey == DefaultSaveKey)
        {
            best = Mathf.Max(best, Mathf.RoundToInt(PlayerPrefs.GetFloat(GameManager.HighScoreKey, 0f)));
        }
        return Mathf.Max(0, best);
    }

    public static int GetSyncedCoins()
    {
        return Mathf.Max(0, Data.coins);
    }

    public static int GetUnlockedDifficultyCount()
    {
        int count = 0;
        for (int i = 0; i < Difficulties.Length; i++)
        {
            if (IsDifficultyUnlocked(Difficulties[i].mode))
            {
                count++;
            }
        }
        return count;
    }

    public static bool HasMultipleDifficultiesUnlocked()
    {
        return GetUnlockedDifficultyCount() > 1;
    }

    public static GameDifficultyMode GetHighestUnlockedDifficulty()
    {
        GameDifficultyMode highest = GameDifficultyMode.Normal;
        for (int i = 0; i < Difficulties.Length; i++)
        {
            if (IsDifficultyUnlocked(Difficulties[i].mode))
            {
                highest = Difficulties[i].mode;
            }
        }
        return highest;
    }

    public static DifficultyDefinition GetDifficultyDefinition(GameDifficultyMode mode)
    {
        int idx = Mathf.Clamp((int)mode, 0, Difficulties.Length - 1);
        return Difficulties[idx];
    }

    public static bool IsDifficultyUnlocked(GameDifficultyMode mode)
    {
        return IsDifficultyUnlocked(mode, Data);
    }

    private static bool IsDifficultyUnlocked(GameDifficultyMode mode, ProgressionSaveData d)
    {
        DifficultyDefinition def = GetDifficultyDefinition(mode);
        return GetEffectiveHighScore(d) >= def.unlockHighscore;
    }

    public static GameDifficultyMode GetSelectedDifficulty()
    {
        GameDifficultyMode mode = (GameDifficultyMode)Mathf.Clamp(Data.selectedDifficulty, 0, Difficulties.Length - 1);
        if (!IsDifficultyUnlocked(mode))
        {
            return GameDifficultyMode.Normal;
        }
        return mode;
    }

    public static DifficultyDefinition GetSelectedDifficultyDefinition()
    {
        return GetDifficultyDefinition(GetSelectedDifficulty());
    }

    public static bool TrySelectDifficulty(GameDifficultyMode mode)
    {
        if (!IsDifficultyUnlocked(mode))
        {
            return false;
        }
        Data.selectedDifficulty = (int)mode;
        Save();
        return true;
    }

    // --- Upgrades ---

    public static float GetPlateWidthMultiplier()
    {
        return 1f + Data.plateWidthLevel * 0.08f;
    }

    public static float GetMagnetBonusSeconds()
    {
        return Data.magnetLevel * 1.5f;
    }

    public static float GetBonusChanceMultiplier()
    {
        return 1f + Data.bonusChanceLevel * 0.12f;
    }

    public static int GetNextPlateUpgradeCost()
    {
        int lvl = Data.plateWidthLevel;
        return lvl >= PlateUpgradeCosts.Length ? -1 : PlateUpgradeCosts[lvl];
    }

    public static int GetNextMagnetUpgradeCost()
    {
        int lvl = Data.magnetLevel;
        return lvl >= MagnetUpgradeCosts.Length ? -1 : MagnetUpgradeCosts[lvl];
    }

    public static int GetNextBonusChanceUpgradeCost()
    {
        int lvl = Data.bonusChanceLevel;
        return lvl >= BonusChanceUpgradeCosts.Length ? -1 : BonusChanceUpgradeCosts[lvl];
    }

    public static bool TryBuyPlateUpgrade()
    {
        int cost = GetNextPlateUpgradeCost();
        if (cost < 0 || Data.coins < cost)
        {
            return false;
        }
        Data.coins -= cost;
        Data.plateWidthLevel++;
        TryUnlockAchievementImmediate("shop_first");
        Save();
        return true;
    }

    public static bool TryBuyMagnetUpgrade()
    {
        int cost = GetNextMagnetUpgradeCost();
        if (cost < 0 || Data.coins < cost)
        {
            return false;
        }
        Data.coins -= cost;
        Data.magnetLevel++;
        TryUnlockAchievementImmediate("shop_first");
        Save();
        return true;
    }

    public static bool TryBuyBonusChanceUpgrade()
    {
        int cost = GetNextBonusChanceUpgradeCost();
        if (cost < 0 || Data.coins < cost)
        {
            return false;
        }
        Data.coins -= cost;
        Data.bonusChanceLevel++;
        TryUnlockAchievementImmediate("shop_first");
        Save();
        return true;
    }

    // --- Skins & Vending Machine Themes ---

    public static SkinDefinition GetSelectedSkin()
    {
        int idx = Mathf.Clamp(Data.selectedSkinIndex, 0, Skins.Length - 1);
        return Skins[idx];
    }

    public static bool IsSkinUnlocked(int index)
    {
        return Data.unlockedSkins != null && Data.unlockedSkins.Contains(index);
    }

    public static bool TryBuyOrSelectSkin(int index)
    {
        if (index < 0 || index >= Skins.Length)
        {
            return false;
        }

        if (IsSkinUnlocked(index))
        {
            Data.selectedSkinIndex = index;
            Save();
            return true;
        }

        int cost = Skins[index].cost;
        if (Data.coins < cost)
        {
            return false;
        }

        Data.coins -= cost;
        Data.unlockedSkins.Add(index);
        Data.selectedSkinIndex = index;
        TryUnlockAchievementImmediate("shop_first");
        Save();
        return true;
    }

    public static MachineThemeDefinition GetSelectedMachineTheme()
    {
        int idx = Mathf.Clamp(Data.selectedMachineThemeIndex, 0, MachineThemes.Length - 1);
        return MachineThemes[idx];
    }

    public static bool IsMachineThemeUnlocked(int index)
    {
        return Data.unlockedMachineThemes != null && Data.unlockedMachineThemes.Contains(index);
    }

    public static bool TryBuyOrSelectMachineTheme(int index)
    {
        if (index < 0 || index >= MachineThemes.Length)
        {
            return false;
        }

        if (IsMachineThemeUnlocked(index))
        {
            Data.selectedMachineThemeIndex = index;
            Save();
            return true;
        }

        int cost = MachineThemes[index].cost;
        if (Data.coins < cost)
        {
            return false;
        }

        Data.coins -= cost;
        Data.unlockedMachineThemes.Add(index);
        Data.selectedMachineThemeIndex = index;
        TryUnlockAchievementImmediate("shop_first");
        Save();
        return true;
    }

    // --- Achievements ---

    public static bool IsAchievementUnlocked(string id)
    {
        return Data.unlockedAchievements != null && Data.unlockedAchievements.Contains(id);
    }

    public static int GetUnlockedAchievementCount()
    {
        return Data.unlockedAchievements != null ? Data.unlockedAchievements.Count : 0;
    }

    private static int TryUnlockAchievementImmediate(string id)
    {
        if (IsAchievementUnlocked(id))
        {
            return 0;
        }
        for (int i = 0; i < Achievements.Length; i++)
        {
            if (Achievements[i].id == id)
            {
                Data.unlockedAchievements.Add(id);
                Data.coins += Achievements[i].rewardCoins;
                return Achievements[i].rewardCoins;
            }
        }
        return 0;
    }

    // --- Missions & Run Recording ---

    public static string GetCurrentMissionDescription()
    {
        int idx = Mathf.Abs(Data.activeMissionIndex) % Missions.Length;
        return LocalizationManager.Get(Missions[idx].key);
    }

    public static int GetCurrentMissionReward()
    {
        int idx = Mathf.Abs(Data.activeMissionIndex) % Missions.Length;
        return Missions[idx].reward;
    }

    public static bool CheckMissionCompleted(int missionIndex, int score, int bestCombo, int snacksCaught, int powerUpsCaught, int hazardsHit)
    {
        switch (Mathf.Abs(missionIndex) % Missions.Length)
        {
            case 0: return snacksCaught >= 20;
            case 1: return bestCombo >= 8;
            case 2: return score >= 250;
            case 3: return powerUpsCaught >= 1;
            case 4: return snacksCaught >= 15 && hazardsHit == 0;
            default: return false;
        }
    }

    public static RunSummary RecordRunResult(
        float rawScore,
        int bestCombo,
        int snacksCaught,
        int powerUpsCaught,
        int hazardsHit)
    {
        return RecordRunResult(rawScore, bestCombo, snacksCaught, powerUpsCaught, hazardsHit, 0, true);
    }

    public static RunSummary RecordRunResult(
        float rawScore,
        int bestCombo,
        int snacksCaught,
        int powerUpsCaught,
        int hazardsHit,
        int runFeverActivations)
    {
        return RecordRunResult(rawScore, bestCombo, snacksCaught, powerUpsCaught, hazardsHit, runFeverActivations, true);
    }

    public static RunSummary RecordRunResult(
        float rawScore,
        int bestCombo,
        int snacksCaught,
        int powerUpsCaught,
        int hazardsHit,
        int runFeverActivations,
        bool beatBest)
    {
        ProgressionSaveData d = Data;
        int prevBest = GetEffectiveHighScore(d);
        int coinsBefore = Mathf.Max(0, d.coins);
        int coinsInserted = Mathf.Max(0, snacksCaught);
        int finalScore = Mathf.Max(0, Mathf.RoundToInt(rawScore));
        DifficultyDefinition diff = GetSelectedDifficultyDefinition();
        int scoreCoins = Mathf.Max(5, Mathf.RoundToInt((finalScore / 10f) * diff.coinMultiplier));
        int comboCoins = Mathf.Max(0, bestCombo / 3);
        int baseCoins = beatBest ? Mathf.Max(coinsInserted, scoreCoins + comboCoins) : 0;

        // Rotating main mission
        int missionIdx = Mathf.Abs(d.activeMissionIndex) % Missions.Length;
        bool missionDone = CheckMissionCompleted(missionIdx, finalScore, bestCombo, snacksCaught, powerUpsCaught, hazardsHit);
        int missionBonus = (beatBest && missionDone) ? Missions[missionIdx].reward : 0;
        string missionName = (beatBest && missionDone) ? LocalizationManager.Get(Missions[missionIdx].key) : string.Empty;

        if (beatBest)
        {
            d.coins = Mathf.Max(0, coinsBefore + baseCoins + missionBonus);
        }
        else
        {
            // Lose run: deduct inserted coins from account, strictly clamped >= 0
            d.coins = Mathf.Max(0, coinsBefore - coinsInserted);
        }

        d.totalRuns++;
        d.totalSnacksCaught += Mathf.Max(0, snacksCaught);
        d.totalPowerUpsCaught += Mathf.Max(0, powerUpsCaught);
        if (bestCombo > d.bestComboEver) d.bestComboEver = bestCombo;
        d.feverActivations += Mathf.Max(0, runFeverActivations);
        if (finalScore > d.highestScoreRecorded) d.highestScoreRecorded = finalScore;

        if (missionDone && beatBest)
        {
            d.activeMissionIndex = (missionIdx + 1) % Missions.Length;
        }

        // Daily Missions
        EnsureDailyMissions(d, DateTime.Now.ToString("yyyy-MM-dd"));
        int dailyBonus = 0;
        for (int i = 0; i < d.dailyMissions.Count; i++)
        {
            DailyMissionProgress dm = d.dailyMissions[i];
            if (dm == null || dm.completed)
            {
                continue;
            }

            switch (dm.missionId)
            {
                case "d_snacks_run15":
                    dm.progress = Mathf.Max(dm.progress, snacksCaught);
                    break;
                case "d_combo_5":
                    dm.progress = Mathf.Max(dm.progress, bestCombo);
                    break;
                case "d_powerups_2":
                    dm.progress += Mathf.Max(0, powerUpsCaught);
                    break;
                case "d_score_200":
                    dm.progress = Mathf.Max(dm.progress, finalScore);
                    break;
                case "d_runs_2":
                    dm.progress += 1;
                    break;
                case "d_snacks_total40":
                    dm.progress += Mathf.Max(0, snacksCaught);
                    break;
            }

            if (dm.progress >= dm.target)
            {
                dm.progress = dm.target;
                dm.completed = true;
                if (beatBest)
                {
                    dailyBonus += dm.rewardCoins;
                    d.coins += dm.rewardCoins;
                }
            }
        }

        // Achievements check (coin rewards credited on winning runs so Lose coin deduction stays exact & honest)
        int achBonus = 0;
        var newlyUnlockedAch = new List<string>();
        if (beatBest)
        {
            CheckAndUnlock("first_run", d.totalRuns >= 1, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("snack_50", d.totalSnacksCaught >= 50, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("combo_5", d.bestComboEver >= 5, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("combo_12", d.bestComboEver >= 12, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("fever_first", d.feverActivations >= 1, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("score_250", d.highestScoreRecorded >= 250, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("score_550", d.highestScoreRecorded >= 550, ref achBonus, newlyUnlockedAch);
            CheckAndUnlock("shop_first", d.plateWidthLevel > 0 || d.magnetLevel > 0 || d.bonusChanceLevel > 0 || d.unlockedSkins.Count > 1 || d.unlockedMachineThemes.Count > 1, ref achBonus, newlyUnlockedAch);
        }

        // Newly unlocked difficulty modes
        var newlyUnlockedDiff = new List<string>();
        int newBest = GetEffectiveHighScore(d);
        int highestNewIdx = d.selectedDifficulty;
        for (int i = 0; i < Difficulties.Length; i++)
        {
            if (prevBest < Difficulties[i].unlockHighscore && newBest >= Difficulties[i].unlockHighscore)
            {
                newlyUnlockedDiff.Add(Difficulties[i].displayName);
                if (i > highestNewIdx)
                {
                    highestNewIdx = i;
                }
            }
        }

        if (beatBest && newlyUnlockedDiff.Count > 0)
        {
            d.selectedDifficulty = highestNewIdx;
        }

        if (finalScore > 0)
        {
            d.topScores.Add(finalScore);
            d.topScores.Sort((a, b) => b.CompareTo(a));
            if (d.topScores.Count > 5)
            {
                d.topScores.RemoveRange(5, d.topScores.Count - 5);
            }
        }

        d.coins = Mathf.Max(0, d.coins);
        int coinsAfter = d.coins;
        int coinDelta = coinsAfter - coinsBefore;
        int totalCoins = baseCoins + missionBonus + dailyBonus + achBonus;

        var summary = new RunSummary
        {
            finalScore = finalScore,
            bestCombo = bestCombo,
            coinsEarned = baseCoins,
            missionBonusCoins = missionBonus,
            dailyMissionBonusCoins = dailyBonus,
            achievementBonusCoins = achBonus,
            missionCompleted = missionDone,
            completedMissionName = missionName,
            beatBest = beatBest,
            coinsBefore = coinsBefore,
            coinsAfter = coinsAfter,
            coinsInserted = coinsInserted,
            coinDelta = coinDelta,
            newlyUnlockedAchievements = newlyUnlockedAch,
            newlyUnlockedDifficulties = newlyUnlockedDiff
        };

        var sb = new System.Text.StringBuilder();
        if (beatBest)
        {
            sb.Append(LocalizationManager.Format("sum_win_coins_fmt", Mathf.Max(0, coinDelta), bestCombo));
            if (missionBonus > 0) sb.Append($"\n{LocalizationManager.Format("sum_mission_fmt", missionBonus)}");
            if (dailyBonus > 0) sb.Append($"  |  {LocalizationManager.Format("sum_daily_fmt", dailyBonus)}");
            if (achBonus > 0) sb.Append($"  |  {LocalizationManager.Format("sum_badge_fmt", achBonus)}");
        }
        else
        {
            int lostShown = Mathf.Max(0, coinsBefore - coinsAfter);
            sb.Append(LocalizationManager.Format("sum_lose_coins_fmt", lostShown, coinsAfter));
        }

        if (newlyUnlockedDiff.Count > 0)
        {
            sb.Append($"\n{LocalizationManager.Format("sum_unlocked_fmt", string.Join(", ", newlyUnlockedDiff))}");
        }

        if (activeSaveKey == DefaultSaveKey)
        {
            PlayerPrefs.SetString(LastRunSummaryKey, sb.ToString());
            PlayerPrefs.SetInt("LastRunBeatBest", beatBest ? 1 : 0);
            PlayerPrefs.SetInt("LastRunInsertedCoins", coinsInserted);
            PlayerPrefs.SetInt("LastRunCoinsBefore", coinsBefore);
            PlayerPrefs.SetInt("LastRunCoinsAfter", coinsAfter);
            PlayerPrefs.SetInt("LastRunCoinDelta", coinDelta);
        }

        Save();
        return summary;
    }

    private static void CheckAndUnlock(string id, bool condition, ref int bonusAcc, List<string> newlyUnlocked)
    {
        if (!condition || IsAchievementUnlocked(id))
        {
            return;
        }
        int reward = TryUnlockAchievementImmediate(id);
        if (reward > 0)
        {
            bonusAcc += reward;
            for (int i = 0; i < Achievements.Length; i++)
            {
                if (Achievements[i].id == id)
                {
                    newlyUnlocked.Add(Achievements[i].title);
                    break;
                }
            }
        }
    }

    public static void MarkTutorialSeen()
    {
        if (!Data.tutorialSeen)
        {
            Data.tutorialSeen = true;
            Save();
        }
    }

    public static void ResetAll()
    {
        cachedData = new ProgressionSaveData();
        EnsureDefaults(cachedData);
        PlayerPrefs.DeleteKey(activeSaveKey);
        if (activeSaveKey == DefaultSaveKey)
        {
            PlayerPrefs.DeleteKey(LegacySaveKeyV1);
            PlayerPrefs.DeleteKey(LastRunSummaryKey);
            PlayerPrefs.DeleteKey(PowerUpController.MagnetUpgradeKey);
        }
        PlayerPrefs.Save();
    }
}
