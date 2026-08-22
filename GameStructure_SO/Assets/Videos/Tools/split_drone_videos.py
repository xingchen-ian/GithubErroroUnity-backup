#!/usr/bin/env python3
"""
Split Bilibili drone-war compilation videos at scene cuts.
Outputs untagged segments + manifest.csv for manual tagging.

Usage:
  python3 Assets/Videos/Tools/split_drone_videos.py \
    --input "Assets/Videos/_Source/Bilibili_DroneWar_72_UnityReady" \
    --output "Assets/Videos/_Cuts/Pending"
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import json
import re
import subprocess
import sys
from dataclasses import dataclass
from pathlib import Path

from media_bin import ffmpeg_path, ffprobe_path


@dataclass
class Segment:
    source: Path
    source_id: str
    index: int
    start: float
    end: float
    output_name: str

    @property
    def duration(self) -> float:
        return max(0.0, self.end - self.start)


def run(cmd: list[str]) -> subprocess.CompletedProcess:
    return subprocess.run(cmd, capture_output=True, text=True)


def probe_duration(video: Path) -> float:
    proc = run([
        ffprobe_path(), "-v", "error",
        "-show_entries", "format=duration",
        "-of", "default=noprint_wrappers=1:nokey=1",
        str(video),
    ])
    if proc.returncode != 0:
        raise RuntimeError(proc.stderr.strip() or f"ffprobe failed: {video}")
    return float(proc.stdout.strip())


def detect_scene_times(video: Path, threshold: float) -> list[float]:
    proc = subprocess.run(
        [
            ffmpeg_path(), "-hide_banner", "-i", str(video),
            "-filter:v", f"select='gt(scene,{threshold})',showinfo",
            "-an", "-f", "null", "-",
        ],
        capture_output=True,
        text=True,
    )
    times: list[float] = []
    for line in proc.stderr.splitlines():
        if "pts_time:" in line:
            match = re.search(r"pts_time:([0-9.]+)", line)
            if match:
                times.append(float(match.group(1)))
    return sorted(set(times))


def merge_cut_times(times: list[float], duration: float, min_gap: float) -> list[float]:
    boundaries = [0.0]
    last = 0.0
    for t in times:
        if t <= 0.05 or t >= duration - 0.05:
            continue
        if t - last >= min_gap:
            boundaries.append(t)
            last = t
    if boundaries[-1] < duration - 0.05:
        boundaries.append(duration)
    return boundaries


def build_segments(
    video: Path,
    boundaries: list[float],
    min_segment: float,
    max_segment: float,
) -> list[tuple[float, float]]:
    ranges: list[tuple[float, float]] = []
    for i in range(len(boundaries) - 1):
        start = boundaries[i]
        end = boundaries[i + 1]
        if end - start < min_segment:
            continue
        if end - start <= max_segment:
            ranges.append((start, end))
            continue
        cursor = start
        while cursor < end:
            next_end = min(cursor + max_segment, end)
            if next_end - cursor >= min_segment:
                ranges.append((cursor, next_end))
            cursor = next_end
    return ranges


def slugify(name: str, max_len: int = 24) -> str:
    cleaned = re.sub(r"[^\w\u4e00-\u9fff]+", "", name)
    if not cleaned:
        cleaned = "clip"
    return cleaned[:max_len]


def make_source_id(video: Path) -> str:
    digest = hashlib.md5(video.name.encode("utf-8")).hexdigest()[:6]
    return f"{slugify(video.stem, 16)}{digest}"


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


def export_segment(video: Path, start: float, end: float, output: Path) -> None:
    output.parent.mkdir(parents=True, exist_ok=True)
    duration = end - start
    cmd = [
        ffmpeg_path(), "-y", "-hide_banner", "-loglevel", "error",
        "-ss", f"{start:.3f}",
        "-i", str(video),
        "-t", f"{duration:.3f}",
        "-c:v", "libx264", "-preset", "fast", "-crf", "23", "-pix_fmt", "yuv420p",
        "-c:a", "aac", "-b:a", "128k",
        "-movflags", "+faststart",
        str(output),
    ]
    proc = run(cmd)
    if proc.returncode != 0:
        raise RuntimeError(proc.stderr.strip() or f"ffmpeg export failed: {output}")


def write_manifest(manifest_path: Path, rows: list[dict]) -> None:
    manifest_path.parent.mkdir(parents=True, exist_ok=True)
    fieldnames = [
        "segment_file", "source_video", "source_id", "start_sec", "end_sec", "duration_sec",
        "suggest_attack", "suggest_angle", "attack_type", "angle_bucket", "approach_direction", "perspective",
        "final_index", "renamed_to", "notes",
    ]
    with manifest_path.open("w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(rows)


def segment_to_row(seg: Segment) -> dict:
    attack_guess = suggest_attack(seg.source.name)
    return {
        "segment_file": seg.output_name,
        "source_video": seg.source.name,
        "source_id": seg.source_id,
        "start_sec": f"{seg.start:.2f}",
        "end_sec": f"{seg.end:.2f}",
        "duration_sec": f"{seg.duration:.2f}",
        "suggest_attack": attack_guess,
        "suggest_angle": "Mid",
        "attack_type": attack_guess,
        "angle_bucket": "Mid",
        "approach_direction": "Unknown",
        "perspective": "Outside",
        "final_index": "",
        "renamed_to": "",
        "notes": "",
    }


def append_manifest_rows(manifest_path: Path, segments: list[Segment]) -> None:
    manifest_path.parent.mkdir(parents=True, exist_ok=True)
    fieldnames = [
        "segment_file", "source_video", "source_id", "start_sec", "end_sec", "duration_sec",
        "suggest_attack", "suggest_angle", "attack_type", "angle_bucket", "approach_direction", "perspective",
        "final_index", "renamed_to", "notes",
    ]
    write_header = not manifest_path.exists() or manifest_path.stat().st_size == 0
    with manifest_path.open("a", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        if write_header:
            writer.writeheader()
        for seg in segments:
            writer.writerow(segment_to_row(seg))


def process_video(
    video: Path,
    output_dir: Path,
    threshold: float,
    min_gap: float,
    min_segment: float,
    max_segment: float,
    start_index: int,
) -> tuple[list[Segment], int]:
    duration = probe_duration(video)
    if duration < min_segment:
        return [], start_index

    if duration <= max_segment:
        scene_times = detect_scene_times(video, threshold)
        boundaries = merge_cut_times(scene_times, duration, min_gap)
        if len(boundaries) <= 2:
            ranges = [(0.0, duration)]
        else:
            ranges = build_segments(video, boundaries, min_segment, max_segment)
    else:
        scene_times = detect_scene_times(video, threshold)
        boundaries = merge_cut_times(scene_times, duration, min_gap)
        ranges = build_segments(video, boundaries, min_segment, max_segment)

    source_id = make_source_id(video)
    segments: list[Segment] = []
    index = start_index
    for start, end in ranges:
        if end - start < min_segment:
            continue
        output_name = f"PENDING_{source_id}_{index:03d}.mp4"
        segments.append(Segment(video, source_id, index, start, end, output_name))
        index += 1
    return segments, index


def main() -> int:
    parser = argparse.ArgumentParser(description="Split drone-war compilation videos by scene cuts.")
    parser.add_argument("--input", required=True, help="Input folder with source mp4 files")
    parser.add_argument("--output", required=True, help="Output folder for pending segments")
    parser.add_argument("--manifest", default="", help="Manifest csv path (default: output/../manifest.csv)")
    parser.add_argument("--threshold", type=float, default=0.30, help="Scene detect threshold")
    parser.add_argument("--min-gap", type=float, default=2.0, help="Minimum seconds between cuts")
    parser.add_argument("--min-segment", type=float, default=2.5, help="Discard segments shorter than this")
    parser.add_argument("--max-segment", type=float, default=75.0, help="Force split segments longer than this")
    parser.add_argument("--limit", type=int, default=0, help="Process only first N source videos (0=all)")
    args = parser.parse_args()

    input_dir = Path(args.input).expanduser().resolve()
    output_dir = Path(args.output).expanduser().resolve()
    manifest_path = Path(args.manifest).expanduser().resolve() if args.manifest else output_dir.parent / "manifest.csv"

    if not input_dir.is_dir():
        print(f"Input folder not found: {input_dir}", file=sys.stderr)
        return 1

    videos = sorted(input_dir.glob("*.mp4"))
    if args.limit > 0:
        videos = videos[: args.limit]

    if not videos:
        print(f"No mp4 files in {input_dir}", file=sys.stderr)
        return 1

    if manifest_path.exists():
        manifest_path.unlink()

    all_segments: list[Segment] = []
    global_index = 1
    summary = {"videos": len(videos), "segments": 0, "errors": []}

    for video in videos:
        try:
            segments, global_index = process_video(
                video,
                output_dir,
                args.threshold,
                args.min_gap,
                args.min_segment,
                args.max_segment,
                global_index,
            )
            for seg in segments:
                out_path = output_dir / seg.output_name
                export_segment(video, seg.start, seg.end, out_path)
            all_segments.extend(segments)
            append_manifest_rows(manifest_path, segments)
            print(f"[OK] {video.name}: {len(segments)} segment(s)")
        except Exception as exc:  # noqa: BLE001
            summary["errors"].append({"video": video.name, "error": str(exc)})
            print(f"[ERR] {video.name}: {exc}", file=sys.stderr)

    rows = [segment_to_row(seg) for seg in all_segments]
    if rows:
        write_manifest(manifest_path, rows)
    summary["segments"] = len(all_segments)
    summary_path = output_dir.parent / "split_summary.json"
    summary_path.write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")

    print(f"\nDone. segments={len(all_segments)} manifest={manifest_path}")
    return 0 if not summary["errors"] else 2


if __name__ == "__main__":
    raise SystemExit(main())
