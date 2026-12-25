using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class LocalizationAndAudioTests
{
    private GameLanguage savedLang;
    private float savedMaster, savedMusic, savedSfx;
    private bool savedMute;

    [SetUp]
    public void SetUp()
    {
        savedLang = LocalizationManager.CurrentLanguage;
        savedMaster = AudioSettingsManager.MasterVolume;
        savedMusic = AudioSettingsManager.MusicVolume;
        savedSfx = AudioSettingsManager.EffectsVolume;
        savedMute = AudioSettingsManager.IsMuted;
    }

    [TearDown]
    public void TearDown()
    {
        LocalizationManager.SetLanguage(savedLang);
        AudioSettingsManager.SetMasterVolume(savedMaster);
        AudioSettingsManager.SetMusicVolume(savedMusic);
        AudioSettingsManager.SetEffectsVolume(savedSfx);
        AudioSettingsManager.SetMuted(savedMute);
    }

    [Test]
    public void Localization_DefaultsToEnglishAndSwitchesToGerman()
    {
        PlayerPrefs.DeleteKey(LocalizationManager.LanguagePrefKey);
        LocalizationManager.Load();
        Assert.AreEqual(GameLanguage.English, LocalizationManager.CurrentLanguage);
        Assert.AreEqual("START", LocalizationManager.Get("btn_start"));
        Assert.AreEqual("SETTINGS", LocalizationManager.Get("btn_settings"));

        bool fired = false;
        void Listener(GameLanguage lang) => fired = lang == GameLanguage.German;
        LocalizationManager.OnLanguageChanged += Listener;
        try
        {
            LocalizationManager.SetLanguage(GameLanguage.German);
            Assert.IsTrue(fired);
            Assert.AreEqual("STARTEN", LocalizationManager.Get("btn_start"));
            Assert.AreEqual("EINSTELLUNGEN", LocalizationManager.Get("btn_settings"));
        }
        finally
        {
            LocalizationManager.OnLanguageChanged -= Listener;
        }
    }

    [Test]
    public void AudioSettings_PersistAndConvertLinearToDb()
    {
        AudioSettingsManager.SetMasterVolume(0.5f);
        AudioSettingsManager.SetMusicVolume(0.25f);
        AudioSettingsManager.SetEffectsVolume(0.9f);
        AudioSettingsManager.SetMuted(true);

        Assert.AreEqual(0.5f, AudioSettingsManager.MasterVolume, 0.001f);
        Assert.AreEqual(0.25f, AudioSettingsManager.MusicVolume, 0.001f);
        Assert.AreEqual(0.9f, AudioSettingsManager.EffectsVolume, 0.001f);
        Assert.IsTrue(AudioSettingsManager.IsMuted);

        Assert.AreEqual(-80f, AudioSettingsManager.LinearToDb(0.0001f), 0.1f);
        Assert.AreEqual(0f, AudioSettingsManager.LinearToDb(1f), 0.1f);
        Assert.Less(AudioSettingsManager.LinearToDb(0.5f), 0f);
    }

    [Test]
    public void MalusConfigs_ExistAndAreClassifiedCorrectly()
    {
        var shrink = AssetDatabase.LoadAssetAtPath<SnackConfig>("Assets/Data/Snacks/ShrinkMalusConfig.asset");
        var skew = AssetDatabase.LoadAssetAtPath<SnackConfig>("Assets/Data/Snacks/SkewMalusConfig.asset");

        Assert.IsNotNull(shrink, "ShrinkMalusConfig.asset missing");
        Assert.IsNotNull(skew, "SkewMalusConfig.asset missing");
        Assert.AreEqual(SnackItemType.ShrinkTrayMalus, shrink.itemType);
        Assert.AreEqual(SnackItemType.SkewTrayMalus, skew.itemType);
        Assert.IsTrue(shrink.IsMalusItem);
        Assert.IsTrue(skew.IsMalusItem);
        Assert.IsTrue(shrink.IsNegativeItem);
        Assert.IsTrue(skew.IsNegativeItem);
        Assert.IsNotNull(shrink.prefab);
        Assert.IsNotNull(skew.prefab);
    }

    [Test]
    public void SnackConfigs_SnapToCalibratedShelvesAndMalusHaveZeroScorePenalty()
    {
        float[] expectedShelves = { 13.55f, 8.55f, 3.45f, -1.60f, -6.70f };
        string[] guids = AssetDatabase.FindAssets("t:SnackConfig", new[] { "Assets/Data/Snacks" });
        Assert.AreEqual(10, guids.Length);

        foreach (string guid in guids)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<SnackConfig>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(cfg);
            Assert.LessOrEqual(cfg.hoverDelay, 0.05f, $"{cfg.snackId} hoverDelay too high");

            bool matched = false;
            foreach (float sy in expectedShelves)
            {
                if (Mathf.Abs(cfg.spawnY - sy) < 0.05f) matched = true;
            }
            Assert.IsTrue(matched, $"{cfg.snackId} spawnY {cfg.spawnY} not on a calibrated shelf");

            if (cfg.IsMalusItem)
            {
                Assert.AreEqual(0f, cfg.points, $"{cfg.snackId} should show clear non-numeric malus feedback");
            }
        }
    }

    [Test]
    public void ClarityAndMalusKeys_ExistInEnglishAndGerman()
    {
        string[] keys = { "flt_hazard_fmt", "flt_shrink_2l", "flt_skew_2l", "hud_run_coins", "info_coins_vs_score", "shop_coins_hint", "sum_breakdown_fmt" };
        foreach (GameLanguage lang in new[] { GameLanguage.English, GameLanguage.German })
        {
            LocalizationManager.SetLanguage(lang);
            foreach (string k in keys)
            {
                string val = LocalizationManager.Get(k);
                Assert.AreNotEqual(k, val, $"Missing {lang} localization for {k}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(val));
            }
        }
    }
}
