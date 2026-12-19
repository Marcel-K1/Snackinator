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

        // Skin 1 (Cyber Cyan) costs 40
        Assert.IsTrue(ProgressionManager.TryBuyOrSelectSkin(1));
        Assert.IsTrue(ProgressionManager.IsSkinUnlocked(1));
        Assert.AreEqual(1, ProgressionManager.Data.selectedSkinIndex);
        Assert.AreEqual(10, ProgressionManager.Data.coins);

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
}
