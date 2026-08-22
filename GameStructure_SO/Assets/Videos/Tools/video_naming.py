"""Shared video clip naming for manual export and manifest apply."""

from __future__ import annotations

import re
from collections import defaultdict
from pathlib import Path

VALID_ATTACK = {"Bomb", "Suicide"}
VALID_ANGLE = {"Low", "Mid", "High", "TopDown"}
VALID_APPROACH = {"Unknown", "Front", "Left", "Right", "Rear", ""}
VALID_PERSPECTIVE = {"Outside", "Inside", "Open", "Cover", ""}

NAME_PATTERN = re.compile(
    r"^(Bomb|Suicide)_(Low|Mid|High|TopDown)"
    r"(?:_(Unknown|Front|Left|Right|Rear))?"
    r"(?:_(Outside|Inside|Open|Cover))?_(\d+)",
    re.IGNORECASE,
)


def normalize_attack(value: str, source_name: str = "") -> str:
    attack = (value or "").strip()
    if attack in VALID_ATTACK:
        return attack
    lower = source_name.lower()
    suicide_keys = ("fpv", "自杀", "神风", "撞击", "玉碎", "穿越机")
    for key in suicide_keys:
        if key.lower() in lower or key in source_name:
            return "Suicide"
    return "Bomb"


def normalize_angle(value: str) -> str:
    angle = (value or "").strip()
    return angle if angle in VALID_ANGLE else "Mid"


def normalize_approach(value: str, attack: str = "") -> str:
    if attack != "Suicide":
        return ""
    approach = (value or "").strip()
    return approach if approach in VALID_APPROACH and approach else "Unknown"


def normalize_perspective(value: str) -> str:
    perspective = (value or "").strip()
    if perspective in VALID_PERSPECTIVE:
        return perspective
    return "Outside"


def source_suffix(source_id: str) -> str:
    if not source_id:
        return ""
    tail = source_id[-6:]
    if re.fullmatch(r"[0-9a-f]{6}", tail, re.IGNORECASE):
        return tail.lower()
    import hashlib

    return hashlib.md5(source_id.encode("utf-8")).hexdigest()[:6]


def build_final_name(
    attack: str,
    angle: str,
    approach: str,
    perspective: str,
    index: int,
    source_id: str,
) -> str:
    parts = [attack, angle]
    if attack == "Suicide":
        parts.append(normalize_approach(approach, attack))
    if perspective:
        parts.append(perspective)
    parts.append(f"{index:02d}")
    suffix = source_suffix(source_id)
    if suffix:
        parts.append(f"src{suffix}")
    return "_".join(parts) + ".mp4"


def scan_existing_indexes(target_dir: Path) -> dict[tuple[str, str, str, str], int]:
    counter: dict[tuple[str, str, str, str], int] = defaultdict(int)
    if not target_dir.is_dir():
        return counter
    for path in target_dir.rglob("*.mp4"):
        match = NAME_PATTERN.match(path.stem)
        if not match:
            continue
        attack, angle, approach, perspective, idx = match.groups()
        approach = approach or ""
        perspective = perspective or ""
        key = (attack, angle, approach, perspective)
        counter[key] = max(counter[key], int(idx))
    return counter


def next_index(
    counter: dict[tuple[str, str, str, str], int],
    attack: str,
    angle: str,
    approach: str,
    perspective: str,
) -> int:
    key = (attack, angle, approach or "", perspective or "")
    counter[key] += 1
    return counter[key]
