"""Resolve ffmpeg/ffprobe when launched from Unity (minimal PATH)."""

from __future__ import annotations

import os
import shutil
from functools import lru_cache
from pathlib import Path


def _extended_path() -> str:
    extra = [
        "/opt/homebrew/bin",
        "/usr/local/bin",
        "/usr/bin",
        "/bin",
    ]
    current = os.environ.get("PATH", "")
    parts = extra + [p for p in current.split(os.pathsep) if p]
    seen: set[str] = set()
    ordered: list[str] = []
    for part in parts:
        if part and part not in seen:
            seen.add(part)
            ordered.append(part)
    return os.pathsep.join(ordered)


def ensure_media_path() -> None:
    os.environ["PATH"] = _extended_path()


@lru_cache(maxsize=4)
def resolve_binary(name: str) -> str:
    ensure_media_path()
    found = shutil.which(name)
    if found:
        return found
    for root in ("/opt/homebrew/bin", "/usr/local/bin", "/usr/bin"):
        candidate = Path(root) / name
        if candidate.is_file():
            return str(candidate)
    raise FileNotFoundError(
        f"{name} not found. Install ffmpeg (e.g. brew install ffmpeg) and restart the annotator server."
    )


def ffmpeg_path() -> str:
    return resolve_binary("ffmpeg")


def ffprobe_path() -> str:
    return resolve_binary("ffprobe")
