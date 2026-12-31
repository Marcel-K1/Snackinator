using NUnit.Framework;
using UnityEngine;

public class ProgressionManagerTests
{
    private const string TestSaveKey = "Snackinator_TestSave_EditMode";

    [SetUp]
    public void SetUp()
    {
        ProgressionManager.OverrideSaveKeyForTests(TestSaveKey);
        ProgressionManager.ResetAll();
    }

    [TearDown]
    public void TearDown()
    {
        ProgressionManager.ResetAll();
        ProgressionManager.OverrideSaveKeyForTests(null);
    }

    [Test]
    public void RecordRunResult_AwardsCoinsAndMaintainsTop5Descending()
    {
        int[] runs = { 120, 450, 300, 90, 500, 210 };
        foreach (int s in runs)
        {
            ProgressionManager.RecordRunResult(s, 3, 5, 0, 0);
        }

        var top = ProgressionManager.Data.topScores;
        Assert.AreEqual(5, top.Count);
        Assert.AreEqual(new[] { 500, 450, 300, 210, 120 }, top.ToArray());
        Assert.GreaterOrEqual(ProgressionManager.Data.coins, 167);
    }

    [Test]
    public void MissionCompletion_AwardsBonusAndAdvancesMission()
    {
        Assert.AreEqual(0, ProgressionManager.Data.activeMissionIndex);
        int expectedReward = ProgressionManager.GetCurrentMissionReward();

        RunSummary res = ProgressionManager.RecordRunResult(100, 4, 22, 0, 0);

        Assert.IsTrue(res.missionCompleted);
        Assert.AreEqual(expectedReward, res.missionBonusCoins);
        Assert.AreEqual(1, ProgressionManager.Data.activeMissionIndex);
    }

    [Test]
    public void Upgrades_DeductCoinsAndIncreaseStats()
    {
        ProgressionManager.Data.coins = 200;
        Assert.AreEqual(1f, ProgressionManager.GetPlateWidthMultiplier(), 0.001f);
        Assert.AreEqual(0f, ProgressionManager.GetMagnetBonusSeconds(), 0.001f);

        Assert.IsTrue(ProgressionManager.TryBuyPlateUpgrade());
        Assert.AreEqual(1, ProgressionManager.Data.plateWidthLevel);
        Assert.AreEqual(1.08f, ProgressionManager.GetPlateWidthMultiplier(), 0.001f);

        Assert.IsTrue(ProgressionManager.TryBuyMagnetUpgrade());
        Assert.AreEqual(1, ProgressionManager.Data.magnetLevel);
        Assert.AreEqual(1.5f, ProgressionManager.GetMagnetBonusSeconds(), 0.001f);
    }

    [Test]
    public void Skins_RequireCoinsToUnlockAndSwitchWhenUnlocked()
    {
        ProgressionManager.Data.coins = 50;

        // Skin 1 (Petrol Mint) costs 40; first shop purchase also awards shop_first (+20 C)
        Assert.IsTrue(ProgressionManager.TryBuyOrSelectSkin(1));
        Assert.IsTrue(ProgressionManager.IsSkinUnlocked(1));
        Assert.AreEqual(1, ProgressionManager.Data.selectedSkinIndex);
        Assert.IsTrue(ProgressionManager.IsAchievementUnlocked("shop_first"));
        Assert.AreEqual(30, ProgressionManager.Data.coins);

        // Skin 2 (Neon Magenta) costs 80 -> unaffordable
        Assert.IsFalse(ProgressionManager.TryBuyOrSelectSkin(2));
        Assert.IsFalse(ProgressionManager.IsSkinUnlocked(2));

        // Switch back to free Skin 0
        Assert.IsTrue(ProgressionManager.TryBuyOrSelectSkin(0));
        Assert.AreEqual(0, ProgressionManager.Data.selectedSkinIndex);
    }

    [Test]
    public void TutorialFlag_PersistsAfterMarkingSeen()
    {
        Assert.IsFalse(ProgressionManager.Data.tutorialSeen);
        ProgressionManager.MarkTutorialSeen();
        ProgressionManager.Load();
        Assert.IsTrue(ProgressionManager.Data.tutorialSeen);
    }

