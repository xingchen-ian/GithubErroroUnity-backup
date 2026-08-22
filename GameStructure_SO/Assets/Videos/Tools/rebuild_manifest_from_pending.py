#!/usr/bin/env python3
"""Rebuild manifest.csv from existing PENDING_*.mp4 files (no re-split)."""

from __future__ import annotations

import argparse
import csv
import re
from pathlib import Path

import subprocess


def probe_duration(video: Path) -> float | None:
    from media_bin import ffprobe_path

    proc = subprocess.run(
        [
            ffprobe_path(), "-v", "error",
            "-show_entries", "format=duration",
            "-of", "default=noprint_wrappers=1:nokey=1",
            str(video),
        ],
        capture_output=True,
        text=True,
    )
    if proc.returncode != 0:
        return None
    try:
        return float(proc.stdout.strip())
    except ValueError:
        return None


def suggest_attack(source_name: str) -> str:
    lower = source_name.lower()
    suicide_keys = ("fpv", "自杀", "神风", "撞击", "玉碎", "穿越机")
    bomb_keys = ("投弹", "炸弹", "榴弹", "投放")
    for key in suicide_keys:
        if key.lower() in lower or key in source_name:
            return "Suicide"
    for key in bomb_keys:
        if key in source_name:
            return "Bomb"
    return "Bomb"


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--pending", required=True)
    parser.add_argument("--manifest", required=True)
    args = parser.parse_args()

    pending = Path(args.pending).expanduser().resolve()
    manifest = Path(args.manifest).expanduser().resolve()
    files = sorted(pending.glob("PENDING_*.mp4"))

    rows = []
    skipped = 0
    for f in files:
        duration = probe_duration(f)
        if duration is None:
            skipped += 1
            print(f"SKIP corrupt/incomplete: {f.name}")
            continue
        match = re.match(r"PENDING_(.+)_(\d+)\.mp4$", f.name)
        source_id = match.group(1) if match else f.stem
        attack = suggest_attack(f.name)
        rows.append({
            "segment_file": f.name,
            "source_video": "",
            "source_id": source_id,
            "start_sec": "",
            "end_sec": "",
            "duration_sec": f"{duration:.2f}",
            "suggest_attack": attack,
            "suggest_angle": "Mid",
            "attack_type": attack,
            "angle_bucket": "Mid",
            "approach_direction": "Unknown",
            "perspective": "Outside",
            "final_index": "",
            "renamed_to": "",
            "notes": "",
        })

    fieldnames = [
        "segment_file", "source_video", "source_id", "start_sec", "end_sec", "duration_sec",
        "suggest_attack", "suggest_angle", "attack_type", "angle_bucket", "approach_direction", "perspective",
        "final_index", "renamed_to", "notes",
    ]
    manifest.parent.mkdir(parents=True, exist_ok=True)
    with manifest.open("w", newline="", encoding="utf-8") as fh:
        writer = csv.DictWriter(fh, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(rows)

    print(f"Wrote {len(rows)} rows to {manifest} (skipped {skipped})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
