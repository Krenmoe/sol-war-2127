#!/usr/bin/env python3
"""Build the game board from the uploaded map and cover the third-party logo."""
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "assets" / "source" / "map.webp"
OUT = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "board.png"

# Dark plaque on the uploaded 1344x756 sheet.
LOGO = (268, 38, 568, 146)


def cover_logo(rgb: np.ndarray) -> np.ndarray:
    mask = np.zeros(rgb.shape[:2], np.uint8)
    x0, y0, x1, y1 = LOGO
    mask[y0:y1, x0:x1] = 255
    # Keep Greenland and the turn track out of the fill.
    mask[:36, :] = 0
    filled = cv2.inpaint(rgb, mask, 7, cv2.INPAINT_TELEA)
    return filled


def stamp_title(rgb: np.ndarray) -> Image.Image:
    image = Image.fromarray(rgb, "RGB")
    draw = ImageDraw.Draw(image)
    plate = (286, 52, 448, 118)
    draw.rounded_rectangle(plate, radius=8, fill=(28, 58, 92), outline=(18, 36, 58), width=2)
    try:
        font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 18)
    except OSError:
        font = ImageFont.load_default()
    draw.text((304, 74), "WORLD WAR 2027", fill=(226, 232, 236), font=font)
    return image


def main() -> None:
    source = np.array(Image.open(SRC).convert("RGB"))
    if source.shape[1] != 1344 or source.shape[0] != 756:
        raise SystemExit(f"unexpected map size {source.shape}")
    board = stamp_title(cover_logo(source))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    board.save(OUT)
    print("wrote", OUT, board.size)


if __name__ == "__main__":
    main()