    [Test]
    public void SaveNamedScore_SortsDescendingTrimsTop5AndNormalizesNames()
    {
        ProgressionManager.SaveNamedScore("  Alice  ", 320);
        ProgressionManager.SaveNamedScore("", 540); // -> "Gast"
        ProgressionManager.SaveNamedScore("VeryLongPlayerNameBeyond14", 410);
        ProgressionManager.SaveNamedScore("Ben", 150);
        ProgressionManager.SaveNamedScore("Clara", 280);
        ProgressionManager.SaveNamedScore("Max", 100); // dropped

        var lb = ProgressionManager.GetLeaderboard();
        Assert.AreEqual(5, lb.Count);
        Assert.AreEqual("Gast", lb[0].playerName);
        Assert.AreEqual(540, lb[0].score);
        Assert.AreEqual(14, lb[1].playerName.Length);
        Assert.AreEqual(410, lb[1].score);
        Assert.AreEqual("Alice", lb[2].playerName);
        Assert.AreEqual(320, lb[2].score);
        Assert.AreEqual("Clara", lb[3].playerName);
        Assert.AreEqual(280, lb[3].score);
        Assert.AreEqual("Ben", lb[4].playerName);
        Assert.AreEqual(150, lb[4].score);
        Assert.AreEqual(new[] { 540, 410, 320, 280, 150 }, ProgressionManager.Data.topScores.ToArray());
    }

    [Test]
    public void QualifiesForLeaderboard_ChecksEmptyAndFullStates()
    {
        Assert.IsFalse(ProgressionManager.QualifiesForLeaderboard(0));
        Assert.IsTrue(ProgressionManager.QualifiesForLeaderboard(50));

        for (int i = 1; i <= 5; i++)
        {
            ProgressionManager.SaveNamedScore($"P{i}", i * 100);
        }

        Assert.IsFalse(ProgressionManager.QualifiesForLeaderboard(99));
        Assert.IsTrue(ProgressionManager.QualifiesForLeaderboard(100));
        Assert.IsTrue(ProgressionManager.QualifiesForLeaderboard(600));
    }

    [Test]
    public void DifficultyModes_UnlockAtHighscoreMilestones()
    {
        Assert.IsTrue(ProgressionManager.IsDifficultyUnlocked(GameDifficultyMode.Normal));
        Assert.IsFalse(ProgressionManager.IsDifficultyUnlocked(GameDifficultyMode.Turbo));
        Assert.IsFalse(ProgressionManager.IsDifficultyUnlocked(GameDifficultyMode.Chaos));
        Assert.IsFalse(ProgressionManager.HasMultipleDifficultiesUnlocked());
        Assert.IsFalse(ProgressionManager.TrySelectDifficulty(GameDifficultyMode.Turbo));

        Assert.AreEqual("Raspberry PI", ProgressionManager.GetDifficultyDefinition(GameDifficultyMode.Normal).displayName);
        Assert.AreEqual("Intel Pentium", ProgressionManager.GetDifficultyDefinition(GameDifficultyMode.Turbo).displayName);
        Assert.AreEqual("Quantum Dot", ProgressionManager.GetDifficultyDefinition(GameDifficultyMode.Chaos).displayName);

        var r1 = ProgressionManager.RecordRunResult(260, 4, 12, 0, 0, 0, true);
        Assert.IsTrue(ProgressionManager.IsDifficultyUnlocked(GameDifficultyMode.Turbo));
        Assert.IsTrue(ProgressionManager.HasMultipleDifficultiesUnlocked());
        Assert.IsFalse(ProgressionManager.IsDifficultyUnlocked(GameDifficultyMode.Chaos));
        Assert.IsTrue(r1.newlyUnlockedDifficulties.Contains("Intel Pentium"));
        Assert.IsTrue(ProgressionManager.TrySelectDifficulty(GameDifficultyMode.Turbo));
        Assert.AreEqual(GameDifficultyMode.Turbo, ProgressionManager.GetSelectedDifficulty());
        // Player can step back down to easier mode
        Assert.IsTrue(ProgressionManager.TrySelectDifficulty(GameDifficultyMode.Normal));
        Assert.AreEqual(GameDifficultyMode.Normal, ProgressionManager.GetSelectedDifficulty());

        var r2 = ProgressionManager.RecordRunResult(560, 6, 20, 0, 0, 1, true);
        Assert.IsTrue(ProgressionManager.IsDifficultyUnlocked(GameDifficultyMode.Chaos));
        Assert.IsTrue(r2.newlyUnlockedDifficulties.Contains("Quantum Dot"));
        Assert.IsTrue(ProgressionManager.TrySelectDifficulty(GameDifficultyMode.Chaos));
    }

