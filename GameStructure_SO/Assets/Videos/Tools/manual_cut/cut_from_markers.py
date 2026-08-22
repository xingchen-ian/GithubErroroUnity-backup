#!/usr/bin/env python3
"""
Export video segments from manual annotation JSON (browser annotator).
Outputs named clips to Assets/Videos/Clips/ using game naming convention.

Example:
  Suicide_Low_Front_Outside_01_src08b256.mp4
"""

from __future__ import annotations

import argparse
import csv
import json
import sys
from dataclasses import dataclass
from pathlib import Path

TOOLS_DIR = Path(__file__).resolve().parent.parent
if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

from split_drone_videos import export_segment, make_source_id  # noqa: E402
from video_naming import (  # noqa: E402
    build_final_name,
    next_index,
    normalize_angle,
    normalize_approach,
    normalize_attack,
    normalize_perspective,
    scan_existing_indexes,
)


@dataclass
class ManualSegment:
    start: float
    end: float
    attack_type: str = ""
    angle_bucket: str = ""
    approach_direction: str = ""
    perspective: str = ""
    notes: str = ""

    @property
    def duration(self) -> float:
        return max(0.0, self.end - self.start)

    def resolved_tags(self, source_name: str) -> tuple[str, str, str, str]:
        attack = normalize_attack(self.attack_type, source_name)
        return (
            attack,
            normalize_angle(self.angle_bucket),
            normalize_approach(self.approach_direction, attack),
            normalize_perspective(self.perspective),
        )


def load_annotation(path: Path) -> dict:
    with path.open("r", encoding="utf-8") as f:
        return json.load(f)


def parse_segments(data: dict) -> list[ManualSegment]:
    rows = data.get("segments") or []
    segments: list[ManualSegment] = []
    for row in rows:
        try:
            start = float(row.get("start", 0))
            end = float(row.get("end", 0))
        except (TypeError, ValueError):
            continue
        if end - start < 0.05:
            continue
        segments.append(
            ManualSegment(
                start=start,
                end=end,
                attack_type=(row.get("attack_type") or "").strip(),
                angle_bucket=(row.get("angle_bucket") or "").strip(),
                approach_direction=(row.get("approach_direction") or "").strip(),
                perspective=(row.get("perspective") or "").strip(),
                notes=(row.get("notes") or "").strip(),
            )
        )
    segments.sort(key=lambda s: s.start)
    return segments


def manifest_row(
    output_name: str,
    source_video: Path,
    source_id: str,
    seg: ManualSegment,
) -> dict:
    attack, angle, approach, perspective = seg.resolved_tags(source_video.name)
    return {
        "segment_file": output_name,
        "source_video": source_video.name,
        "source_id": source_id,
        "start_sec": f"{seg.start:.2f}",
        "end_sec": f"{seg.end:.2f}",
        "duration_sec": f"{seg.duration:.2f}",
        "suggest_attack": attack,
        "suggest_angle": angle,
        "attack_type": attack,
        "angle_bucket": angle,
        "approach_direction": approach or "Unknown",
        "perspective": perspective,
        "final_index": "",
        "renamed_to": output_name,
        "notes": seg.notes,
    }


