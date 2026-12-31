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
            "Assets/Sprites/powerup_return_catch.png",
            "Assets/Sprites/hazard_toxic_can.png",
            "Assets/Sprites/malus_shrink.png",
            "Assets/Sprites/malus_skew.png",
            "Assets/Sprites/ad_banner_top.png",
            "Assets/Sprites/ad_banner_bottom.png",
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
    public void AllSnackConfigs_DropImmediatelyAtFrontEdge_AndPrefabsSizedCleanly()
    {
        string[] guids = AssetDatabase.FindAssets("t:SnackConfig", new[] { "Assets/Data/Snacks" });
        Assert.AreEqual(11, guids.Length, "Expected 11 SnackConfig assets (incl. ReturnCatchConfig).");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SnackConfig cfg = AssetDatabase.LoadAssetAtPath<SnackConfig>(path);
            Assert.IsNotNull(cfg, $"Failed to load {path}");
            Assert.AreEqual(0f, cfg.hoverDelay, 0.0001f, $"Expected hoverDelay == 0 on {cfg.name}");
            Assert.IsNotNull(cfg.prefab, $"Missing prefab on {cfg.name}");
            float sc = cfg.prefab.transform.localScale.x;
            Assert.GreaterOrEqual(sc, 0.85f, $"Prefab too small on {cfg.prefab.name}");
            Assert.LessOrEqual(sc, 0.96f, $"Prefab too large on {cfg.prefab.name}");
        }
    }

    [Test]
    public void V8_FallThreshold_And_ReturnCatchBonus_WorkCorrectly()
    {
        // 1. Snack fall threshold
        var sGo = new GameObject("TestSnack");
        var puGo = new GameObject("TestPU");
        var armGo = new GameObject("TestArm");
        try
        {
            var snack = sGo.AddComponent<Snack>();
            sGo.transform.position = new Vector3(0f, 10f, 0f);
            snack.SetSpawnOriginForTest(10f, Time.time);
            Assert.IsFalse(snack.IsCatchableNow, "Freshly spawned snack still on shelf must NOT be catchable!");

            sGo.transform.position = new Vector3(0f, 8.0f, 0f);
            snack.SetSpawnOriginForTest(10f, Time.time - 0.5f);
            Assert.IsTrue(snack.IsCatchableNow, "Snack that dropped >= 1.45 units and >= 0.14s MUST be catchable!");

            // 2. Return-path lock vs ReturnCatchPowerUp
            var pu = puGo.AddComponent<PowerUpController>();
            var arm = armGo.AddComponent<AutomaticMovement>();
            arm.SetPhaseForTest(AutomaticMovement.ArmPhase.Returning);
            Assert.IsFalse(arm.CanCatch, "Normal return trip MUST lock catching.");

            pu.ActivateReturnCatchForTest(5f);
            Assert.IsTrue(arm.CanCatch, "ReturnCatchPowerUp MUST allow catching during return trip.");
        }
        finally
        {
            Object.DestroyImmediate(sGo);
            Object.DestroyImmediate(armGo);
            Object.DestroyImmediate(puGo);
        }
    }

    [Test]
    public void V8_MusicSlider_And_ButtonRules_AreConfiguredInMainMenu()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        UnityEngine.UI.Slider musicSlider = null;
        UINeonButtonStyle startStyle = null;
        UINeonButtonStyle shopStyle = null;
        foreach (var sl in Object.FindObjectsByType<UnityEngine.UI.Slider>(FindObjectsInactive.Include))
        {
            if (sl.name == "MusicVolumeSlider") musicSlider = sl;
        }
        Assert.IsNotNull(musicSlider, "MusicVolumeSlider not found in MainMenu.");
        var handleArea = musicSlider.handleRect.parent as RectTransform;
        Assert.AreEqual(Vector2.zero, handleArea.anchorMin, "MusicVolumeSlider Handle Slide Area anchorMin must be (0,0).");
        Assert.AreEqual(Vector2.one, handleArea.anchorMax, "MusicVolumeSlider Handle Slide Area anchorMax must be (1,1).");

        foreach (var bs in Object.FindObjectsByType<UINeonButtonStyle>(FindObjectsInactive.Include))
        {
            if (bs.name == "StartButton") startStyle = bs;
            if (bs.name == "ShopButton") shopStyle = bs;
        }
        Assert.IsNotNull(startStyle, "StartButton must have UINeonButtonStyle.");
        Assert.IsTrue(startStyle.HighlightOutlineByDefault, "StartButton outline must be highlighted by default.");
        Assert.IsNotNull(shopStyle, "ShopButton must have UINeonButtonStyle.");
        Assert.IsFalse(shopStyle.HighlightOutlineByDefault, "ShopButton outline must NOT be highlighted by default.");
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

    [Test]
    public void V9_URP2D_Pipeline_And_LightBudgets_AreConfiguredCleanly()
    {
        var rp = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
        Assert.IsNotNull(rp, "defaultRenderPipeline must be assigned to URP asset.");
        Assert.IsInstanceOf<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(rp);

        string[] normalMaps =
        {
            "Assets/Sprites/vendingmachine_neon_n.png",
            "Assets/Sprites/menu_alley_bg_n.png",
            "Assets/Sprites/robot_arm_left_n.png",
            "Assets/Sprites/robot_arm_right_n.png",
            "Assets/Sprites/menu_robot_idle_n.png",
        };
        foreach (var nm in normalMaps)
        {
            Assert.IsTrue(File.Exists(nm), $"Missing normal map: {nm}");
        }

        // Game scene budget <= 6 Light2D, 0 legacy 3D Lights, 0 shadows
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var gameLights2D = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        var gameLights3D = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        Assert.AreEqual(0, gameLights3D.Length, "Game.unity must have 0 legacy 3D Lights.");
        Assert.GreaterOrEqual(gameLights2D.Length, 4, "Game.unity should have URP 2D lights.");
        Assert.LessOrEqual(gameLights2D.Length, 6, "Game.unity Light2D mobile budget exceeded (max 6).");
        foreach (var l in gameLights2D)
        {
            Assert.IsFalse(l.shadowsEnabled, $"Light2D {l.name} must keep shadowsEnabled=false for mobile FPS.");
        }

        // MainMenu scene budget <= 5 Light2D, 0 legacy 3D Lights, 0 shadows
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var menuLights2D = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        var menuLights3D = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        Assert.AreEqual(0, menuLights3D.Length, "MainMenu.unity must have 0 legacy 3D Lights.");
        Assert.GreaterOrEqual(menuLights2D.Length, 3, "MainMenu.unity should have URP 2D lights.");
        Assert.LessOrEqual(menuLights2D.Length, 5, "MainMenu.unity Light2D mobile budget exceeded (max 5).");
        foreach (var l in menuLights2D)
        {
            Assert.IsFalse(l.shadowsEnabled, $"Light2D {l.name} must keep shadowsEnabled=false for mobile FPS.");
        }
    }

    [Test]
    public void V9_MockAds_HaveIdenticalDimensions_And_LEDs_AlignToGlassBezel()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var topAd = GameObject.Find("Canvas/TopMockAdBillboard")?.GetComponent<RectTransform>();
        var botAd = GameObject.Find("Canvas/BottomMockAdBillboard")?.GetComponent<RectTransform>();
        Assert.IsNotNull(topAd, "TopMockAdBillboard missing.");
        Assert.IsNotNull(botAd, "BottomMockAdBillboard missing.");
        Assert.AreEqual(topAd.sizeDelta, botAd.sizeDelta, "Top and Bottom Mock-Ad billboards must have identical sizeDelta.");

        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude))
        {
            if (sr.name.StartsWith("LED_L_")) Assert.AreEqual(-10.96f, sr.transform.position.x, 0.15f, $"{sr.name} X misaligned");
            if (sr.name.StartsWith("LED_R_")) Assert.AreEqual(7.49f, sr.transform.position.x, 0.15f, $"{sr.name} X misaligned");
            if (sr.name.StartsWith("LED_T_")) Assert.AreEqual(14.80f, sr.transform.position.y, 0.15f, $"{sr.name} Y misaligned");
            if (sr.name.StartsWith("LED_B_")) Assert.AreEqual(-12.57f, sr.transform.position.y, 0.15f, $"{sr.name} Y misaligned");
        }
    }

    [Test]
    public void V9_MenuThrusters_And_SnackVariation_AreConfigured()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var thr = Object.FindAnyObjectByType<MenuRobotThrusters>();
        Assert.IsNotNull(thr, "MenuRobotThrusters must be attached to MenuRobot in MainMenu.");
        Assert.IsNotNull(thr.LeftPlume, "LeftPlume missing.");
        Assert.IsNotNull(thr.RightPlume, "RightPlume missing.");
        Assert.IsNotNull(thr.ThrusterLight2D, "ThrusterLight2D missing.");

        var mrs = Object.FindAnyObjectByType<MenuRainSpawner>();
        Assert.IsNotNull(mrs);
        Assert.Less(mrs.MinScaleMultiplier, mrs.MaxScaleMultiplier);
        Assert.IsTrue(mrs.EnableColorVariation);

        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var ss = Object.FindAnyObjectByType<SnackSpawner>();
        Assert.IsNotNull(ss);
        Assert.IsFalse(ss.EnableRandomSnackScale, "V14: Level snack size must be constant (random scale disabled).");
        Assert.AreEqual(1.0f, ss.ConstantRegularScaleMultiplier, 0.01f);
        Assert.IsTrue(ss.EnableRegularColorVariation);
    }

    [Test]
    public void V10_ExclusiveHoverOutline_TurnsOffStartWhenHoveringOtherButton()
    {
        UINeonButtonStyle.ResetHoveredForTest();
        var sGo = new GameObject("Start", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        var oGo = new GameObject("Other", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        try
        {
            var start = sGo.GetComponent<UINeonButtonStyle>();
            var other = oGo.GetComponent<UINeonButtonStyle>();
            start.SetHighlightOutlineByDefault(true);
            other.SetHighlightOutlineByDefault(false);
            Assert.IsTrue(start.IsOutlineLitNow, "START should glow by default when nothing else is hovered.");

            other.OnPointerEnter(null);
            Assert.IsTrue(other.IsOutlineLitNow, "Hovered button MUST light up.");
            start.SetHighlightOutlineByDefault(true); // triggers ApplyImmediate
            Assert.IsFalse(start.IsOutlineLitNow, "START outline MUST turn off when hovering another button.");

            other.OnPointerExit(null);
            start.SetHighlightOutlineByDefault(true);
            Assert.IsFalse(start.IsOutlineLitNow, "V12: START outline MUST stay OFF after exiting another button until START itself is hovered.");

            start.OnPointerEnter(null);
            Assert.IsTrue(start.IsOutlineLitNow, "V12: START outline returns ONLY when START itself is hovered again.");
        }
        finally
        {
            UINeonButtonStyle.ResetHoveredForTest();
            Object.DestroyImmediate(sGo);
            Object.DestroyImmediate(oGo);
        }
    }

    [Test]
    public void V10_ThrustersAlignedNoGroundRing_CleanLookUpVisor_And_SnackGlowMaterials()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        Assert.IsNull(GameObject.Find("MenuRobot/ThrustersRoot/ThrusterGroundRing"), "Ground ring MUST be removed.");

        var plumeSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/vfx_thruster_plume.png");
        Assert.IsNotNull(plumeSpr);
        float pivotNormY = plumeSpr.pivot.y / plumeSpr.rect.height;
        Assert.GreaterOrEqual(pivotNormY, 0.90f, "Thruster plume pivot must be at top nozzle.");

        var menuMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MenuSnackLitGlow_M.mat");
        var gameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/GameSnackLitGlow_M.mat");
        Assert.IsNotNull(menuMat);
        Assert.IsNotNull(gameMat);
        Assert.AreEqual("Custom/URP2D_SnackLitGlow", menuMat.shader.name);
        Assert.AreEqual("Custom/URP2D_SnackLitGlow", gameMat.shader.name);
    }

    [Test]
    public void V10_SkewRebalance_ThickerAds_And_SettingsItemGuideExist()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var pu = Object.FindAnyObjectByType<PowerUpController>();
        Assert.IsNotNull(pu);
        Assert.AreEqual(0.86f, pu.SkewWidthMultiplier, 0.02f);
        Assert.AreEqual(11.5f, pu.SkewTiltDegrees, 0.2f);
        Assert.AreEqual(4.5f, pu.SkewDefaultDuration, 0.1f);

        var topAd = GameObject.Find("Canvas/TopMockAdBillboard")?.GetComponent<RectTransform>();
        var botAd = GameObject.Find("Canvas/BottomMockAdBillboard")?.GetComponent<RectTransform>();
        Assert.IsNotNull(topAd);
        Assert.IsNotNull(botAd);
        Assert.AreEqual(new Vector2(1040f, 138f), topAd.sizeDelta);
        Assert.AreEqual(topAd.sizeDelta, botAd.sizeDelta);

        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var guide = Object.FindAnyObjectByType<ItemGuidePanelUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(guide, "ItemGuidePanelUI must exist in MainMenu.");
        Assert.AreEqual(6, guide.Rows.Length);

        GameLanguage prev = LocalizationManager.CurrentLanguage;
        try
        {
            string[] keys = { "btn_items_guide", "title_items_guide", "guide_magnet_d", "guide_time_d", "guide_return_d", "guide_hazard_d", "guide_shrink_d", "guide_skew_d" };
            LocalizationManager.SetLanguage(GameLanguage.English);
            foreach (var k in keys) Assert.AreNotEqual(k, LocalizationManager.Get(k));
            LocalizationManager.SetLanguage(GameLanguage.German);
            foreach (var k in keys) Assert.AreNotEqual(k, LocalizationManager.Get(k));
        }
        finally
        {
            LocalizationManager.SetLanguage(prev);
        }
    }

    [Test]
    public void V11_HybridTheme_SingleSpotPerArm_And_MusicRouting_AreValid()
    {
        // Hybrid Theme Tokens check
        Assert.AreEqual(new Color32(0x09, 0x0B, 0x10, 0xFF), (Color32)SnackinatorTheme.Obsidian);
        Assert.AreEqual(new Color32(0x19, 0x1C, 0x38, 0xFF), (Color32)SnackinatorTheme.DeepIndigo);
        Assert.AreEqual(new Color32(0x00, 0x4D, 0xFF, 0xFF), (Color32)SnackinatorTheme.LaserCobalt);
        Assert.AreEqual(new Color32(0x8D, 0x00, 0xFF, 0xFF), (Color32)SnackinatorTheme.UltraViolet);
        Assert.AreEqual(new Color32(0xFF, 0x00, 0x7F, 0xFF), (Color32)SnackinatorTheme.SunsetMagenta);
        Assert.AreEqual(new Color32(0xFF, 0xB0, 0x00, 0xFF), (Color32)SnackinatorTheme.AmberGlow);

        // Strictly 1 Light2D spotlight per arm & 0 ArmTipBeam children in Game.unity
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        foreach (var armName in new[] { "RobotArmLeft", "RobotArmRight" })
        {
            var arm = GameObject.Find("RobotArmsRig/" + armName);
            Assert.IsNotNull(arm, $"{armName} missing.");
            var spots = arm.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true);
            Assert.AreEqual(1, spots.Length, $"{armName} MUST have strictly 1 Light2D spotlight.");
            Assert.IsNull(arm.transform.Find("ArmTipBeam"), $"{armName} must NOT have duplicate ArmTipBeam.");
        }
        var allGameLights = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        Assert.LessOrEqual(allGameLights.Length, 6, "Game Light2D budget exceeded.");
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (src.loop && src.clip != null) Assert.AreEqual("Music", src.outputAudioMixerGroup?.name, "Game looping music must route to Music group.");
        }

        // MainMenu music routing & slider check
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        foreach (var src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (src.loop && src.clip != null) Assert.AreEqual("Music", src.outputAudioMixerGroup?.name, "MainMenu looping music must route to Music group.");
        }
    }

    [Test]
    public void V12_SinglePersistentEventSystemPerScene()
    {
        string[] scenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Game.unity", "Assets/Scenes/Win.unity", "Assets/Scenes/Loose.unity" };
        foreach (string s in scenes)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(s, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var ess = Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
            Assert.AreEqual(1, ess.Length, $"{s} MUST have strictly 1 EventSystem.");
            Assert.IsNull(ess[0].firstSelectedGameObject, $"{s} EventSystem.firstSelectedGameObject must be null to prevent auto-focus snap-back.");
            if (!s.Contains("Game"))
            {
                Assert.IsNull(ess[0].transform.parent, $"{s} EventSystem must sit at scene root so panel toggles never kill input.");
            }
        }
    }

    [Test]
    public void V12_ExclusiveButtonOutline_NeverSnapsBackToStartOnExit()
    {
        UINeonButtonStyle.ResetFocusState();
        var sGo = new GameObject("Start", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        var oGo = new GameObject("Options", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        try
        {
            var start = sGo.GetComponent<UINeonButtonStyle>();
            var options = oGo.GetComponent<UINeonButtonStyle>();
            start.SetHighlightOutlineByDefault(true);
            options.SetHighlightOutlineByDefault(false);

            Assert.IsTrue(start.IsOutlineLitNow, "Fresh idle START should glow by default.");
            options.OnPointerEnter(null);
            Assert.IsTrue(options.IsOutlineLitNow, "Options should glow when hovered.");
            start.SetHighlightOutlineByDefault(true); // EditMode doesn't run OnEnable/Update automatically
            Assert.IsFalse(start.IsOutlineLitNow, "START must turn OFF when Options is hovered.");

            options.OnPointerExit(null);
            Assert.IsFalse(options.IsOutlineLitNow, "Options turns OFF on exit.");
            start.SetHighlightOutlineByDefault(true);
            Assert.IsFalse(start.IsOutlineLitNow, "START must NOT snap back on exit across gap!");

            start.OnPointerEnter(null);
            Assert.IsTrue(start.IsOutlineLitNow, "START turns back ON when START itself is hovered.");
        }
        finally
        {
            UINeonButtonStyle.ResetFocusState();
            Object.DestroyImmediate(sGo);
            Object.DestroyImmediate(oGo);
        }
    }

    [Test]
    public void V12_SettingsBackButton_And_ItemGuideRoundtrip_Reliable()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas");
        var mm = canvas.GetComponent<MenuManager>();
        var mainMenu = canvas.transform.Find("MainMenu");
        var options = canvas.transform.Find("OptionsMenu");
        var guideTr = canvas.transform.Find("ItemGuidePanel");
        var vfx = canvas.transform.Find("FlyingDeltaPool");

        Assert.IsNotNull(mm);
        Assert.IsNotNull(mainMenu);
        Assert.IsNotNull(options);
        Assert.IsNotNull(guideTr);
        Assert.IsNotNull(vfx);

        // Draw order: modal panels strictly above FlyingDeltaPool
        Assert.Greater(options.GetSiblingIndex(), vfx.GetSiblingIndex(), "OptionsMenu must draw ABOVE FlyingDeltaPool.");
        Assert.Greater(guideTr.GetSiblingIndex(), vfx.GetSiblingIndex(), "ItemGuidePanel must draw ABOVE FlyingDeltaPool.");

        var opt = options.GetComponent<OptionMenu>();
        var guide = guideTr.GetComponent<ItemGuidePanelUI>();
        var optSo = new SerializedObject(opt);
        Assert.IsNotNull(opt.BackButton, "OptionMenu.BackButton must be wired.");
        Assert.IsNotNull(optSo.FindProperty("m_masterPercentText").objectReferenceValue, "MasterPercentText must be wired.");
        Assert.IsNotNull(optSo.FindProperty("m_musicPercentText").objectReferenceValue, "MusicPercentText must be wired.");
        Assert.IsNotNull(optSo.FindProperty("m_effectsPercentText").objectReferenceValue, "EffectsPercentText must be wired.");
        Assert.IsNotNull(opt.LangEnButton, "LangEnButton must be wired.");
        Assert.IsNotNull(opt.LangDeButton, "LangDeButton must be wired.");

        GameLanguage prevLang = LocalizationManager.CurrentLanguage;
        try
        {
            mm.ShowNext(options);
            Assert.IsTrue(options.gameObject.activeSelf);
            Assert.IsFalse(mainMenu.gameObject.activeSelf);

            opt.SelectGerman();
            opt.SelectEnglish();
            opt.CloseSettings();
            Assert.IsFalse(options.gameObject.activeSelf, "OptionsMenu MUST close after ZURÜCK.");
            Assert.IsTrue(mainMenu.gameObject.activeSelf, "MainMenu MUST be active again after ZURÜCK.");

            // V16: HELP submenu opens directly from MainMenu and returns cleanly to MainMenu
            guide.Open();
            Assert.IsTrue(guide.gameObject.activeSelf);
            Assert.IsFalse(mainMenu.gameObject.activeSelf);

            guide.Close();
            Assert.IsFalse(guide.gameObject.activeSelf);
            Assert.IsTrue(mainMenu.gameObject.activeSelf, "HELP must return cleanly to MainMenu.");
        }
        finally
        {
            LocalizationManager.SetLanguage(prevLang);
        }
    }

    [Test]
    public void V12_MainMenuNightSky_WiredWithZeroExtraLights()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var sky = Object.FindAnyObjectByType<MenuNightSkyController>();
        Assert.IsNotNull(sky, "MenuNightSkyController missing in MainMenu.");
        Assert.IsNotNull(sky.MoonRenderer, "MoonRenderer missing.");
        Assert.IsNotNull(sky.MoonRenderer.sprite, "Moon sprite missing.");
        Assert.IsNotNull(sky.StarLayerA, "StarLayerA missing.");
        Assert.IsNotNull(sky.StarLayerA.sprite, "StarLayerA sprite missing.");
        Assert.IsNotNull(sky.StarLayerB, "StarLayerB missing.");
        Assert.IsNotNull(sky.StarLayerB.sprite, "StarLayerB sprite missing.");

        var lights = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        Assert.LessOrEqual(lights.Length, 5, "MainMenu Light2D budget exceeded (night sky must add 0 extra Light2Ds).");
    }

    [Test]
    public void V13_MenuBackgroundPause_PausesAndResumesOnSubmenus()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas");
        var mm = canvas.GetComponent<MenuManager>();
        var opt = canvas.transform.Find("OptionsMenu");
        var optComp = opt.GetComponent<OptionMenu>();
        var shopUi = Object.FindAnyObjectByType<ShopAndMetaUI>();

        try
        {
            MenuBackgroundPause.SetPaused(false);
            mm.ShowNext(opt);
            Assert.IsTrue(MenuBackgroundPause.IsPaused, "Opening OptionsMenu MUST pause MainMenu background.");

            optComp.CloseSettings();
            Assert.IsFalse(MenuBackgroundPause.IsPaused, "Closing OptionsMenu back to MainMenu MUST resume background.");

            var guideComp = canvas.transform.Find("ItemGuidePanel").GetComponent<ItemGuidePanelUI>();
            guideComp.Open();
            Assert.IsTrue(MenuBackgroundPause.IsPaused, "Opening HELP MUST pause MainMenu background.");
            guideComp.Close();
            Assert.IsFalse(MenuBackgroundPause.IsPaused, "Closing HELP back to MainMenu MUST resume background.");

            if (shopUi != null)
            {
                shopUi.OpenShop();
                Assert.IsTrue(MenuBackgroundPause.IsPaused, "Opening Shop MUST pause background.");
                shopUi.CloseShop();
                Assert.IsFalse(MenuBackgroundPause.IsPaused, "Closing Shop MUST resume background.");
            }
        }
        finally
        {
            MenuBackgroundPause.SetPaused(false);
        }
    }

    [Test]
    public void V13_DifficultyOutlines_And_RandomAccentColors_WorkCleanly()
    {
        UINeonButtonStyle.ResetFocusState();
        var go = new GameObject("DiffTest", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        try
        {
            var st = go.GetComponent<UINeonButtonStyle>();
            st.SetHighlightOutlineByDefault(false);
            st.SetSelectedState(true);
            Assert.IsTrue(st.IsSelectedState, "Difficulty button active marker must persist.");
            Assert.IsFalse(st.IsOutlineLitNow, "Active marker uses Amber inner outline, not hover neon rim.");

            st.OnPointerEnter(null);
            Color c1 = st.CurrentAccentColor;
            Assert.IsTrue(st.IsOutlineLitNow, "Hover rim must turn on during hover.");
            st.OnPointerExit(null);
            Assert.IsTrue(st.IsSelectedState, "Active marker must remain intact after hover exit.");

            st.OnPointerEnter(null);
            Color c2 = st.CurrentAccentColor;
            Assert.AreNotEqual(c1, c2, "Consecutive hovers must pick a fresh random Hybrid accent color.");
        }
        finally
        {
            UINeonButtonStyle.ResetFocusState();
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void V13_MenuSnackScaleCapped_And_GameTopHudHasNoEmptyCoinsPod()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var mrs = Object.FindAnyObjectByType<MenuRainSpawner>();
        Assert.IsNotNull(mrs);
        Assert.LessOrEqual(mrs.MaxScaleMultiplier, 1.0f, "MainMenu snack max scale must be tightly capped (<= 1.0).");
        Assert.LessOrEqual(Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude).Length, 5);

        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var coinsPod = GameObject.Find("Canvas/SafeAreaPanel/LevelManager/TopHudBar/HudPod_Coins");
        Assert.IsTrue(coinsPod == null || !coinsPod.activeSelf, "Empty HudPod_Coins placeholder must be hidden/removed.");

        var bg = GameObject.Find("Background")?.GetComponent<SpriteRenderer>();
        Assert.IsNotNull(bg);
        Assert.AreEqual("VendingMachineLit_M", bg.sharedMaterial.name, "Vending machine must use VendingMachineLit_M for clear visibility.");

        var lights = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        Assert.LessOrEqual(lights.Length, 6, "Game Light2D budget exceeded.");
        foreach (var l in lights)
        {
            if (l.name == "LeftArmTipLight2D" || l.name == "RightArmTipLight2D")
            {
                Assert.GreaterOrEqual(l.pointLightOuterAngle, 70f, $"{l.name} spotlight cone must be wide.");
                Assert.GreaterOrEqual(l.pointLightInnerRadius, 4f, $"{l.name} spotlight inner radius must be bright & broad.");
            }
        }
    }

    [Test]
    public void V13_PopOutNeonOutlineShader_And_ShelfVisuals_Configured()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SnackShelfGrayscale_M.mat");
        Assert.IsNotNull(mat);
        Assert.IsTrue(mat.HasProperty("_FillProgress"), "Shader must expose _FillProgress for Pop-Out animation.");
        Assert.IsTrue(mat.HasProperty("_OutlineColor"), "Shader must expose _OutlineColor for neon outline.");
        Assert.IsTrue(mat.HasProperty("_InnerAlpha"), "Shader must expose _InnerAlpha for transparent queued state.");

        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var sv = Object.FindAnyObjectByType<SnackShelfVisuals>();
        Assert.IsNotNull(sv);
        Assert.Greater(sv.PopOutDuration, 0.05f, "PopOutDuration must be configured > 0.");
    }

    [Test]
    public void V14_AllButtonsRounded_And_SlidersOpaqueNoColorTint()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        string[] checkBtns = { "LangEnBtn", "LangDeBtn", "RekTab_0", "RekTab_1", "RekTab_2", "StartButton", "HelpButton", "LanguageQuickBtn" };
        foreach (string bn in checkBtns)
        {
            UnityEngine.UI.Button found = null;
            foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include))
            {
                if (b.name == bn) { found = b; break; }
            }
            Assert.IsNotNull(found, $"Button {bn} missing in MainMenu.");
            var img = found.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(img.sprite, $"Button {bn} must have a rounded 9-sliced Sprite.");
            Assert.AreEqual(UnityEngine.UI.Image.Type.Sliced, img.type, $"Button {bn} must use Sliced image type.");
        }

        foreach (var sl in Object.FindObjectsByType<UnityEngine.UI.Slider>(FindObjectsInactive.Include))
        {
            Assert.AreEqual(UnityEngine.UI.Selectable.Transition.None, sl.transition, $"Slider {sl.name} must NOT use ColorTint (prevents transparency fade!).");
            if (sl.handleRect != null && sl.handleRect.TryGetComponent(out UnityEngine.UI.Image hi))
                Assert.AreEqual(1f, hi.color.a, 0.01f, $"Slider {sl.name} handle must remain opaque.");
        }

        foreach (var tg in Object.FindObjectsByType<UnityEngine.UI.Toggle>(FindObjectsInactive.Include))
        {
            Assert.AreEqual(UnityEngine.UI.Selectable.Transition.None, tg.transition, $"Toggle {tg.name} must NOT use ColorTint.");
        }
    }

    [Test]
    public void V14_RandomPressColors_VaryFromCuratedHybridPalette()
    {
        UINeonButtonStyle.ResetFocusState();
        var go = new GameObject("PressTest", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        try
        {
            var st = go.GetComponent<UINeonButtonStyle>();
            st.OnPointerDown(null);
            Color p1 = st.CurrentPressColor;
            st.OnPointerUp(null);
            st.OnPointerDown(null);
            Color p2 = st.CurrentPressColor;
            Assert.AreNotEqual(p1, p2, "Consecutive presses must pick distinct curated Hybrid colors instead of static Pink.");
        }
        finally
        {
            UINeonButtonStyle.ResetFocusState();
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void V14_GameKeypadAlignedAndMusicDriven_ConstantSnackScale_BrightArmSpots()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var fx = Object.FindAnyObjectByType<VendingMachineDetailFX>();
        Assert.IsNotNull(fx);
        Assert.IsTrue(fx.IsKeypadMusicDriven, "Keypad lighting must be driven purely by music.");

        var fxSo = new SerializedObject(fx);
        var keys = fxSo.FindProperty("keypadKeys");
        Assert.AreEqual(12, keys.arraySize);
        var k0 = keys.GetArrayElementAtIndex(0).objectReferenceValue as SpriteRenderer;
        var k11 = keys.GetArrayElementAtIndex(11).objectReferenceValue as SpriteRenderer;
        Assert.AreEqual(8.86f, k0.transform.position.x, 0.15f, "Keypad_0_0 X misaligned.");
        Assert.AreEqual(4.81f, k0.transform.position.y, 0.15f, "Keypad_0_0 Y misaligned.");
        Assert.AreEqual(10.67f, k11.transform.position.x, 0.15f, "Keypad_3_2 X misaligned.");
        Assert.AreEqual(1.74f, k11.transform.position.y, 0.15f, "Keypad_3_2 Y misaligned.");

        var ss = Object.FindAnyObjectByType<SnackSpawner>();
        Assert.IsFalse(ss.EnableRandomSnackScale, "Level snacks must have constant size.");

        var lights = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        Assert.LessOrEqual(lights.Length, 6);
        foreach (var l in lights)
        {
            if (l.name == "LeftArmTipLight2D" || l.name == "RightArmTipLight2D")
            {
                Assert.GreaterOrEqual(l.intensity, 2.5f, $"{l.name} must remain bright enough for clear 80s contrast.");
                Assert.LessOrEqual(l.intensity, 5.5f, $"V15: {l.name} spotlight must be balanced without overexposure.");
            }
        }

        var pauseIcon = GameObject.Find("Canvas/SafeAreaPanel/LevelManager/TopHudBar/PauseButton/PauseIcon")?.GetComponent<UnityEngine.UI.Image>();
        Assert.IsNotNull(pauseIcon, "PauseButton must contain crisp PauseIcon.");
        Assert.IsNotNull(pauseIcon.sprite, "PauseIcon sprite missing.");
    }

    [Test]
    public void V15_CoinInsert_TopRightScoreFlight_BalancedSpots_And_ButtonOutlines_Valid()
    {
        // 1. ui_neon_rim 9-slice border matches ui_arcade_badge curve
        var rimImp = AssetImporter.GetAtPath("Assets/Sprites/ui_neon_rim.png") as TextureImporter;
        Assert.IsNotNull(rimImp, "ui_neon_rim.png importer missing.");
        Assert.AreEqual(new Vector4(36f, 36f, 36f, 36f), rimImp.spriteBorder, "ui_neon_rim spriteBorder must be (36,36,36,36).");

        // 2. Game.unity: CoinSlotInsertPool, top-right KILOJOULE target, coinSlotWorldTarget, balanced spots
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var gameCoinPool = Object.FindAnyObjectByType<CoinSlotInsertPool>(FindObjectsInactive.Include);
        Assert.IsNotNull(gameCoinPool, "Game.unity must contain CoinSlotInsertPool.");
        Assert.IsNotNull(gameCoinPool.CoinSprite, "Game CoinSlotInsertPool must wire coinSprite.");

        var kps = Object.FindAnyObjectByType<KeepPlayerScore>(FindObjectsInactive.Include);
        Assert.IsNotNull(kps);
        var kso = new SerializedObject(kps);
        var scoreRect = kso.FindProperty("scoreTargetRect").objectReferenceValue as RectTransform;
        Assert.IsNotNull(scoreRect, "KeepPlayerScore.scoreTargetRect must be wired.");
        Assert.Greater(scoreRect.anchoredPosition.x, 0f, "KILOJOULE target must sit in the top-right HUD area.");
        Assert.IsNotNull(kso.FindProperty("coinSlotWorldTarget").objectReferenceValue, "KeepPlayerScore.coinSlotWorldTarget must be wired.");

        var gameLights = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude);
        Assert.LessOrEqual(gameLights.Length, 6, "Game Light2D budget exceeded.");
        foreach (var l in gameLights)
        {
            if (l.name == "LeftArmTipLight2D" || l.name == "RightArmTipLight2D")
            {
                Assert.GreaterOrEqual(l.intensity, 2.5f);
                Assert.LessOrEqual(l.intensity, 5.5f);
            }
        }

        // 3. MainMenu.unity: V16 Help panel, no DifficultyRow / EconomyExplainBar, Coins/Records draw order
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var menuCoinPool = Object.FindAnyObjectByType<CoinSlotInsertPool>(FindObjectsInactive.Include);
        Assert.IsNotNull(menuCoinPool, "MainMenu.unity must contain CoinSlotInsertPool.");
        var menuCanvasTr = GameObject.Find("Canvas").transform;
        var optTr = menuCanvasTr.Find("OptionsMenu");
        var shopTr = menuCanvasTr.Find("ShopPanel");
        var helpTr = menuCanvasTr.Find("ItemGuidePanel");
        Assert.IsNotNull(optTr, "Canvas/OptionsMenu missing.");
        Assert.IsNotNull(shopTr, "Canvas/ShopPanel missing.");
        Assert.IsNotNull(helpTr, "Canvas/ItemGuidePanel (HELP) missing.");
        Assert.Greater(optTr.GetSiblingIndex(), menuCoinPool.transform.GetSiblingIndex(), "OptionsMenu must draw ABOVE CoinSlotInsertPool.");
        Assert.Greater(shopTr.GetSiblingIndex(), menuCoinPool.transform.GetSiblingIndex(), "ShopPanel must draw ABOVE CoinSlotInsertPool.");
        Assert.IsNull(GameObject.Find("Canvas/MainMenu/DifficultyRow"), "V16: DifficultyRow must be removed from MainMenu.");
        Assert.IsNull(GameObject.Find("Canvas/MainMenu/EconomyExplainBar"), "V16: EconomyExplainBar must be removed from MainMenu.");
        Assert.IsNotNull(GameObject.Find("Canvas/MainMenu/HelpButton"), "V16: HelpButton must exist in MainMenu.");
        Assert.LessOrEqual(Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Exclude).Length, 5, "MainMenu Light2D budget exceeded.");

        // 4. UINeonButtonStyle PPU scaling & selected-state rim
        UINeonButtonStyle.ResetFocusState();
        var tGo = new GameObject("PpuTestBtn", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UINeonButtonStyle));
        try
        {
            var img = tGo.GetComponent<UnityEngine.UI.Image>();
            img.pixelsPerUnitMultiplier = 1.8f;
            var st = tGo.GetComponent<UINeonButtonStyle>();
            var sso = new SerializedObject(st);
            sso.FindProperty("neonRimSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/ui_neon_rim.png");
            sso.ApplyModifiedPropertiesWithoutUndo();
            st.SyncRimNow();
            Assert.AreEqual(1.8f, st.NeonRimImage.pixelsPerUnitMultiplier, 0.001f, "NeonRimImage PPU must mirror button PPU.");

            st.SetSelectedState(true);
            Assert.IsFalse(st.IsOutlineLitNow, "Selected state must keep IsOutlineLitNow false until hovered.");
            Assert.Greater(st.NeonRimImage.color.a, 0.5f, "Selected state must illuminate NeonRimImage cleanly.");
        }
        finally
        {
            UINeonButtonStyle.ResetFocusState();
            Object.DestroyImmediate(tGo);
        }

        // 5. OptionMenu active language segment uses SunsetMagenta (NOT LaserCobalt blue)
        string optCode = File.ReadAllText("Assets/Scripts/MenuManager/OptionMenu.cs");
        StringAssert.Contains("active ? SnackinatorTheme.SunsetMagenta", optCode, "OptionMenu active language segment must use SunsetMagenta.");
    }

    [Test]
    public void V16_MenuRecordsHelpSettings_VerticalArm_And_EndScreens_Configured()
    {
        // 1. MainMenu checks
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var guide = Object.FindAnyObjectByType<ItemGuidePanelUI>(FindObjectsInactive.Include);
        Assert.IsNotNull(guide, "HELP ItemGuidePanelUI missing.");
        Assert.AreEqual(5, guide.SnackRows.Length, "HELP must list all 5 snacks with KJ values.");
        Assert.AreEqual(6, guide.Rows.Length, "HELP must list all 6 Bonus & Malus items.");

        var shopUi = Object.FindAnyObjectByType<ShopAndMetaUI>(FindObjectsInactive.Include);
        var sSo = new SerializedObject(shopUi);
        Assert.AreEqual(3, sSo.FindProperty("tierCards").arraySize, "RECORDS must showcase 3 processor tiers.");

        var opt = Object.FindAnyObjectByType<OptionMenu>(FindObjectsInactive.Include);
        var oSo = new SerializedObject(opt);
        Assert.IsNotNull(oSo.FindProperty("m_modeSelectorRow").objectReferenceValue, "SETTINGS must wire conditional ModeSelectorRow.");

        var mrs = Object.FindAnyObjectByType<MenuRainSpawner>();
        var mrsSo = new SerializedObject(mrs);
        Assert.LessOrEqual(mrsSo.FindProperty("maxSnacks").intValue, 12, "MainMenu demo rain must be calmer.");

        // 2. Game scene checks
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var armGo = new GameObject("TestVerticalArm");
        try
        {
            var auto = armGo.AddComponent<AutomaticMovement>();
            auto.SetPhaseForTest(AutomaticMovement.ArmPhase.Rising);
            float startY = auto.BottomStartY + 1f;
            float upY = auto.SimulateVerticalStepForTest(startY, 1f, 0.2f);
            Assert.Greater(upY, startY, "Upward input must raise the arm.");
            float downAttemptY = auto.SimulateVerticalStepForTest(upY, -1f, 0.2f);
            Assert.AreEqual(upY, downAttemptY, 0.001f, "Downward input must NOT lower the arm manually.");
            float dragDownY = auto.SimulateDragStepForTest(upY, upY - 4f, 0.2f);
            Assert.AreEqual(upY, dragDownY, 0.001f, "Dragging downward must NOT lower the arm manually.");

            auto.SimulateVerticalStepForTest(auto.TopEndY - 0.02f, 1f, 0.2f);
            Assert.AreEqual(AutomaticMovement.ArmPhase.TopPause, auto.CurrentPhase, "Reaching top must enter TopPause before automatic descent.");
        }
        finally
        {
            Object.DestroyImmediate(armGo);
        }

        // 3. Win & Loose scene checks
        foreach (var endPath in new[] { "Assets/Scenes/Win.unity", "Assets/Scenes/Loose.unity" })
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(endPath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<EndScreenMoodAndCoinAnimator>(FindObjectsInactive.Include), $"{endPath} missing EndScreenMoodAndCoinAnimator.");
            Assert.IsNotNull(GameObject.Find("Canvas/MainMenu/ShopButton"), $"{endPath} missing ShopButton.");
            Assert.IsNotNull(GameObject.Find("Canvas/MainMenu/EndVendingMachine"), $"{endPath} missing EndVendingMachine.");
            Assert.IsNotNull(GameObject.Find("Canvas/MainMenu/EndRobotHero"), $"{endPath} missing EndRobotHero.");
        }
    }
}
