# Unity AI Subscription – Asset Prompts & Integrations-Guide („Snackinator“)

> **Status:** Alle unten beschriebenen Original-PNG-Sprites (`mascot_menu_bg`, `mascot_win`, `mascot_lose`, `vendingmachine_neon`, `arm_rail`, `catcher_tray`, `plate_dispenser`, `hazard_toxic_can`, `powerup_magnet`, `powerup_clock`) und alle WAV-Soundtracks/SFX (`Assets/Audio/AI/*.wav`) wurden bereits generiert, eingebunden und alle alten `.jpg`/`.mp3`/Terminator-Dateien entfernt. Dieser Guide dient weiterhin als Referenz, falls du einzelne Assets später über deine **Unity AI Subscription** neu variieren möchtest.

Dieser Guide bündelt alle empfohlenen **Unity AI Image Generator**- und **Unity AI Audio Generator**-Prompts, um alle urheberrechtlich kritischen Platzhalter (`ArnoldSchwarzenegger_*.jpg`, `terminator_sprite.png`, `I Want Candy.mp3`, `Terminator Theme bearbeitet.mp3`) sowie den einfachen Roboter-Arm und das Catcher-Rechteck durch einen **eigenständigen, konsistenten Mobile-Arcade-Look** zu ersetzen.

---

## 1. Stil-Richtlinie (einheitlich für alle Prompts)
- **Look:** Crisp 2D cartoon-arcade vector art, bold dark outlines, vibrant neon synthwave palette (deep navy `#0B1021`, electric cyan `#2EEBFF`, arcade gold `#FFD43B`, neon magenta `#FF5CD9`), clean mobile readability at small sizes.
- **Kein IP-/Markenrisiko:** Originales Retro-Roboter-/Cyborg-Maskottchen (keine realen Schauspieler, keine geschützten Filmnamen oder Logos).

---

## 2. Unity AI Image Generator Prompts

### A) Maskottchen (Ersatz für `terminator_sprite.png` & `ArnoldSchwarzenegger_*.jpg`)
| Asset | Zielpfad | Format / Import | Prompt |
|---|---|---|---|
| **MainMenu Key Art** | `Assets/Sprites/mascot_menu_bg.png` | `1080×1920`, Portrait, Max Size `1024`, ASTC `6x6` | *Original cute-tough retro snack-bot mascot standing in a vibrant neon cyberpunk alley at night, glowing cyan visor eye, holding a golden snack tray instead of a weapon, stylized 2D mobile game illustration, bold outlines, vertical 9:16 composition, space at top for logo and bottom for buttons, no text* |
| **Win-Screen (Happy)** | `Assets/Sprites/mascot_win.png` | `1024×1024`, Sprite Single, Transparent | *Cheerful retro chrome snack-bot mascot celebrating with confetti and floating candy, thumbs up, glowing golden visor, 2D arcade game vector illustration, bold outlines, clean background* |
| **Lose-Screen (Sad)** | `Assets/Sprites/mascot_lose.png` | `1024×1024`, Sprite Single, Transparent | *Comical disappointed retro snack-bot mascot looking at an empty snack tray, glowing blue droopy visor eyes, slight steam puff, 2D arcade game vector illustration, bold outlines, clean background* |

### B) Spielfeld-Elemente (`Game.unity`)
| Asset | Zielpfad | Format / Import | Prompt |
|---|---|---|---|
| **Automaten-Hintergrund** | `Assets/Sprites/vendingmachine_neon.png` | `1080×1920`, Portrait, Max Size `2048` | *Front view of a sleek retro-futuristic blue-navy arcade vending machine, large clear dark glass window occupying the left 75% for falling snacks, subtle neon cyan and magenta edge accents, clean flat 2D mobile game background, vertical 9:16, no text, no logos* |
| **Aufzugs-Arm (Rail)** | `Assets/Sprites/arm_rail.png` | `1024×128`, 9-Slice | *Horizontal metallic red-and-chrome mechanical vending machine elevator rail bar, subtle LED strips, 2D mobile arcade game sprite, transparent background, clean side-on view* |
| **Fangteller (Player)** | `Assets/Sprites/catcher_tray.png` | `512×256`, Sprite Single, Transparent | *Glossy golden-white arcade snack catcher tray / futuristic hover basket, top-open rim, subtle glow underneath, 2D mobile game sprite, bold dark outline, transparent background* |

