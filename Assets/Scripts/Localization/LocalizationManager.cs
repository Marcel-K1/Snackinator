using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameLanguage
{
    English = 0,
    German = 1
}

public static class LocalizationManager
{
    public const string LanguagePrefKey = "Snackinator_Language";

    public static event Action<GameLanguage> OnLanguageChanged;

    private static bool loaded;
    private static GameLanguage currentLanguage = GameLanguage.English;

    private static readonly Dictionary<string, (string en, string de)> Table = new Dictionary<string, (string, string)>
    {
        // Main Menu & Navigation
        { "btn_start",        ("START", "STARTEN") },
        { "btn_tutorial",     ("TUTORIAL", "TUTORIAL") },
        { "btn_shop",         ("SHOP", "SHOP") },
        { "btn_records",      ("RECORDS", "REKORDE") },
        { "btn_settings",     ("SETTINGS", "EINSTELLUNGEN") },
        { "btn_help",         ("HELP", "HILFE") },
        { "btn_quit",         ("QUIT", "BEENDEN") },
        { "btn_back",         ("BACK", "ZURÜCK") },
        { "btn_continue",     ("CONTINUE", "WEITER") },
        { "btn_main_menu",    ("MAIN MENU", "HAUPTMENÜ") },
        { "btn_play_again",   ("PLAY AGAIN", "ERNEUT SPIELEN") },
        { "btn_save",         ("SAVE", "SPEICHERN") },
        { "lbl_record_fmt",   ("BEST: {0} KJ", "BEST: {0} KJ") },
        { "lbl_menu_kj_fmt",  ("KILOJOULE: {0}", "KILOJOULE: {0}") },
        { "lbl_coins_fmt",    ("COINS: {0}", "COINS: {0}") },
        { "lbl_lang_btn",     ("LANGUAGE: ENGLISH", "SPRACHE: DEUTSCH") },
        { "lbl_lang_short",   ("EN", "DE") },

        // Settings / Audio
        { "title_settings",   ("SETTINGS", "EINSTELLUNGEN") },
        { "lbl_master",       ("MASTER", "GESAMT") },
        { "lbl_music",        ("MUSIC", "MUSIK") },
        { "lbl_sfx",          ("SFX", "EFFEKTE") },
        { "lbl_mute",         ("MUTE ALL", "STUMM") },
        { "lbl_mute_short",   ("MUTE", "STUMM") },
        { "lbl_language",     ("LANGUAGE", "SPRACHE") },
        { "lbl_mode",         ("DIFFICULTY", "MODUS") },
        { "lbl_items_sub",    ("6 POWER-UPS & HAZARDS", "6 POWER-UPS & GEFAHREN") },
        { "lbl_controls",     ("CONTROLS: DRAG / WASD (UP ONLY, AUTO-RETURN)", "STEUERUNG: ZIEHEN / WASD (NUR HOCH, AUTO-RÜCKKEHR)") },

        // Difficulty & Tiers
        { "diff_lock_fmt",    ("{0}\n[AT {1} KJ]", "{0}\n[AB {1} KJ]") },
        { "tier_easy",        ("EASY", "LEICHT") },
        { "tier_medium",      ("MEDIUM", "MITTEL") },
        { "tier_hard",        ("HARD", "SCHWER") },
        { "tier_unlocked",    ("UNLOCKED", "FREI") },
        { "tier_active",      ("ACTIVE", "AKTIV") },
        { "tier_locked_fmt",  ("AT {0} KJ", "AB {0} KJ") },
        { "tier_hint_settings", ("Switch unlocked mode anytime in SETTINGS", "Modus jederzeit in EINSTELLUNGEN wählbar") },
        { "hdr_tiers",        ("PROCESSOR TIERS (BY BEST KJ)", "PROZESSOR-STUFEN (NACH BEST KJ)") },

        // Shop
        { "title_shop",       ("SHOP & UPGRADES", "SHOP & UPGRADES") },
        { "hdr_upgrades",     ("UPGRADES", "UPGRADES") },
        { "hdr_skins",        ("ROBOT & TRAY SKINS", "ROBOTER- & GREIFER-SKINS") },
        { "hdr_themes",       ("MACHINE THEMES", "AUTOMATEN-THEMES") },
        { "lbl_active",       ("[ACTIVE]", "[AKTIV]") },
        { "lbl_select",       ("[EQUIP]", "[WAHL]") },
        { "lbl_max",          ("MAX", "MAX") },
        { "shop_mission_fmt", ("MISSION: {0} (+{1} C)", "MISSION: {0} (+{1} C)") },
        { "upg_plate_max",    ("TRAY WIDTH LV.{0} (MAX)", "GREIFER-BREITE LV.{0} (MAX)") },
        { "upg_plate_cost",   ("TRAY WIDTH LV.{0} (+8%) — {1} C", "GREIFER-BREITE LV.{0} (+8%) — {1} C") },
        { "upg_magnet_max",   ("MAGNET TIME LV.{0} (MAX)", "MAGNET-DAUER LV.{0} (MAX)") },
        { "upg_magnet_cost",  ("MAGNET TIME LV.{0} (+1.5s) — {1} C", "MAGNET-DAUER LV.{0} (+1.5s) — {1} C") },
        { "upg_bonus_max",    ("BONUS CHANCE LV.{0} (MAX)", "BONUS-CHANCE LV.{0} (MAX)") },
        { "upg_bonus_cost",   ("BONUS CHANCE LV.{0} (+12%) — {1} C", "BONUS-CHANCE LV.{0} (+12%) — {1} C") },

        // Records / Missions / Achievements
        { "title_records",    ("RECORDS & BADGES", "REKORDE & ERFOLGE") },
        { "tab_leaderboard",  ("TOP 5", "BESTENLISTE") },
        { "tab_missions",     ("MISSIONS", "AUFGABEN") },
        { "tab_achievements", ("BADGES", "ERFOLGE") },
        { "lb_empty",         ("No scores saved yet.\nPlay a round and enter your name!", "Noch keine Einträge gespeichert.\nSpiele eine Runde und trage deinen Namen ein!") },
        { "lb_stats_fmt",     ("RUNS: {0}  |  SNACKS: {1}  |  BADGES: {2}/{3}", "RUNS: {0}  |  SNACKS: {1}  |  ERFOLGE: {2}/{3}") },
        { "lbl_pts_short",    ("KJ", "KJ") },
        { "hdr_run_mission",  ("RUN MISSION (+{0} C)", "RUN-MISSION (+{0} C)") },
        { "hdr_daily",        ("DAILY CHALLENGES", "TAGES-AUFGABEN") },

        // Rotating Missions
        { "mis_0", ("Catch 20 snacks in one run", "Fange 20 Snacks in einem Run") },
        { "mis_1", ("Reach an 8x combo", "Erreiche eine 8x Combo") },
        { "mis_2", ("Score 250 points in one run", "Erziele 250 Punkte in einem Run") },
        { "mis_3", ("Collect 1 power-up", "Sammle 1 Power-Up ein") },
        { "mis_4", ("Catch 15 snacks with no hazard", "Fange 15 Snacks ohne Gefahr") },

        // Daily Missions
        { "d_snacks_run15",   ("Catch 15 snacks in one run", "Fange 15 Snacks in einer Runde") },
        { "d_combo_5",        ("Reach a 5x combo", "Erreiche eine 5er-Combo") },
        { "d_powerups_2",     ("Collect 2 bonus items today", "Sammle 2 Bonus-Items heute") },
        { "d_score_200",      ("Score 200 points in one run", "Erziele 200 Punkte in einer Runde") },
        { "d_runs_2",         ("Play 2 runs today", "Spiele 2 Runden heute") },
        { "d_snacks_total40", ("Catch 40 snacks today", "Fange 40 Snacks heute") },

        // Achievements
        { "ach_first_run_t",   ("FIRST COIN", "ERSTER EINWURF") },
        { "ach_first_run_d",   ("Play your first run", "Spiele deine erste Runde") },
        { "ach_snack_50_t",    ("SNACK COLLECTOR", "SNACK-SAMMLER") },
        { "ach_snack_50_d",    ("Catch 50 snacks total", "Fange 50 Snacks gesamt") },
        { "ach_combo_5_t",     ("COMBO STARTER", "KOMBO-STARTER") },
        { "ach_combo_5_d",     ("Reach a 5x combo", "Erreiche eine 5er-Combo") },
        { "ach_combo_12_t",    ("COMBO MASTER", "KOMBO-MEISTER") },
        { "ach_combo_12_d",    ("Reach a 12x combo", "Erreiche eine 12er-Combo") },
        { "ach_fever_first_t", ("OVERDRIVE", "OVERDRIVE") },
        { "ach_fever_first_d", ("Trigger Fever Mode", "Aktiviere den Fever-Modus") },
        { "ach_score_250_t",   ("TURBO PILOT", "TURBO-PILOT") },
        { "ach_score_250_d",   ("250 KJ (unlocks Intel Pentium)", "250 KJ (Intel Pentium frei)") },
        { "ach_score_550_t",   ("CHAOS LEGEND", "CHAOS-LEGENDE") },
        { "ach_score_550_d",   ("550 KJ (unlocks Quantum Dot)", "550 KJ (Quantum Dot frei)") },
        { "ach_shop_first_t",  ("UPGRADE PRO", "UPGRADE-PROFI") },
        { "ach_shop_first_d",  ("Buy 1 upgrade, skin or theme", "Kaufe 1 Upgrade, Skin oder Theme") },

        // Game HUD
        { "hud_score",        ("KILOJOULE:", "KILOJOULE:") },
        { "hud_best",         ("BEST:", "BEST:") },
        { "hud_time",         ("TIME", "ZEIT") },
        { "hud_coins",        ("COINS", "COINS") },
        { "hud_run_coins",    ("RUN COINS", "RUN-COINS") },
        { "hud_ready",        ("READY", "BEREIT") },
        { "hud_pause",        ("PAUSE", "PAUSE") },
        { "hud_overdrive_fmt",("OVERDRIVE x{0} ({1}s)", "OVERDRIVE x{0} ({1}s)") },
        { "hud_magnet_fmt",   ("MAGNET ({0}s)", "MAGNET AKTIV ({0}s)") },
        { "hud_return_catch_fmt", ("RETURN CATCH ({0}s)", "RUECKWEG-FANG ({0}s)") },
        { "hud_shrink_fmt",   ("MINI TRAY ({0}s)", "KLEINER KORB ({0}s)") },
        { "hud_skew_fmt",     ("TILTED TRAY ({0}s)", "SCHIEFER KORB ({0}s)") },
        { "hud_combo_fmt",    ("COMBO {0}  •  x{1}", "COMBO {0}  •  x{1}") },
        { "combo_hint_idle",  ("CATCH 3 SNACKS FOR x2 KJ COMBO!", "3 SNACKS FANGEN FÜR x2 KJ COMBO!") },
        { "combo_hint_next_fmt", ("NEXT: {0} MORE -> x{1} KJ", "NOCH {0} -> x{1} KJ") },
        { "combo_hint_fever_fmt", ("NEXT: {0} MORE -> FEVER x2!", "NOCH {0} -> FEVER x2!") },
        { "combo_hint_max",   ("MAX COMBO! KEEP CATCHING!", "MAX COMBO! WEITER FANGEN!") },
        { "hud_tut_banner",   ("DRAG TO CATCH  •  SCORE = RECORD  •  COINS = SHOP", "ZIEHE ZUM FANGEN  •  PUNKTE = REKORD  •  COINS = SHOP") },
        { "info_coins_vs_score", ("BEST = UNLOCKS MODES  •  COINS = SCORE + COMBO -> SHOP", "REKORD = SCHALTET MODI FREI  •  COINS = PUNKTE + COMBO -> SHOP") },
        { "mini_modes",       ("MODES", "MODI") },
        { "mini_shop",        ("SHOP", "SHOP") },
        { "demo_score_fmt",   ("DEMO: {0}", "DEMO: {0}") },
        { "demo_coins_fmt",   ("DEMO: {0}", "DEMO: {0}") },
        { "shop_coins_hint",  ("EARN COINS EVERY RUN FROM SCORE, COMBOS & MISSIONS", "VERDIENE COINS PRO RUN DURCH PUNKTE, COMBOS & MISSIONEN") },

        // Mock 80s Retro Ad Billboards (Local fake ads — no Ad SDK)
        { "ad_top_0",         ("TURBO COLA '86  *  ZERO GRAVITY FIZZ!", "TURBO COLA '86  *  EXTRA SPRUDEL POWER!") },
        { "ad_top_1",         ("CHOMP-O-MATIC CHIPS  *  MEGA CRUNCH!", "CHOMP-O-MATIC CHIPS  *  MEGA KNUSPRIG!") },
        { "ad_top_2",         ("HYPER NUTS  *  FUEL FOR FAST ROBOTS!", "HYPER NUTS  *  POWER FUER SCHNELLE ROBOS!") },
        { "ad_top_3",         ("SNACKINATOR PRO  *  100% MORE NEON!", "SNACKINATOR PRO  *  100% MEHR NEON!") },
        { "ad_bot_0",         ("FAKE AD * INSERT COIN FOR PURE 80s VIBES * NO REAL ADS", "FAKE-WERBUNG * COIN EINWERFEN FUER 80s-VIBES * KEINE ECHTEN ADS") },
        { "ad_bot_1",         ("MOCK SPONSOR: NEON CANDY LABS  *  CATCH THEM ALL!", "MOCK-SPONSOR: NEON CANDY LABS  *  FANG SIE ALLE!") },
        { "ad_bot_2",         ("ARCADE SPECIAL * HIGHSCORE UNLOCKS TURBO & CHAOS MODES", "ARCADE-SPEZIAL * REKORDE SCHALTEN TURBO & CHAOS FREI") },

        // Floating Texts
        { "flt_magnet",       ("MAGNET!", "MAGNET!") },
        { "flt_return_catch", ("RETURN CATCH!", "RUECKWEG-FANG!") },
        { "flt_time",         ("+5s!", "+5s!") },
        { "flt_fever",        ("FEVER x2!", "FEVER x2!") },
        { "flt_shrink",       ("MINI TRAY!", "KLEINER KORB!") },
        { "flt_skew",         ("TILTED!", "SCHIEF!") },
        { "flt_hazard_fmt",   ("{0} KJ\n-3s  COMBO RESET", "{0} KJ\n-3s  COMBO RESET") },
        { "flt_shrink_2l",    ("TRAY SIZE -\nMINI TRAY (6s)", "KORB-GRÖSSE -\nKLEINER KORB (6s)") },
        { "flt_skew_2l",      ("TRAY TILT!\nCROOKED (4.5s)", "KORB SCHIEF!\nDRIFT (4.5s)") },
        { "flt_wake",         ("CATCH!", "FANG!") },

        // Tutorial Popups
        { "tut_magnet_t", ("SNACK MAGNET", "SNACK-MAGNET") },
        { "tut_magnet_b", ("Pulls all nearby snacks right onto your tray for a short time!", "Zieht für kurze Zeit alle nahen Snacks direkt auf dein Tablett!") },
        { "tut_time_t",   ("TIME BONUS (+5s)", "ZEIT-BONUS (+5s)") },
        { "tut_time_b",   ("Gives you +5 extra seconds and +25 bonus points!", "Schenkt dir +5 Sekunden Extra-Zeit und +25 Bonuspunkte!") },
        { "tut_hazard_t", ("WATCH OUT: TOXIC CAN!", "ACHTUNG: GAMMELDOSE!") },
        { "tut_hazard_b", ("Dodge glowing red cans! They break your combo and cost -3s & -15 points.", "Weiche rot glühenden Dosen aus! Sie brechen deine Combo und kosten -3s & -15 Punkte.") },
        { "tut_fever_t",  ("OVERDRIVE (x2)!", "OVERDRIVE (x2)!") },
        { "tut_fever_b",  ("Doubles all snack points on top of your combo multiplier!", "Verdoppelt für kurze Zeit alle Snack-Punkte zusätzlich zum Combo-Multiplikator!") },
        { "tut_shrink_t", ("MALUS: MINI TRAY!", "MALUS: KLEINER KORB!") },
        { "tut_shrink_b", ("Avoid the clamp icon! It shrinks your catcher tray width temporarily.", "Meide das Klammer-Item! Es verkürzt deinen Greifer/Korb vorübergehend.") },
        { "tut_skew_t",   ("MALUS: TILTED TRAY!", "MALUS: SCHIEFER KORB!") },
        { "tut_skew_b",   ("Avoid the tilt icon! It tilts your tray slightly with a gentle sideways pull for 4.5s.", "Meide das Kipp-Item! Es neigt deinen Korb leicht und erzeugt 4,5s lang einen sanften Zug zur Seite.") },
        { "tut_return_t", ("BONUS: RETURN CATCH!", "BONUS: RUECKWEG-FANG!") },
        { "tut_return_b", ("Keeps your arm active on the way back down so you can catch snacks in both directions!", "Haelt deinen Greifarm auch auf dem Rueckweg aktiv, sodass du in beide Richtungen fangen kannst!") },
        { "tut_default_t",("SPECIAL ITEM", "SPEZIAL-ITEM") },
        { "tut_default_b",("Special item collected!", "Spezial-Item eingesammelt!") },

        // HELP: Snack KJ & Bonus/Malus Item Guide (EN + DE)
        { "btn_items_guide",   ("ITEMS: BONUS & MALUS", "ITEMS: BONUS & MALUS") },
        { "title_items_guide", ("HELP: SNACKS & ITEMS", "HILFE: SNACKS & ITEMS") },
        { "title_help",        ("HELP: SNACKS & ITEMS", "HILFE: SNACKS & ITEMS") },
        { "hdr_help_snacks",   ("SNACK ENERGY VALUES (KILOJOULE)", "SNACK-ENERGIEWERTE (KILOJOULE)") },
        { "hdr_help_items",    ("BONUS & MALUS ITEMS", "BONUS- & MALUS-ITEMS") },
        { "snack_soda",        ("Blue Soda", "Blue Soda") },
        { "snack_chocolate",   ("Chocolate", "Schokolade") },
        { "snack_chips",       ("Chips", "Chips") },
        { "snack_nuts",        ("Nuts", "Nüsse") },
        { "snack_candy",       ("Candy", "Bonbon") },
        { "tag_bonus",         ("BONUS", "BONUS") },
        { "tag_malus",         ("MALUS", "MALUS") },
        { "guide_magnet_d",    ("Pulls nearby snacks onto your tray (6s + upgrades).", "Zieht nahe Snacks direkt auf den Korb (6s + Upgrades).") },
        { "guide_time_d",      ("Adds +5s round time and +25 KJ bonus.", "Schenkt +5s Rundenzeit und +25 KJ Bonus.") },
        { "guide_return_d",    ("Arm stays active on the return trip down (8s).", "Greifarm fängt auch auf dem Rückweg nach unten (8s).") },
        { "guide_hazard_d",    ("Toxic can: -15 KJ, -3s time & combo reset.", "Gammeldose: -15 KJ, -3s Zeit & Combo-Reset.") },
        { "guide_shrink_d",    ("Shrinks tray width to 56% temporarily (6.5s).", "Verkleinert die Korb-Breite auf 56% (6,5s).") },
        { "guide_skew_d",      ("Tilts tray 11.5°, 86% width & gentle drift (4.5s).", "Neigt Korb um 11,5° (86% Breite) + sanfter Zug (4,5s).") },

        // End Screens (Win / Loose)
        { "win_title",        ("NEW HIGHSCORE!", "NEUER REKORD!") },
        { "loose_title",      ("SO CLOSE!", "KNAPP DANEBEN!") },
        { "end_score_fmt",    ("<color=#3A7BFF>KILOJOULE: {0} KJ</color>   |   <color=#FFB000>BEST: {1} KJ</color>", "<color=#3A7BFF>KILOJOULE: {0} KJ</color>   |   <color=#FFB000>BEST: {1} KJ</color>") },
        { "end_record_fmt",   ("<color=#FFB000>NEW BEST: {0} KJ</color>", "<color=#FFB000>NEUER BEST: {0} KJ</color>") },
        { "sum_win_coins_fmt", ("+{0} COINS -> SHOP  |  Best Combo: {1}", "+{0} COINS -> SHOP  |  Best-Combo: {1}") },
        { "sum_lose_coins_fmt", ("-{0} COINS -> MACHINE (Balance: {1} C)", "-{0} COINS -> AUTOMAT (Konto: {1} C)") },
        { "end_saved",        ("SAVED TO TOP 5!", "IN BESTENLISTE GESPEICHERT!") },
        { "end_saved_short",  ("SAVED!", "GESPEICHERT!") },
        { "end_enter_name",   ("Enter your name for the local Top 5!", "Trage deinen Namen für die lokale Bestenliste ein!") },
        { "end_name_ph",      ("YOUR NAME...", "DEIN NAME...") },
        { "end_win_body",     ("Congratulations! You are the new Snackinator!", "Glückwunsch! Du bist der neue Snackinator!") },
        { "end_loose_body",   ("No new record this time. Try again!", "Dieses Mal kein neuer Rekord. Noch eine Runde!") },
        { "sum_base_fmt",     ("+{0} Coins  |  Best Combo: {1}", "+{0} Coins  |  Best-Combo: {1}") },
        { "sum_breakdown_fmt",("+{0} COINS (SHOP)  [{1} SCORE + {2} COMBO]", "+{0} COINS (SHOP)  [{1} PUNKTE + {2} COMBO]") },
        { "sum_mission_fmt",  ("Mission +{0} C", "Mission +{0} C") },
        { "sum_daily_fmt",    ("Daily +{0} C", "Tagesziel +{0} C") },
        { "sum_badge_fmt",    ("Badge +{0} C", "Erfolg +{0} C") },
        { "sum_unlocked_fmt", ("UNLOCKED: {0}!", "FREIGESCHALTET: {0}!") },
    };

