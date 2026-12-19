using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ProgressionSaveData
{
    public int coins = 0;
    public int plateWidthLevel = 0;
    public int magnetLevel = 0;
    public int selectedSkinIndex = 0;
    public List<int> unlockedSkins = new List<int> { 0 };
    public List<int> topScores = new List<int>();
    public int totalRuns = 0;
    public int totalSnacksCaught = 0;
    public bool tutorialSeen = false;
    public int activeMissionIndex = 0;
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
    public bool missionCompleted;
    public string completedMissionName;
}

public static class ProgressionManager
{
    public const string DefaultSaveKey = "Snackinator_SaveV1";
    public const string LastRunSummaryKey = "LastRunSummary";

    private static string activeSaveKey = DefaultSaveKey;
    private static ProgressionSaveData cachedData;

    public static readonly int[] PlateUpgradeCosts = { 30, 60, 100, 150, 220 };
    public static readonly int[] MagnetUpgradeCosts = { 35, 70, 110, 160, 230 };

    public static readonly SkinDefinition[] Skins =
    {
        new SkinDefinition(0, "Gold Classic", 0, new Color(1f, 0.83f, 0.23f, 1f)),
        new SkinDefinition(1, "Cyber Cyan", 40, new Color(0.18f, 0.92f, 1f, 1f)),
        new SkinDefinition(2, "Neon Magenta", 80, new Color(1f, 0.36f, 0.86f, 1f)),
        new SkinDefinition(3, "Emerald Plasma", 120, new Color(0.25f, 0.98f, 0.55f, 1f)),
    };

    private static readonly (string desc, int reward)[] Missions =
    {
        ("Fange 20 Snacks in einem Run", 25),
        ("Erreiche eine 8x Combo", 35),
        ("Erziele 250 Punkte in einem Run", 30),
        ("Sammle 1 Power-Up ein", 25),
        ("Fange 15 Snacks ohne Gefahr", 50),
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
        if (cachedData.unlockedSkins == null || cachedData.unlockedSkins.Count == 0)
        {
            cachedData.unlockedSkins = new List<int> { 0 };
        }
        if (cachedData.topScores == null)
        {
            cachedData.topScores = new List<int>();
        }
    }

    public static void Save()
    {
        if (cachedData == null)
        {
            cachedData = new ProgressionSaveData();
        }
        PlayerPrefs.SetString(activeSaveKey, JsonUtility.ToJson(cachedData));
        PlayerPrefs.SetFloat(PowerUpController.MagnetUpgradeKey, cachedData.magnetLevel * 1.5f);
        PlayerPrefs.Save();
    }

    public static float GetPlateWidthMultiplier()
    {
        return 1f + Data.plateWidthLevel * 0.08f;
    }

    public static float GetMagnetBonusSeconds()
    {
        return Data.magnetLevel * 1.5f;
    }

    public static SkinDefinition GetSelectedSkin()
    {
        int idx = Mathf.Clamp(Data.selectedSkinIndex, 0, Skins.Length - 1);
        return Skins[idx];
    }

    public static bool IsSkinUnlocked(int index)
    {
        return Data.unlockedSkins != null && Data.unlockedSkins.Contains(index);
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

    public static bool TryBuyPlateUpgrade()
    {
        int cost = GetNextPlateUpgradeCost();
        if (cost < 0 || Data.coins < cost)
        {
            return false;
        }
        Data.coins -= cost;
        Data.plateWidthLevel++;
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
        Save();
        return true;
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
        Save();
        return true;
    }

    public static string GetCurrentMissionDescription()
    {
        int idx = Mathf.Abs(Data.activeMissionIndex) % Missions.Length;
        return Missions[idx].desc;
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

    public static RunSummary RecordRunResult(float rawScore, int bestCombo, int snacksCaught, int powerUpsCaught, int hazardsHit)
    {
        ProgressionSaveData d = Data;
        int finalScore = Mathf.Max(0, Mathf.RoundToInt(rawScore));
        int baseCoins = Mathf.Max(5, Mathf.RoundToInt(finalScore / 10f));

        int missionIdx = Mathf.Abs(d.activeMissionIndex) % Missions.Length;
        bool missionDone = CheckMissionCompleted(missionIdx, finalScore, bestCombo, snacksCaught, powerUpsCaught, hazardsHit);
        int missionBonus = missionDone ? Missions[missionIdx].reward : 0;
        string missionName = missionDone ? Missions[missionIdx].desc : string.Empty;

        d.coins += baseCoins + missionBonus;
        d.totalRuns++;
        d.totalSnacksCaught += Mathf.Max(0, snacksCaught);

        if (missionDone)
        {
            d.activeMissionIndex = (missionIdx + 1) % Missions.Length;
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

        var summary = new RunSummary
        {
            finalScore = finalScore,
            bestCombo = bestCombo,
            coinsEarned = baseCoins,
            missionBonusCoins = missionBonus,
            missionCompleted = missionDone,
            completedMissionName = missionName
        };

        string summaryText = missionDone
            ? $"+{baseCoins + missionBonus} Coins (Mission +{missionBonus}!)  |  Best-Combo: {bestCombo}"
            : $"+{baseCoins} Coins  |  Best-Combo: {bestCombo}";

        if (activeSaveKey == DefaultSaveKey)
        {
            PlayerPrefs.SetString(LastRunSummaryKey, summaryText);
        }

        Save();
        return summary;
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
        PlayerPrefs.DeleteKey(activeSaveKey);
        if (activeSaveKey == DefaultSaveKey)
        {
            PlayerPrefs.DeleteKey(LastRunSummaryKey);
            PlayerPrefs.DeleteKey(PowerUpController.MagnetUpgradeKey);
        }
        PlayerPrefs.Save();
    }
}
