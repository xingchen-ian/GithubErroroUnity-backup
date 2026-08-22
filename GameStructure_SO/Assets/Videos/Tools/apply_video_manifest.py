#!/usr/bin/env python3
"""
Apply manifest.csv tags: rename PENDING segments to game naming convention.

Example final name:
  Suicide_Mid_Front_Outside_01_srcBV1gt.mp4
"""

from __future__ import annotations

import argparse
import csv
import re
import sys
from collections import defaultdict
from pathlib import Path

TOOLS_DIR = Path(__file__).resolve().parent
if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

from video_naming import (  # noqa: E402
    VALID_ANGLE,
    VALID_APPROACH,
    VALID_ATTACK,
    VALID_PERSPECTIVE,
    build_final_name,
    next_index,
    scan_existing_indexes,
)


def main() -> int:
    parser = argparse.ArgumentParser(description="Rename pending video segments from manifest.csv")
    parser.add_argument("--manifest", required=True, help="Path to manifest.csv")
    parser.add_argument("--pending", required=True, help="Folder with PENDING_*.mp4")
    parser.add_argument("--output", required=True, help="Folder for final named clips (e.g. Assets/Videos/Clips)")
    parser.add_argument("--dry-run", action="store_true", help="Print actions only")
    args = parser.parse_args()

    manifest_path = Path(args.manifest).expanduser().resolve()
    pending_dir = Path(args.pending).expanduser().resolve()
    output_dir = Path(args.output).expanduser().resolve()
    output_dir.mkdir(parents=True, exist_ok=True)

    if not manifest_path.is_file():
        raise SystemExit(f"Manifest not found: {manifest_path}")

    counter = scan_existing_indexes(output_dir)
    renamed = 0
    skipped = 0

    with manifest_path.open("r", encoding="utf-8") as f:
        reader = csv.DictReader(f)
        for row in reader:
            segment_file = (row.get("segment_file") or "").strip()
            if not segment_file:
                continue

            attack = (row.get("attack_type") or row.get("suggest_attack") or "").strip()
            angle = (row.get("angle_bucket") or row.get("suggest_angle") or "").strip()
            approach = (row.get("approach_direction") or "Unknown").strip()
            perspective = (row.get("perspective") or "").strip()
            source_id = (row.get("source_id") or "").strip()

            if attack not in VALID_ATTACK or angle not in VALID_ANGLE:
                skipped += 1
                continue
            if perspective and perspective not in VALID_PERSPECTIVE:
                skipped += 1
                continue
            if attack == "Suicide" and approach not in VALID_APPROACH:
                skipped += 1
                continue
            if attack != "Suicide":
                approach = ""

            src = pending_dir / segment_file
            if not src.is_file():
                skipped += 1
                continue

            manual_index = (row.get("final_index") or "").strip()
            if manual_index.isdigit():
                index = int(manual_index)
            else:
                index = next_index(counter, attack, angle, approach, perspective)

            final_name = build_final_name(attack, angle, approach, perspective, index, source_id)
            dst = output_dir / final_name
            if args.dry_run:
                print(f"DRY {src.name} -> {dst.name}")
            else:
                if dst.exists():
                    raise SystemExit(f"Target exists: {dst}")
                src.rename(dst)
                row["renamed_to"] = final_name
                print(f"OK  {src.name} -> {final_name}")
            renamed += 1

    print(f"\nRenamed={renamed} skipped={skipped} output={output_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
