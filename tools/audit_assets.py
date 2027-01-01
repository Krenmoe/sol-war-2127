#!/usr/bin/env python3
"""Scripted checks for the prepared board and extracted piece sprites."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
import cv2

ROOT = Path(__file__).resolve().parents[1]
BOARD = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "board.png"
PIECES = ROOT / "src" / "SolWar.Game" / "Content" / "Pieces"
SOURCE_MAP = ROOT / "assets" / "source" / "map.webp"
DEBUG = Path("/tmp/piece-debug")

REQUIRED = [
    "inf_a", "inf_m", "tank_a", "tank_m", "arty_a", "arty_m", "sam_a", "sam_m",
    "robot_a", "robot", "fighter_a", "fighter_m", "bomber_a", "bomber_m",
    "airdrone_a", "airdrone", "destroyer_a", "destroyer_m", "carrier", "carrier_a",
    "sub_a", "sub_m", "satellite_a", "satellite", "platform_a", "platform",
    "spacefighter_a", "spacefighter", "shuttle_a", "shuttle",
]

ANCHORS = {
    "washington": (98, 248),
    "canada": (78, 168),
    "mexico": (62, 378),
    "latin_america": (248, 508),
    "north_atlantic": (292, 286),
    "united_kingdom": (500, 208),
    "north_sea": (532, 164),
    "scandinavia": (556, 126),
    "western_europe": (512, 256),
    "eastern_nato": (568, 230),
    "belarus": (612, 214),
    "mediterranean": (546, 318),
    "west_africa": (500, 458),
    "east_africa": (624, 528),
    "middle_east": (654, 366),
    "iran": (700, 318),
    "russia_west": (728, 166),
    "russia_east": (1004, 116),
    "central_asia": (778, 246),
    "pakistan": (756, 334),
    "india": (804, 394),
    "beijing": (888, 308),
    "north_korea": (948, 264),
    "south_korea": (952, 290),
    "japan": (1008, 300),
    "taiwan": (968, 338),
    "philippines": (990, 430),
    "southeast_asia": (928, 400),
    "australia": (1044, 616),
    "north_pacific": (1184, 278),
    "south_pacific": (1172, 502),
    "indian_ocean": (802, 528),
}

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


def contact_sheet() -> None:
    files = sorted(PIECES.glob("*.png"))
    cols = 6
    cell_w, cell_h = 180, 150
    rows = (len(files) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell_w, rows * cell_h), (36, 36, 40, 255))
    draw = ImageDraw.Draw(sheet)
    for i, path in enumerate(files):
        sprite = Image.open(path).convert("RGBA")
        sprite.thumbnail((cell_w - 16, cell_h - 28))
        x = (i % cols) * cell_w + (cell_w - sprite.width) // 2
        y = (i // cols) * cell_h + 8
        sheet.paste(sprite, (x, y), sprite)
        draw.text(((i % cols) * cell_w + 6, (i // cols) * cell_h + cell_h - 16), path.stem, fill=(220, 220, 220))
    DEBUG.mkdir(parents=True, exist_ok=True)
    sheet.save(DEBUG / "audit-pieces.png")


def main() -> None:
    errors: list[str] = []
    board = Image.open(BOARD).convert("RGB")
    if board.size != (1344, 756):
        errors.append(f"board size {board.size}")
    source = np.array(Image.open(SOURCE_MAP).convert("RGB"))
    current = np.array(board)
    logo = current[52:118, 286:448]
    if logo.mean() < 40:
        errors.append("logo plate still dark")
    # Original plaque is darker than the covered ocean/title.
    src_logo = source[43:139, 275:559]
    if src_logo.mean() > 120:
        errors.append("source logo region was not the dark plaque")

    missing = [name for name in REQUIRED if not (PIECES / f"{name}.png").exists()]
    if missing:
        errors.append("missing pieces: " + ", ".join(missing))
    for path in sorted(PIECES.glob("*.png")):
        problem = piece_report(path)
        if problem:
            errors.append(problem)

    overlay = board.copy()
    draw = ImageDraw.Draw(overlay)
    for name, (x, y) in ANCHORS.items():
        color = (255, 60, 60) if name in SEA else (255, 220, 40)
        draw.ellipse((x - 5, y - 5, x + 5, y + 5), outline=color, width=2)
        draw.text((x + 6, y - 8), name, fill=color)
    DEBUG.mkdir(parents=True, exist_ok=True)
    overlay.save(DEBUG / "audit-anchors.png")
    contact_sheet()

    if errors:
        print("FAIL")
        for item in errors:
            print(" -", item)
        raise SystemExit(1)
    print("OK", len(list(PIECES.glob('*.png'))), "pieces")


if __name__ == "__main__":
    main()
