#!/usr/bin/env python3
"""Scripted checks for the printed region board and extracted piece sprites."""
from pathlib import Path
import json

import numpy as np
from PIL import Image, ImageDraw
import cv2

ROOT = Path(__file__).resolve().parents[1]
BOARD = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "board.png"
ANCHORS = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "anchors.json"
REGIONS = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "board_regions.png"
PIECES = ROOT / "src" / "SolWar.Game" / "Content" / "Pieces"
DEBUG = Path("/tmp/piece-debug")

REQUIRED = [
    "inf_a", "inf_m", "tank_a", "tank_m", "arty_a", "arty_m", "sam_a", "sam_m",
    "robot_a", "robot", "fighter_a", "fighter_m", "bomber_a", "bomber_m",
    "airdrone_a", "airdrone", "destroyer_a", "destroyer_m", "carrier", "carrier_a",
    "sub_a", "sub_m", "satellite_a", "satellite", "platform_a", "platform",
    "spacefighter_a", "spacefighter", "shuttle_a", "shuttle",
]

SEA = {
    "north_atlantic", "north_sea", "mediterranean",
    "north_pacific", "south_pacific", "indian_ocean",
}


def piece_report(path: Path) -> str:
    image = Image.open(path).convert("RGBA")
    arr = np.array(image)
    alpha = arr[:, :, 3]
    opaque = int((alpha > 24).sum())
    if opaque < 80:
        return f"{path.name}: too empty ({opaque})"
    mask = (alpha > 24).astype(np.uint8)
    count, _, stats, _ = cv2.connectedComponentsWithStats(mask, 8)
    areas = sorted((int(stats[i, cv2.CC_STAT_AREA]) for i in range(1, count)), reverse=True)
    crumbs = [a for a in areas[1:] if a >= 40]
    if path.stem not in {"inf_m", "inf_a"} and crumbs:
        return f"{path.name}: extra components {crumbs[:4]}"
    if alpha[0, 0] > 8 and alpha[-1, -1] > 8:
        return f"{path.name}: corners not transparent"
    return ""


def main() -> None:
    errors: list[str] = []
    board = Image.open(BOARD).convert("RGB")
    meta = json.loads(ANCHORS.read_text())
    if board.size != (meta["width"], meta["height"]):
        errors.append(f"board size {board.size}")
    mask = np.array(Image.open(REGIONS))
    if mask.shape != (meta["height"], meta["width"]):
        errors.append(f"region mask size {mask.shape}")

    names = meta["regions"]
    for i, name in enumerate(names, start=1):
        if not np.any(mask == i):
            errors.append(f"region mask missing {name}")
        x, y = meta["anchors"][name]
        if mask[y, x] != i:
            errors.append(f"anchor {name} is not inside its region")

    # Region borders should be visible: neighboring different ids.
    border = (
        (mask[1:-1, 1:-1] != mask[1:-1, :-2])
        | (mask[1:-1, 1:-1] != mask[1:-1, 2:])
        | (mask[1:-1, 1:-1] != mask[:-2, 1:-1])
        | (mask[1:-1, 1:-1] != mask[2:, 1:-1])
    )
    if int(border.sum()) < 5000:
        errors.append("too few region boundary pixels")

    missing = [name for name in REQUIRED if not (PIECES / f"{name}.png").exists()]
    if missing:
        errors.append("missing pieces: " + ", ".join(missing))
    for path in sorted(PIECES.glob("*.png")):
        problem = piece_report(path)
        if problem:
            errors.append(problem)

    overlay = board.copy()
    draw = ImageDraw.Draw(overlay)
    for name, (x, y) in meta["anchors"].items():
        color = (255, 60, 60) if name in SEA else (255, 220, 40)
        draw.ellipse((x - 6, y - 6, x + 6, y + 6), outline=color, width=2)
        draw.text((x + 8, y - 10), name, fill=color)
    DEBUG.mkdir(parents=True, exist_ok=True)
    overlay.save(DEBUG / "audit-anchors.png")

    if errors:
        print("FAIL")
        for item in errors:
            print(" -", item)
        raise SystemExit(1)
    print("OK", len(names), "regions", len(list(PIECES.glob("*.png"))), "pieces")


if __name__ == "__main__":
    main()