def append_manifest(manifest_path: Path, rows: list[dict]) -> None:
    manifest_path.parent.mkdir(parents=True, exist_ok=True)
    fieldnames = [
        "segment_file", "source_video", "source_id", "start_sec", "end_sec", "duration_sec",
        "suggest_attack", "suggest_angle", "attack_type", "angle_bucket", "approach_direction", "perspective",
        "final_index", "renamed_to", "notes",
    ]
    if manifest_path.exists() and manifest_path.stat().st_size > 0:
        with manifest_path.open("r", newline="", encoding="utf-8") as f:
            reader = csv.DictReader(f)
            existing_fields = reader.fieldnames or []
            existing_rows = list(reader)
        if "approach_direction" not in existing_fields:
            for row in existing_rows:
                row["approach_direction"] = "Unknown"
            with manifest_path.open("w", newline="", encoding="utf-8") as f:
                writer = csv.DictWriter(f, fieldnames=fieldnames)
                writer.writeheader()
                writer.writerows(existing_rows)
    write_header = not manifest_path.exists() or manifest_path.stat().st_size == 0
    with manifest_path.open("a", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        if write_header:
            writer.writeheader()
        writer.writerows(rows)


def export_annotation(
    annotation_path: Path,
    source_dir: Path,
    output_dir: Path,
    manifest_path: Path,
    dry_run: bool = False,
) -> dict:
    data = load_annotation(annotation_path)
    source_name = data.get("source_file") or annotation_path.stem
    source_video = source_dir / source_name
    if not source_video.is_file():
        raise FileNotFoundError(f"Source video not found: {source_video}")

    segments = parse_segments(data)
    if not segments:
        return {"source": source_name, "exported": 0, "skipped": 0, "message": "No valid segments"}

    source_id = data.get("source_id") or make_source_id(source_video)
    index_counter = scan_existing_indexes(output_dir)
    exported = 0
    manifest_rows: list[dict] = []
    created_names: list[str] = []

    for seg in segments:
        attack, angle, approach, perspective = seg.resolved_tags(source_video.name)
        index = next_index(index_counter, attack, angle, approach, perspective)
        output_name = build_final_name(attack, angle, approach, perspective, index, source_id)
        output_path = output_dir / output_name
        if dry_run:
            print(f"DRY {source_name} [{seg.start:.2f}-{seg.end:.2f}] -> {output_name}")
            created_names.append(output_name)
        else:
            if output_path.exists():
                raise FileExistsError(f"Target exists: {output_path}")
            export_segment(source_video, seg.start, seg.end, output_path)
            manifest_rows.append(manifest_row(output_name, source_video, source_id, seg))
            created_names.append(output_name)
            print(f"OK  [{seg.start:.2f}-{seg.end:.2f}] -> {output_name}")
        exported += 1

    if manifest_rows and not dry_run:
        append_manifest(manifest_path, manifest_rows)

    return {
        "source": source_name,
        "exported": exported,
        "files": created_names,
        "manifest": str(manifest_path),
        "output_dir": str(output_dir),
    }


def default_project_paths(project_root: Path) -> dict[str, Path]:
    return {
        "source_dir": project_root / "Assets/Videos/_Source/Bilibili_DroneWar_72_UnityReady",
        "annotation_dir": project_root / "Assets/Videos/_Cuts/manual",
        "output_dir": project_root / "Assets/Videos/Clips",
        "manifest": project_root / "Assets/Videos/_Cuts/manifest_manual.csv",
    }


def main() -> int:
    parser = argparse.ArgumentParser(description="Export segments from manual cut annotations")
    parser.add_argument("--project-root", default="", help="Unity project root (parent of Assets)")
    parser.add_argument("--annotation", default="", help="Single annotation JSON path")
    parser.add_argument("--all", action="store_true", help="Export every annotation JSON")
    parser.add_argument("--source-dir", default="")
    parser.add_argument("--output-dir", default="")
    parser.add_argument("--manifest", default="")
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()

    project_root = Path(args.project_root).expanduser().resolve() if args.project_root else Path.cwd().resolve()
    paths = default_project_paths(project_root)
    source_dir = Path(args.source_dir).expanduser().resolve() if args.source_dir else paths["source_dir"]
    output_dir = Path(args.output_dir).expanduser().resolve() if args.output_dir else paths["output_dir"]
    manifest_path = Path(args.manifest).expanduser().resolve() if args.manifest else paths["manifest"]
    annotation_dir = paths["annotation_dir"]

    targets: list[Path] = []
    if args.annotation:
        targets = [Path(args.annotation).expanduser().resolve()]
    elif args.all:
        targets = sorted(annotation_dir.glob("*.json"))
    else:
        parser.error("Provide --annotation or --all")

    if not targets:
        print(f"No annotation files in {annotation_dir}")
        return 1

    output_dir.mkdir(parents=True, exist_ok=True)
    total = 0
    for path in targets:
        try:
            result = export_annotation(path, source_dir, output_dir, manifest_path, dry_run=args.dry_run)
            total += int(result.get("exported", 0))
            print(f"Done {path.name}: {result}")
        except Exception as exc:  # noqa: BLE001
            print(f"ERR {path.name}: {exc}", file=sys.stderr)

    print(f"\nExported {total} segment(s) to {output_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
