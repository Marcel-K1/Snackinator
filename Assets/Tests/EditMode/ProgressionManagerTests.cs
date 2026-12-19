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
}