### C) Neue Item-Sprites (Ersatz für getönte Platzhalter in `Assets/Prefabs/`)
| Prefab / Config | Zielpfad | Prompt |
|---|---|---|
| **Hazard (`HazardSnack.prefab`)** | `Assets/Sprites/hazard_toxic_can.png` (`512×512`) | *Bubbling toxic green-purple spoiled soda can with skull-free cartoon stink fumes and hazard stripes, clearly dangerous 2D mobile arcade game icon, bold outline, transparent background* |
| **Magnet (`MagnetPowerUp.prefab`)** | `Assets/Sprites/powerup_magnet.png` (`512×512`) | *Glowing electric cyan horseshoe magnet power-up icon with lightning sparks, glossy 2D mobile arcade game sprite, bold dark outline, transparent background* |
| **Zeit-Bonus (`TimeBonusPowerUp.prefab`)** | `Assets/Sprites/powerup_clock.png` (`512×512`) | *Shiny golden retro arcade stopwatch power-up icon with glowing cyan rim and speed lines, 2D mobile game sprite, bold dark outline, transparent background* |

---

## 3. Unity AI Audio Generator Prompts (Ersatz für geschützte MP3s)

Lege alle generierten Clips in `Assets/Audio/AI/` ab:
- **BGM:** Import als *Streaming*, Vorbis `70%` Qualität.
- **SFX:** Import als *Decompress On Load*, PCM/ADPCM, kurz (`< 0.8s`).

| Slot / Einsatz | Zielpfad | Prompt |
|---|---|---|
| **Menu BGM** *(ersetzt `Terminator Theme bearbeitet.mp3`)* | `Assets/Audio/AI/bgm_menu_loop.wav` | *Seamless looping upbeat retro synthwave menu music, 108 BPM, playful sci-fi bassline, bright arcade arpeggios, energetic yet relaxed, no vocals, 30 seconds* |
| **Game BGM** *(ersetzt `I Want Candy.mp3`)* | `Assets/Audio/AI/bgm_game_loop.wav` | *Seamless looping fast playful arcade chiptune-synthwave gameplay music, 132 BPM, bouncy bass, crisp drums, joyful high-energy vending machine game vibe, no vocals, 45 seconds* |
| **Catch SFX** (`ArcadeAudioFeedback.catchClip`) | `Assets/Audio/AI/sfx_catch.wav` | *Short snappy satisfying cartoon pop-crunch pickup sound effect for catching a snack in a mobile arcade game, bright, crisp, 0.25 seconds* |
| **Hazard SFX** (`ArcadeAudioFeedback.hazardClip`) | `Assets/Audio/AI/sfx_hazard.wav` | *Short comical descending electric buzzer zap sound for hitting a spoiled hazard item, mobile arcade game SFX, 0.3 seconds* |
| **Power-Up SFX** (`ArcadeAudioFeedback.powerUpClip`) | `Assets/Audio/AI/sfx_powerup.wav` | *Bright ascending crystalline synth chime arpeggio for collecting a power-up magnet or extra time in a mobile game, 0.4 seconds* |
| **Fever SFX** (`ArcadeAudioFeedback.feverClip`) | `Assets/Audio/AI/sfx_fever.wav` | *Exciting short arcade power chord fanfare with sparkle riser announcing Fever x2 mode, 0.6 seconds* |
| **UI Click SFX** | `Assets/Audio/AI/sfx_ui_click.wav` | *Clean tactile soft futuristic button click tap for mobile game menu UI, 0.08 seconds* |

---

## 4. Einbindung im Projekt (Checkliste)
1. **Menu- & End-Screens:** Neue `mascot_menu_bg.png` / `mascot_win.png` / `mascot_lose.png` auf die jeweiligen `Background`-Images ziehen (`AspectRatioFitter` ist bereits aktiv).
2. **Spiel-Szene (`Game.unity`):**
   - `vendingmachine_neon.png` auf `Background` (`SpriteRenderer`) ziehen.
   - `arm_rail.png` auf `Arm` und `catcher_tray.png` auf `Arm/Player` ziehen.
   - **Hinweis:** Da `RunTracker` die Skin-Farbe auf `Player`'s `SpriteRenderer` setzt, bei buntem `catcher_tray.png` am besten die Skins auf weiße/leichte Tints anpassen.
3. **Hazards & Power-Ups:** Neue Sprites auf `HazardSnack.prefab`, `MagnetPowerUp.prefab`, `TimeBonusPowerUp.prefab` ziehen und in den `SnackConfig`-Assets (`Assets/Data/Snacks/*.asset`) `tintColor` auf Weiß (`#FFFFFF`) stellen.
4. **Audio:** Die neuen WAV-Clips in `GameManager → ArcadeAudioFeedback` (`catchClip`, `hazardClip`, `powerUpClip`, `feverClip`) sowie auf die `AudioSource`-Objekte der Szenen ziehen; danach die alten urheberrechtlich geschützten `.mp3`-Dateien löschen.
5. **Android-Check nach dem Austausch:** Texture-Max-Size auf `1024`/`2048` setzen, ASTC-Kompression aktivieren und per `unity build` ein AAB/APK erzeugen.
