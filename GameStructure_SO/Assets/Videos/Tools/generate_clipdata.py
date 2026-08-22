#!/usr/bin/env python3
"""Generate VideoClipData assets and fill VideoLibrary.asset from named Clips/*.mp4."""

from __future__ import annotations

import uuid
from pathlib import Path

from video_naming import NAME_PATTERN

ATTACK = {"Bomb": 0, "Suicide": 1}
ANGLE = {"Low": 0, "Mid": 1, "High": 2, "TopDown": 3}
APPROACH = {"Unknown": 0, "Front": 1, "Left": 2, "Right": 3, "Rear": 4}

CLIPDATA_SCRIPT_GUID = "ab5fff77ad6004601b511e06b7e5eb0e"
LIBRARY_GUID = "02c4632f8e6a84f0d98a2221a6e58944"


def read_guid(meta_path: Path) -> str | None:
    if not meta_path.is_file():
        return None
    for line in meta_path.read_text(encoding="utf-8").splitlines():
        if line.startswith("guid:"):
            return line.split(":", 1)[1].strip()
    return None


def write_meta(path: Path, guid: str) -> None:
    path.write_text(
        "fileFormatVersion: 2\n"
        f"guid: {guid}\n"
        "NativeFormatImporter:\n"
        "  externalObjects: {}\n"
        "  mainObjectFileID: 11400000\n"
        "  userData: \n"
        "  assetBundleName: \n"
        "  assetBundleVariant: \n",
        encoding="utf-8",
    )


def parse_stem(stem: str) -> dict | None:
    match = NAME_PATTERN.match(stem)
    if not match:
        return None
    attack, angle, approach, perspective, _idx = match.groups()
    attack = attack[0].upper() + attack[1:]
    angle = "TopDown" if angle.lower() == "topdown" else angle[0].upper() + angle[1:]
    approach = (approach or "Unknown")
    approach = approach[0].upper() + approach[1:]
    perspective = perspective or "Outside"
    perspective = perspective[0].upper() + perspective[1:]
    tags = []
    if attack == "Suicide":
        tags.append(f"approach:{approach}")
    tags.append(perspective)
    tags_yaml = "\n".join(f"  - {tag}" for tag in tags)
    return {
        "attack": ATTACK[attack],
        "angle": ANGLE[angle],
        "approach": APPROACH.get(approach, 0) if attack == "Suicide" else 0,
        "tags_yaml": tags_yaml,
    }


def clipdata_yaml(name: str, video_guid: str, parsed: dict) -> str:
    return (
        "%YAML 1.1\n"
        "%TAG !u! tag:unity3d.com,2011:\n"
        "--- !u!114 &11400000\n"
        "MonoBehaviour:\n"
        "  m_ObjectHideFlags: 0\n"
        "  m_CorrespondingSourceObject: {fileID: 0}\n"
        "  m_PrefabInstance: {fileID: 0}\n"
        "  m_PrefabAsset: {fileID: 0}\n"
        "  m_GameObject: {fileID: 0}\n"
        "  m_Enabled: 1\n"
        "  m_EditorHideFlags: 0\n"
        f"  m_Script: {{fileID: 11500000, guid: {CLIPDATA_SCRIPT_GUID}, type: 3}}\n"
        f"  m_Name: {name}\n"
        "  m_EditorClassIdentifier: Assembly-CSharp::GameStructureSO.Game.Escape.Data.VideoClipData\n"
        f"  clip: {{fileID: 32900000, guid: {video_guid}, type: 3}}\n"
        f"  attackType: {parsed['attack']}\n"
        f"  angleBucket: {parsed['angle']}\n"
        f"  approachDirection: {parsed['approach']}\n"
        "  weight: 1\n"
        "  tags:\n"
        f"{parsed['tags_yaml']}\n"
    )


def library_yaml(fallback_guid: str | None, clip_guids: list[str]) -> str:
    fallback = (
        f"{{fileID: 11400000, guid: {fallback_guid}, type: 2}}"
        if fallback_guid
        else "{fileID: 0}"
    )
    clips = "\n".join(
        f"  - {{fileID: 11400000, guid: {guid}, type: 2}}" for guid in clip_guids
    ) or "  []"
    if clip_guids:
        clips_block = "clips:\n" + clips
    else:
        clips_block = "clips: []"
    return (
        "%YAML 1.1\n"
        "%TAG !u! tag:unity3d.com,2011:\n"
        "--- !u!114 &11400000\n"
        "MonoBehaviour:\n"
        "  m_ObjectHideFlags: 0\n"
        "  m_CorrespondingSourceObject: {fileID: 0}\n"
        "  m_PrefabInstance: {fileID: 0}\n"
        "  m_PrefabAsset: {fileID: 0}\n"
        "  m_GameObject: {fileID: 0}\n"
        "  m_Enabled: 1\n"
        "  m_EditorHideFlags: 0\n"
        "  m_Script: {fileID: 11500000, guid: 1e5dbc0979d1a43f6943b137f59b5812, type: 3}\n"
        "  m_Name: VideoLibrary\n"
        "  m_EditorClassIdentifier: Assembly-CSharp::GameStructureSO.Game.Escape.Data.VideoLibraryData\n"
        f"  fallbackClip: {fallback}\n"
        f"  {clips_block}\n"
    )


def main() -> int:
    root = Path(__file__).resolve().parents[1]
    clips_dir = root / "Clips"
    clipdata_dir = root / "ClipData"
    clipdata_dir.mkdir(parents=True, exist_ok=True)

    clip_guids: list[str] = []
    fallback_guid = None
    created = 0
    skipped = 0

    for video in sorted(clips_dir.glob("*.mp4")):
        parsed = parse_stem(video.stem)
        if parsed is None:
            skipped += 1
            print(f"SKIP name {video.name}")
            continue
        video_guid = read_guid(Path(str(video) + ".meta"))
        if not video_guid:
            skipped += 1
            print(f"SKIP meta {video.name}")
            continue

        asset_path = clipdata_dir / f"{video.stem}.asset"
        meta_path = Path(str(asset_path) + ".meta")
        guid = read_guid(meta_path) or uuid.uuid4().hex
        asset_path.write_text(clipdata_yaml(video.stem, video_guid, parsed), encoding="utf-8")
        if not meta_path.exists():
            write_meta(meta_path, guid)
        clip_guids.append(guid)
        created += 1
        if fallback_guid is None and video.stem.startswith("Bomb_Mid"):
            fallback_guid = guid
        if fallback_guid is None:
            fallback_guid = guid

    library_path = clipdata_dir / "VideoLibrary.asset"
    library_path.write_text(library_yaml(fallback_guid, clip_guids), encoding="utf-8")
    library_meta = Path(str(library_path) + ".meta")
    if not library_meta.exists():
        write_meta(library_meta, LIBRARY_GUID)

    print(f"Created/updated {created} clip assets, skipped={skipped}, library clips={len(clip_guids)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