    [Test]
    public void V16_WinCreditsCoins_And_LoseDeductsClampedToZero()
    {
        ProgressionManager.Data.coins = 5;
        var loseRes = ProgressionManager.RecordRunResult(80, 2, 12, 0, 0, 0, false);
        Assert.IsFalse(loseRes.beatBest);
        Assert.AreEqual(0, ProgressionManager.Data.coins, "Lost run must clamp coin balance >= 0, never negative.");
        Assert.AreEqual(0, loseRes.coinsAfter);

        ProgressionManager.Data.coins = 20;
        var losePartial = ProgressionManager.RecordRunResult(120, 2, 6, 0, 0, 0, false);
        Assert.AreEqual(14, ProgressionManager.Data.coins, "Lost run must deduct inserted snack coins.");
        Assert.AreEqual(-6, losePartial.coinDelta);

        var winRes = ProgressionManager.RecordRunResult(300, 5, 10, 0, 0, 0, true);
        Assert.IsTrue(winRes.beatBest);
        Assert.Greater(ProgressionManager.Data.coins, 14, "Winning run must refill/credit coins.");
        Assert.Greater(winRes.coinDelta, 0);
    }

    [Test]
    public void AchievementsAndDailyMissions_UnlockAndAwardCoinsOnce()
    {
        ProgressionManager.EnsureDailyMissionsForDateForTest("2026-12-25");
        var dailies = ProgressionManager.GetDailyMissions();
        Assert.AreEqual(3, dailies.Count);

        RunSummary s1 = ProgressionManager.RecordRunResult(300, 6, 25, 2, 0, 1);
        Assert.IsTrue(ProgressionManager.IsAchievementUnlocked("first_run"));
        Assert.IsTrue(ProgressionManager.IsAchievementUnlocked("combo_5"));
        Assert.IsTrue(ProgressionManager.IsAchievementUnlocked("fever_first"));
        Assert.IsTrue(ProgressionManager.IsAchievementUnlocked("score_250"));
        Assert.Greater(s1.achievementBonusCoins, 0);

        int countAfterFirst = ProgressionManager.GetUnlockedAchievementCount();
        RunSummary s2 = ProgressionManager.RecordRunResult(300, 6, 10, 0, 0, 1);
        Assert.AreEqual(countAfterFirst, ProgressionManager.GetUnlockedAchievementCount());
        Assert.AreEqual(0, s2.achievementBonusCoins);
    }

    [Test]
    public void BonusChanceUpgradeAndMachineThemes_WorkAndPersist()
    {
        ProgressionManager.Data.coins = 250;
        Assert.AreEqual(1f, ProgressionManager.GetBonusChanceMultiplier(), 0.001f);

        Assert.IsTrue(ProgressionManager.TryBuyBonusChanceUpgrade());
        Assert.AreEqual(1, ProgressionManager.Data.bonusChanceLevel);
        Assert.AreEqual(1.12f, ProgressionManager.GetBonusChanceMultiplier(), 0.001f);
        Assert.IsTrue(ProgressionManager.IsAchievementUnlocked("shop_first"));

        Assert.IsFalse(ProgressionManager.IsMachineThemeUnlocked(1));
        Assert.IsTrue(ProgressionManager.TryBuyOrSelectMachineTheme(1));
        Assert.IsTrue(ProgressionManager.IsMachineThemeUnlocked(1));
        Assert.AreEqual(1, ProgressionManager.Data.selectedMachineThemeIndex);

        ProgressionManager.Load();
        Assert.AreEqual(1, ProgressionManager.Data.bonusChanceLevel);
        Assert.AreEqual(1, ProgressionManager.Data.selectedMachineThemeIndex);
    }

    [Test]
    public void CorruptedJson_FallsBackSafelyToDefaults()
    {
        PlayerPrefs.SetString(TestSaveKey, "{NOT VALID JSON!!!");
        PlayerPrefs.Save();
        ProgressionManager.Load();

        Assert.AreEqual(ProgressionManager.CurrentSchemaVersion, ProgressionManager.Data.schemaVersion);
        Assert.AreEqual(0, ProgressionManager.Data.coins);
        Assert.AreEqual(GameDifficultyMode.Normal, ProgressionManager.GetSelectedDifficulty());
        Assert.AreEqual(3, ProgressionManager.GetDailyMissions().Count);
    }
}
