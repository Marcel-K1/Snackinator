# Snackinator — Mandatory Blender 5.3.1 Headless Asset Pipeline

All new and overhauled 2D/2.5D visual assets for **Snackinator** (snacks, power-ups, hazards, malus items, vending machine cabinet + perspective shelves/rails + LED/glow VFX, mock ad banners, friendly mascot robot states, foreground robot arms + neon rim glow + spotlight cones, colorful 80s city menu background with sideways 3D vending machine, and HUD/button icons) are generated deterministically via **Blender 5.3.1 headless** (`CYCLES` on `CPU`).

No ad-hoc manual exports or unversioned raster edits should replace assets in `Assets/Sprites/` without updating the matching generator here.

## Requirements
- **Blender 5.3.1** (tested with `/snap/bin/blender --background`)
- No GPU or X11 display required (`scene.render.engine = 'CYCLES'`, `scene.cycles.device = 'CPU'`).
- Uses Blender's bundled Python (`bpy`, `bmesh`, `mathutils`, `numpy`).

## Standard CLI Usage

Run from the repository root:

```bash
# Generate every asset batch with default deterministic seed (1986)
blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch all --seed 1986

# Run a single batch during iteration
blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch snacks --seed 1986
blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch vending --seed 1986
blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch robot --seed 1986
blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch city --seed 1986
blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch icons --seed 1986
```

## Script Modules & Outputs (`Assets/Sprites/`)

| Module | Batch | Output Files | Resolution | Alpha |
| :--- | :--- | :--- | :--- | :--- |
| `common.py` | — | Shared Cycles CPU setup, materials, bevel/camera/lighting helpers, alpha-hole verifier | — | — |
| `gen_snacks.py` | `snacks` | `snack_soda.png`, `snack_chocolate.png`, `snack_chips.png`, `snack_nuts.png`, `snack_candy.png`, `powerup_magnet.png`, `powerup_clock.png`, `hazard_toxic_can.png`, `malus_shrink.png`, `malus_skew.png` | `512×512` | RGBA |
| `gen_vending.py` | `vending` | `vendingmachine_neon.png` | `1080×1920` | RGB |
| | | `vfx_led_strip.png`, `vfx_item_glow.png` | `256×256` | RGBA |
| | | `ad_banner_top.png` | `1080×210` | RGBA |
| | | `ad_banner_bottom.png` | `1080×96` | RGBA |
| `gen_robot.py` | `robot` | `menu_robot_idle.png`, `menu_robot_blink.png`, `menu_robot_happy.png`, `menu_robot_miss.png` | `512×512` | RGBA |
| | | `robot_arm_left.png`, `robot_arm_right.png`, `robot_arm_left_glow.png`, `robot_arm_right_glow.png` | `512×1024` | RGBA |
| | | `vfx_arm_spot_cone.png` | `512×512` | RGBA |
| `gen_menu_city.py` | `city` | `menu_alley_bg.png` (3D colorful 80s street + sideways vending machine) | `1080×1920` | RGB |
| `gen_ui_icons.py` | `icons` | `icon_clock.png`, `icon_score.png`, `icon_combo.png`, `icon_trophy.png`, `icon_coin.png`, `icon_shop_bag.png`, `icon_mode_bolt.png` | `128×128` | RGBA |

## Render & Color Flags
- **Engine:** `CYCLES` / `CPU`, `max_bounces = 2`, `diffuse_bounces = 1`, `glossy_bounces = 2`, `transparent_max_bounces = 4`, `use_denoising = False` (crisp, fast, deterministic across Linux headless installs).
- **View Transform:** `Standard` (`exposure = 0.0`) so vibrant 80s neon accents (Hot Pink `#FF2D95`, Cyan `#1EC8FF`, Warm Gold `#FFB82E`, Emerald Mint `#28E5C0`, Coral Orange `#FF6B35`, Electric Violet `#9D4EDD`) stay saturated and clean.
- **Samples:** `16`–`24` depending on batch (`16` for icons/VFX, `20` for snacks/robot, `24` for vending/city).
- **Alpha Integrity:** Robot sprites are checked automatically after render via `verify_no_interior_alpha_holes()` so no semi-transparent gaps occur inside the chassis/visor silhouette.

## Unity 6000.7 Import Settings
Handled automatically by `Assets/Editor/SnackinatorAssetPostprocessor.cs`:
- Texture Type: `Sprite (2D and UI)`, Mode: `Single`, Pixels Per Unit: `100`, Pivot: `Center (0.5, 0.5)`, Filter Mode: `Bilinear`, Mipmaps: `Off`.
- Compression: `Uncompressed` for icons, snacks, robot, arms, and VFX overlays; `HighQuality` for opaque full-screen backgrounds (`menu_alley_bg.png`, `vendingmachine_neon.png`).
- `vendingmachine_neon.png` uses exact orthographic coordinates matching `Game.unity` (`world X: [-12.235, +12.235]`, `world Y: [-18.94, +18.94]`, 3 columns `-7.85 / -1.70 / 4.45`, 5 shelf resting centers `13.55 / 8.55 / 3.45 / -1.60 / -6.70`).