    public static GameLanguage CurrentLanguage
    {
        get
        {
            if (!loaded)
            {
                Load();
            }
            return currentLanguage;
        }
    }

    public static void Load()
    {
        loaded = true;
        int saved = PlayerPrefs.GetInt(LanguagePrefKey, (int)GameLanguage.English);
        currentLanguage = saved == (int)GameLanguage.German ? GameLanguage.German : GameLanguage.English;
    }

    public static void SetLanguage(GameLanguage lang)
    {
        loaded = true;
        if (currentLanguage == lang && PlayerPrefs.GetInt(LanguagePrefKey, -1) == (int)lang)
        {
            return;
        }
        currentLanguage = lang;
        PlayerPrefs.SetInt(LanguagePrefKey, (int)lang);
        PlayerPrefs.Save();
        OnLanguageChanged?.Invoke(currentLanguage);
    }

    public static void ToggleLanguage()
    {
        SetLanguage(CurrentLanguage == GameLanguage.English ? GameLanguage.German : GameLanguage.English);
    }

    public static string Get(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }
        if (Table.TryGetValue(key, out var pair))
        {
            return CurrentLanguage == GameLanguage.German ? pair.de : pair.en;
        }
        return key;
    }

    public static string Format(string key, params object[] args)
    {
        string template = Get(key);
        try
        {
            return string.Format(template, args);
        }
        catch
        {
            return template;
        }
    }
}
