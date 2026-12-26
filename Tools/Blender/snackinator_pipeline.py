"""Master CLI entry point for Snackinator's Blender 5.3.1 headless asset pipeline.

Usage:
    blender --background --python Tools/Blender/snackinator_pipeline.py -- --batch all --seed 1986
"""

import argparse
import os
import sys
import time

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from common import set_seed
import gen_menu_city
import gen_robot
import gen_snacks
import gen_ui_icons
import gen_vending


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []

    parser = argparse.ArgumentParser(description="Snackinator Blender 5.3.1 Headless Asset Pipeline")
    parser.add_argument(
        "--batch",
        default="all",
        choices=["all", "snacks", "vending", "robot", "city", "icons"],
        help="Asset batch to generate",
    )
    parser.add_argument("--seed", type=int, default=1986, help="Deterministic RNG seed")
    return parser.parse_args(argv)


def main():
    args = parse_args()
    set_seed(args.seed)
    t0 = time.time()
    exported = []

    print(f"[BLENDER-PIPELINE] Starting batch='{args.batch}' seed={args.seed}")
    if args.batch in ("all", "snacks"):
        exported.extend(gen_snacks.generate_all())
    if args.batch in ("all", "vending"):
        exported.extend(gen_vending.generate_all())
    if args.batch in ("all", "robot"):
        exported.extend(gen_robot.generate_all())
    if args.batch in ("all", "city"):
        exported.append(gen_menu_city.generate_city(seed=args.seed))
    if args.batch in ("all", "icons"):
        exported.extend(gen_ui_icons.generate_all())

    dt = time.time() - t0
    print(f"[BLENDER-PIPELINE] DONE: {len(exported)} asset(s) rendered in {dt:.1f}s")
    for p in exported:
        print(f"  - {p}")


if __name__ == "__main__":
    main()
