using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class PipelineV5VerificationTests
{
    [Test]
    public void ArtAndOptionalBlenderPipelineScripts_AllExist()
    {
        string[] required =
        {
            "Tools/Art/process_2d_assets.py",
            "Tools/Blender/README.md",
            "Tools/Blender/common.py",
            "Tools/Blender/snackinator_pipeline.py",
        };
        foreach (string rel in required)
        {
            Assert.IsTrue(File.Exists(rel), $"Missing art pipeline file: {rel}");
        }
    }

    [Test]
    public void Core2DAndVfxSprites_AllExist()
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
            "Assets/Sprites/vfx_arm_tip_beam.png",
            "Assets/Sprites/menu_robot_idle.png",
            "Assets/Sprites/menu_robot_blink.png",
            "Assets/Sprites/menu_robot_happy.png",
            "Assets/Sprites/menu_robot_miss.png",
            "Assets/Sprites/menu_robot_lookup.png",
            "Assets/Sprites/menu_lights_left_signs.png",
            "Assets/Sprites/menu_lights_right_signs.png",
            "Assets/Sprites/menu_lights_vending.png",
            "Assets/Sprites/menu_lights_windows.png",
            "Assets/Sprites/robot_arm_left.png",
            "Assets/Sprites/robot_arm_right.png",
            "Assets/Sprites/robot_arm_left_glow.png",
            "Assets/Sprites/robot_arm_right_glow.png",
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
            Assert.IsTrue(File.Exists(rel), $"Missing core sprite: {rel}");
        }
    }

    [Test]
    public void AllSnackConfigs_DropImmediatelyAtFrontEdge_AndPrefabsAreLarge()
    {
        string[] guids = AssetDatabase.FindAssets("t:SnackConfig", new[] { "Assets/Data/Snacks" });
        Assert.AreEqual(10, guids.Length, "Expected 10 SnackConfig assets.");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SnackConfig cfg = AssetDatabase.LoadAssetAtPath<SnackConfig>(path);
            Assert.IsNotNull(cfg, $"Failed to load {path}");
            Assert.AreEqual(0f, cfg.hoverDelay, 0.0001f, $"Expected hoverDelay == 0 on {cfg.name}");
            Assert.IsNotNull(cfg.prefab, $"Missing prefab on {cfg.name}");
            Assert.GreaterOrEqual(cfg.prefab.transform.localScale.x, 1.0f, $"Expected enlarged prefab scale >= 1.0 on {cfg.prefab.name}");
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
    public void Localization_KeysExistInBothLanguages()
    {
        GameLanguage prev = LocalizationManager.CurrentLanguage;
        try
        {
            string[] keys = { "btn_start", "btn_shop", "btn_records", "hud_score", "hud_time", "hud_coins", "hud_best" };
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

    [Test]
    public void V7_LookUpPoseAndGrayscaleShader_ExistAndWork()
    {
        var shader = Shader.Find("Sprites/SnackDesaturate");
        Assert.IsNotNull(shader, "Missing shader Sprites/SnackDesaturate");
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SnackShelfGrayscale_M.mat");
        Assert.IsNotNull(mat, "Missing material Assets/Materials/SnackShelfGrayscale_M.mat");

        var go = new GameObject("LookUpTest");
        try
        {
            go.AddComponent<SpriteRenderer>();
            var catcher = go.AddComponent<MenuRobotCatcher>();
            catcher.TriggerLookUp(0.5f);
            Assert.AreEqual("LookUp", catcher.CurrentExpression);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
