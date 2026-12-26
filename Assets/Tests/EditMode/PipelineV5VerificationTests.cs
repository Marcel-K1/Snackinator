using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class PipelineV5VerificationTests
{
    [Test]
    public void BlenderPipelineScripts_AllExist()
    {
        string[] required =
        {
            "Tools/Blender/README.md",
            "Tools/Blender/common.py",
            "Tools/Blender/snackinator_pipeline.py",
            "Tools/Blender/gen_snacks.py",
            "Tools/Blender/gen_vending.py",
            "Tools/Blender/gen_robot.py",
            "Tools/Blender/gen_menu_city.py",
            "Tools/Blender/gen_ui_icons.py",
        };
        foreach (string rel in required)
        {
            Assert.IsTrue(File.Exists(rel), $"Missing Blender pipeline file: {rel}");
        }
    }

    [Test]
    public void BlenderGeneratedSprites_AllExist()
    {
        string[] expected =
        {
            "Assets/Sprites/snack_soda.png",
            "Assets/Sprites/snack_chocolate.png",
            "Assets/Sprites/snack_chips.png",
            "Assets/Sprites/snack_nuts.png",
            "Assets/Sprites/snack_candy.png",
            "Assets/Sprites/powerup_magnet.png",
            "Assets/Sprites/powerup_clock.png",
            "Assets/Sprites/hazard_toxic_can.png",
            "Assets/Sprites/malus_shrink.png",
            "Assets/Sprites/malus_skew.png",
            "Assets/Sprites/vendingmachine_neon.png",
            "Assets/Sprites/vfx_led_strip.png",
            "Assets/Sprites/vfx_item_glow.png",
            "Assets/Sprites/ad_banner_top.png",
            "Assets/Sprites/ad_banner_bottom.png",
            "Assets/Sprites/menu_robot_idle.png",
            "Assets/Sprites/menu_robot_blink.png",
            "Assets/Sprites/menu_robot_happy.png",
            "Assets/Sprites/menu_robot_miss.png",
            "Assets/Sprites/robot_arm_left.png",
            "Assets/Sprites/robot_arm_right.png",
            "Assets/Sprites/robot_arm_left_glow.png",
            "Assets/Sprites/robot_arm_right_glow.png",
            "Assets/Sprites/vfx_arm_spot_cone.png",
            "Assets/Sprites/menu_alley_bg.png",
            "Assets/Sprites/icon_clock.png",
            "Assets/Sprites/icon_score.png",
            "Assets/Sprites/icon_combo.png",
            "Assets/Sprites/icon_trophy.png",
            "Assets/Sprites/icon_coin.png",
            "Assets/Sprites/icon_shop_bag.png",
            "Assets/Sprites/icon_mode_bolt.png",
        };
        foreach (string rel in expected)
        {
            Assert.IsTrue(File.Exists(rel), $"Missing Blender-rendered sprite: {rel}");
        }
    }

    [Test]
    public void AllSnackConfigs_DropImmediatelyAtFrontEdge()
    {
        string[] guids = AssetDatabase.FindAssets("t:SnackConfig", new[] { "Assets/Data/Snacks" });
        Assert.AreEqual(10, guids.Length, "Expected 10 SnackConfig assets.");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SnackConfig cfg = AssetDatabase.LoadAssetAtPath<SnackConfig>(path);
            Assert.IsNotNull(cfg, $"Failed to load {path}");
            Assert.AreEqual(0f, cfg.hoverDelay, 0.0001f, $"Expected hoverDelay == 0 on {cfg.name}");
        }
    }

    [Test]
    public void MenuEconomyMiniDemo_VisualCatch_NeverPersistsData()
    {
        int coinsBefore = ProgressionManager.Data.coins;
        int highBefore = ProgressionManager.GetEffectiveHighScore();
        float prefsHighBefore = PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f);

        var go = new GameObject("DemoTest");
        try
        {
            var demo = go.AddComponent<MenuEconomyMiniDemo>();
            demo.RecordVisualCatch(Vector3.zero, 15);
            demo.RecordVisualCatch(Vector3.zero, 5);

            Assert.AreEqual(20, demo.DemoScore);
            Assert.AreEqual(3, demo.DemoCoins);
            Assert.AreEqual(coinsBefore, ProgressionManager.Data.coins, "Demo catch must NEVER modify persisted coins.");
            Assert.AreEqual(highBefore, ProgressionManager.GetEffectiveHighScore(), "Demo catch must NEVER modify persisted highscore.");
            Assert.AreEqual(prefsHighBefore, PlayerPrefs.GetFloat(GameManager.HighScoreKey, 300f), "Demo catch must NEVER modify PlayerPrefs.");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void Localization_NewV5Keys_ExistInBothLanguages()
    {
        GameLanguage prev = LocalizationManager.CurrentLanguage;
        try
        {
            string[] keys = { "demo_score_fmt", "demo_coins_fmt", "ad_top_0", "ad_top_1", "ad_bot_0", "ad_bot_1" };
            LocalizationManager.SetLanguage(GameLanguage.English);
            foreach (string k in keys)
            {
                Assert.AreNotEqual(k, LocalizationManager.Get(k), $"Missing EN key: {k}");
            }
            LocalizationManager.SetLanguage(GameLanguage.German);
            foreach (string k in keys)
            {
                Assert.AreNotEqual(k, LocalizationManager.Get(k), $"Missing DE key: {k}");
            }
        }
        finally
        {
            LocalizationManager.SetLanguage(prev);
        }
    }
}
