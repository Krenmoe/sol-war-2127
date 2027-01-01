#!/usr/bin/env python3
"""Cut transparent miniatures from the uploaded piece sheet.

Each job names one sculpt on assets/source/pieces.webp and writes
src/SolWar.Game/Content/Pieces/<name>.png. Overlapping sea sculpts also
get a polygon so a neighbor is not kept.
"""
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw
from rembg import remove

ROOT = Path(__file__).resolve().parents[1]
SHEET = ROOT / "assets" / "source" / "pieces.webp"
OUT = ROOT / "src" / "SolWar.Game" / "Content" / "Pieces"

# box = (left, top, right, bottom) on the 1344x756 sheet.
# poly = optional sheet-pixel outline of the intended sculpt.
JOBS: dict[str, dict] = {
    "satellite": {"box": (178, 74, 302, 182)},
    "platform": {"box": (386, 84, 476, 184)},
    "shuttle": {"box": (566, 86, 680, 190)},
    "spacefighter": {"box": (788, 62, 868, 188)},
    "robot": {"box": (358, 194, 460, 292)},
    "apc": {"box": (552, 214, 638, 288)},
    "drone": {"box": (1066, 202, 1176, 278)},
    "fighter_gray": {"box": (126, 298, 248, 398)},
    "fighter_m": {"box": (236, 296, 360, 396)},
    "bomber_m": {"box": (360, 298, 536, 388)},
    "bomber_a": {"box": (502, 298, 666, 390)},
    "heli": {"box": (792, 298, 914, 398)},
    "airdrone": {"box": (1006, 302, 1124, 390)},
    "tank_m": {"box": (56, 414, 182, 520)},
    "tank_a": {"box": (468, 412, 582, 518)},
    "sam_m": {"box": (552, 404, 668, 512)},
    "sam_a": {
        "box": (666, 406, 774, 520),
        "poly": [
            (672, 430), (690, 412), (722, 410), (748, 424), (768, 456),
            (770, 492), (752, 514), (718, 516), (688, 500), (670, 470),
        ],
    },
    "arty_a": {"box": (856, 404, 960, 524)},
    "inf_m": {"box": (1044, 404, 1148, 524)},
    "inf_a": {"box": (1146, 404, 1250, 524)},
    "carrier": {
        "box": (168, 544, 338, 678),
        "poly": [
            (176, 662), (188, 642), (214, 612), (246, 578), (278, 556),
            (308, 546), (330, 550), (334, 568), (318, 596), (292, 628),
            (258, 658), (226, 674), (196, 674), (178, 668),
        ],
    },
    "destroyer_m": {
        "box": (346, 546, 456, 656),
        "poly": [
            (352, 572), (364, 554), (388, 548), (412, 556), (432, 582),
            (448, 616), (442, 642), (418, 650), (392, 642), (368, 620),
            (352, 594),
        ],
    },
    "destroyer_a": {"box": (576, 550, 690, 686)},
    "sub_a": {
        "box": (838, 546, 922, 656),
        "poly": [
            (846, 560), (862, 548), (884, 556), (904, 586), (918, 618),
            (912, 646), (890, 650), (868, 632), (850, 604), (842, 578),
        ],
    },
    "hover": {"box": (986, 562, 1108, 666)},
}

KEEP_GROUP = {"inf_m", "inf_a"}

DERIVED = {
    "satellite_a": ("satellite", "axis"),
    "platform_a": ("platform", "axis"),
    "shuttle_a": ("shuttle", "axis"),
    "spacefighter_a": ("spacefighter", "axis"),
    "robot_a": ("robot", "axis"),
    "drone_a": ("drone", "axis"),
    "airdrone_a": ("airdrone", "axis"),
    "fighter_a": ("fighter_m", "axis"),
    "carrier_a": ("carrier", "axis"),
    "sub_m": ("sub_a", "maritime"),
    "arty_m": ("arty_a", "maritime"),
}


def largest_components(rgba: Image.Image, keep_group: bool) -> Image.Image:
    arr = np.array(rgba)
    mask = (arr[:, :, 3] > 24).astype(np.uint8)
    count, labels, stats, _ = cv2.connectedComponentsWithStats(mask, connectivity=8)
    if count <= 1:
        return rgba
    areas = [(i, int(stats[i, cv2.CC_STAT_AREA])) for i in range(1, count)]
    areas.sort(key=lambda item: item[1], reverse=True)
    if keep_group:
        thresh = max(40, areas[0][1] * 0.18)
        keep = {i for i, area in areas if area >= thresh}
    else:
        keep = {areas[0][0]}
    cleaned = arr.copy()
    cleaned[~np.isin(labels, list(keep)), 3] = 0
    return Image.fromarray(cleaned, "RGBA")


def trim(rgba: Image.Image, pad: int = 4) -> Image.Image:
    bbox = rgba.getbbox()
    if bbox is None:
        return rgba
    left, top, right, bottom = bbox
    return rgba.crop((
        max(0, left - pad),
        max(0, top - pad),
        min(rgba.width, right + pad),
        min(rgba.height, bottom + pad),
    ))


def tint(rgba: Image.Image, faction: str) -> Image.Image:
    arr = np.array(rgba).astype(np.float32)
    rgb = arr[:, :, :3]
    lum = 0.30 * rgb[:, :, 0] + 0.59 * rgb[:, :, 1] + 0.11 * rgb[:, :, 2]
    if faction == "axis":
        tinted = np.stack([np.clip(lum * 1.18, 0, 255), lum * 0.42, lum * 0.40], axis=-1)
    else:
        tinted = np.stack([lum * 0.42, lum * 0.62, np.clip(lum * 1.18, 0, 255)], axis=-1)
    arr[:, :, :3] = tinted * 0.78 + rgb * 0.22
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def extract(sheet: Image.Image, name: str, job: dict) -> Image.Image:
    box = job["box"]
    crop = sheet.crop(box)
    scale = 3
    big = crop.resize((crop.width * scale, crop.height * scale), Image.Resampling.LANCZOS)
    cut = remove(big)
    if not isinstance(cut, Image.Image):
        cut = Image.open(cut).convert("RGBA")
    else:
        cut = cut.convert("RGBA")
    if "poly" in job:
        mask = Image.new("L", cut.size, 0)
        draw = ImageDraw.Draw(mask)
        poly = [((x - box[0]) * scale, (y - box[1]) * scale) for x, y in job["poly"]]
        draw.polygon(poly, fill=255)
        arr = np.array(cut)
        arr[:, :, 3] = (arr[:, :, 3].astype(np.uint16) * np.array(mask) // 255).astype(np.uint8)
        cut = Image.fromarray(arr, "RGBA")
    cut = largest_components(cut, name in KEEP_GROUP)
    return trim(cut)


def main() -> None:
    sheet = Image.open(SHEET).convert("RGB")
    if sheet.size != (1344, 756):
        raise SystemExit(f"unexpected sheet size {sheet.size}")
    OUT.mkdir(parents=True, exist_ok=True)
    sprites: dict[str, Image.Image] = {}
    for name, job in JOBS.items():
        print("extract", name, flush=True)
        sprites[name] = extract(sheet, name, job)
        sprites[name].save(OUT / f"{name}.png")
    for name, (src, faction) in DERIVED.items():
        tinted = tint(sprites[src], faction)
        tinted.save(OUT / f"{name}.png")
        print("tint", name, flush=True)
    print("done", len(list(OUT.glob("*.png"))))


if __name__ == "__main__":
    main()
