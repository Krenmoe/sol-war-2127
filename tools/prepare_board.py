#!/usr/bin/env python3
"""Print an original World War 2027 board whose territories match the game regions.

Country outlines come from Natural Earth 50m data in
src/SolWar.Game/Content/Map/countries.geojson. Countries are merged into the
game's land territories, and the oceans are split into the six sea zones.
"""
from __future__ import annotations

import json
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
GEOJSON = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "countries.geojson"
OUT = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "board.png"
ANCHORS_OUT = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "anchors.json"
REGIONS_OUT = ROOT / "src" / "SolWar.Game" / "Content" / "Map" / "board_regions.png"

W, H = 2688, 1512
LAT_MAX, LAT_MIN = 84.0, -56.0
MAP = (46, 92, 2642, 1468)  # left, top, right, bottom

LAND_REGIONS = [
    "washington", "canada", "mexico", "latin_america", "united_kingdom", "scandinavia",
    "western_europe", "eastern_nato", "belarus", "west_africa", "east_africa", "middle_east",
    "iran", "russia_west", "russia_east", "central_asia", "pakistan", "india", "beijing",
    "north_korea", "south_korea", "japan", "taiwan", "philippines", "southeast_asia", "australia",
]
SEA_REGIONS = [
    "north_atlantic", "north_sea", "mediterranean", "north_pacific", "south_pacific", "indian_ocean",
]

LABELS = {
    "washington": "United States",
    "canada": "Canada",
    "mexico": "Mexico",
    "latin_america": "Latin America",
    "united_kingdom": "United Kingdom",
    "scandinavia": "Scandinavia",
    "western_europe": "Western Europe",
    "eastern_nato": "Eastern NATO",
    "belarus": "Belarus",
    "west_africa": "West Africa",
    "east_africa": "East Africa",
    "middle_east": "Middle East",
    "iran": "Iran",
    "russia_west": "Western Russia",
    "russia_east": "Eastern Russia",
    "central_asia": "Central Asia",
    "pakistan": "Pakistan",
    "india": "India",
    "beijing": "China",
    "north_korea": "North Korea",
    "south_korea": "South Korea",
    "japan": "Japan",
    "taiwan": "Taiwan",
    "philippines": "Philippines",
    "southeast_asia": "Southeast Asia",
    "australia": "Australia",
    "north_atlantic": "North Atlantic",
    "north_sea": "North Sea",
    "mediterranean": "Mediterranean",
    "north_pacific": "North Pacific",
    "south_pacific": "South Pacific",
    "indian_ocean": "Indian Ocean",
}

INCOME = {
    "washington": 10, "canada": 4, "mexico": 2, "latin_america": 3, "united_kingdom": 5,
    "north_sea": 1, "scandinavia": 3, "western_europe": 6, "eastern_nato": 4, "belarus": 2,
    "mediterranean": 1, "west_africa": 2, "east_africa": 2, "middle_east": 3, "iran": 4,
    "russia_west": 6, "russia_east": 4, "central_asia": 3, "pakistan": 3, "india": 5,
    "beijing": 10, "north_korea": 2, "south_korea": 4, "japan": 5, "taiwan": 3,
    "philippines": 2, "southeast_asia": 3, "australia": 4, "north_atlantic": 1,
    "north_pacific": 1, "south_pacific": 1, "indian_ocean": 1,
}

MARITIME = {
    "washington", "canada", "united_kingdom", "western_europe", "japan", "south_korea",
    "australia", "philippines", "taiwan", "scandinavia", "eastern_nato",
    "north_atlantic", "north_pacific",
}
AXIS = {
    "beijing", "russia_west", "russia_east", "iran", "north_korea", "central_asia",
    "belarus", "north_sea",
}
CAPITALS = {"washington", "beijing"}

LATIN_AMERICA = {
    "GTM", "BLZ", "SLV", "HND", "NIC", "CRI", "PAN", "CUB", "JAM", "HTI", "DOM", "PRI", "BHS",
    "COL", "VEN", "GUY", "SUR", "ECU", "PER", "BRA", "BOL", "PRY", "CHL", "ARG", "URY", "TTO",
    "BRB", "GRD", "LCA", "VCT", "ATG", "DMA", "KNA", "ABW", "CUW", "SXM", "CYM", "TCA", "VIR",
    "VGB", "AIA", "MSR", "BLM", "MAF", "GLP", "MTQ", "FLK",
}
SCANDINAVIA = {"NOR", "SWE", "FIN", "DNK", "ISL", "FRO", "ALD"}
WESTERN_EUROPE = {
    "FRA", "DEU", "BEL", "NLD", "LUX", "CHE", "AUT", "ITA", "ESP", "PRT", "AND", "MCO", "SMR",
    "VAT", "LIE", "MLT", "GRC", "CYP", "CYN",
}
EASTERN_NATO = {
    "POL", "CZE", "SVK", "HUN", "ROU", "BGR", "EST", "LVA", "LTU", "SVN", "HRV", "BIH", "SRB",
    "MNE", "MKD", "ALB", "KOS", "UKR", "MDA",
}
CENTRAL_ASIA = {"KAZ", "UZB", "TKM", "KGZ", "TJK", "MNG"}
MIDDLE_EAST = {
    "TUR", "SYR", "LBN", "ISR", "PSX", "JOR", "IRQ", "KWT", "SAU", "BHR", "QAT", "ARE", "OMN",
    "YEM", "GEO", "ARM", "AZE",
}
SOUTHEAST_ASIA = {"MMR", "THA", "LAO", "KHM", "VNM", "MYS", "SGP", "IDN", "BRN", "TLS"}
WEST_AFRICA = {
    "MAR", "DZA", "TUN", "LBY", "MRT", "MLI", "NER", "SEN", "GMB", "GNB", "GIN", "SLE", "LBR",
    "CIV", "GHA", "TGO", "BEN", "NGA", "CMR", "TCD", "CAF", "COG", "GAB", "GNQ", "STP", "CPV",
    "SAH", "BFA",
}
AFRICA = {
    "EGY", "SDN", "SDS", "ERI", "DJI", "ETH", "SOM", "SOL", "KEN", "UGA", "RWA", "BDI", "TZA",
    "COD", "AGO", "ZMB", "MWI", "MOZ", "ZWE", "BWA", "NAM", "ZAF", "LSO", "SWZ", "MDG", "COM",
    "MUS", "SYC", "ESH",
}

SEA_SEEDS = {
    "north_atlantic": (40.0, -40.0),
    "north_pacific": (32.0, 168.0),
    "south_pacific": (-18.0, 175.0),
    "indian_ocean": (-12.0, 78.0),
}

# Nudge crowded labels off the piece anchors.
LABEL_NUDGE = {
    "united_kingdom": (-18, -28),
    "north_sea": (36, -22),
    "belarus": (8, -22),
    "north_korea": (28, -18),
    "south_korea": (34, 16),
    "taiwan": (28, 8),
    "japan": (22, -8),
    "philippines": (26, 10),
    "scandinavia": (10, -16),
    "mexico": (-8, 18),
    "south_pacific": (-70, -18),
    "north_pacific": (-40, -18),
}


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    name = "LiberationSerif-Bold.ttf" if bold else "LiberationSans-Bold.ttf"
    path = Path("/usr/share/fonts/truetype/liberation") / name
    if path.exists():
        return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def project(lon: float, lat: float) -> tuple[float, float]:
    left, top, right, bottom = MAP
    x = left + (lon + 180.0) / 360.0 * (right - left)
    y = top + (LAT_MAX - lat) / (LAT_MAX - LAT_MIN) * (bottom - top)
    return x, y


def unproject(x: float, y: float) -> tuple[float, float]:
    left, top, right, bottom = MAP
    lon = (x - left) / (right - left) * 360.0 - 180.0
    lat = LAT_MAX - (y - top) / (bottom - top) * (LAT_MAX - LAT_MIN)
    return lon, lat


def region_for(adm: str, lat: float, lon: float) -> str | None:
    if adm in {"ATA", "ATF", "HMD", "SGS"}:
        return None
    if adm == "USA":
        return "washington"
    if adm in {"CAN", "GRL"}:
        return "canada"
    if adm == "MEX":
        return "mexico"
    if adm == "RUS":
        return "russia_west" if lon < 90 else "russia_east"
    if adm in {"CHN", "HKG", "MAC"}:
        return "beijing"
    if adm == "TWN":
        return "taiwan"
    if adm == "PRK":
        return "north_korea"
    if adm == "KOR":
        return "south_korea"
    if adm == "JPN":
        return "japan"
    if adm == "PHL":
        return "philippines"
    if adm in {"AUS", "NZL", "PNG"}:
        return "australia"
    if adm in {"IND", "LKA", "NPL", "BTN", "BGD"}:
        return "india"
    if adm in {"PAK", "AFG"}:
        return "pakistan"
    if adm == "IRN":
        return "iran"
    if adm == "BLR":
        return "belarus"
    if adm in {"GBR", "IRL", "IMN", "JEY", "GGY"}:
        return "united_kingdom"
    if adm in LATIN_AMERICA:
        return "latin_america"
    if adm in SCANDINAVIA:
        return "scandinavia"
    if adm in WESTERN_EUROPE:
        return "western_europe"
    if adm in EASTERN_NATO:
        return "eastern_nato"
    if adm in CENTRAL_ASIA:
        return "central_asia"
    if adm in MIDDLE_EAST:
        return "middle_east"
    if adm in SOUTHEAST_ASIA:
        return "southeast_asia"
    if adm in WEST_AFRICA or (adm in AFRICA and lon < 20):
        return "west_africa"
    if adm in AFRICA:
        return "east_africa"
    return None


def sea_for(lat: float, lon: float) -> str:
    if 50 <= lat <= 62 and -5 <= lon <= 13:
        return "north_sea"
    if 30 <= lat <= 46 and -6 <= lon <= 36:
        return "mediterranean"
    best = "north_atlantic"
    best_d = 1e9
    for sea_id, (slat, slon) in SEA_SEEDS.items():
        dlon = abs(lon - slon)
        dlon = min(dlon, 360 - dlon)
        d = (lat - slat) ** 2 + dlon ** 2
        if d < best_d:
            best_d = d
            best = sea_id
    return best


def split_ring(coords: list[list[float]]) -> list[list[tuple[float, float]]]:
    rings: list[list[tuple[float, float]]] = [[]]
    prev = None
    for lon, lat in coords:
        if prev is not None and abs(lon - prev) > 180:
            rings.append([])
        rings[-1].append((lon, lat))
        prev = lon
    return [ring for ring in rings if len(ring) >= 3]


def polygons(geometry: dict) -> list[list[list[tuple[float, float]]]]:
    kind = geometry["type"]
    coords = geometry["coordinates"]
    raw = [coords] if kind == "Polygon" else coords if kind == "MultiPolygon" else []
    out = []
    for poly in raw:
        rings = []
        for ring in poly:
            rings.extend(split_ring(ring))
        if rings:
            out.append(rings)
    return out


def draw_poly(mask: np.ndarray, rings: list[list[tuple[float, float]]], value: int) -> None:
    pts = []
    for ring in rings:
        arr = np.array([project(lon, lat) for lon, lat in ring], dtype=np.int32)
        if len(arr) >= 3:
            pts.append(arr)
    if not pts:
        return
    cv2.fillPoly(mask, [pts[0]], value)
    for hole in pts[1:]:
        cv2.fillPoly(mask, [hole], 0)


def land_color(region_id: str) -> tuple[int, int, int]:
    if region_id in MARITIME:
        return (78, 112, 142)
    if region_id in AXIS:
        return (158, 82, 70)
    palette = {
        "mexico": (176, 158, 104),
        "latin_america": (150, 148, 92),
        "west_africa": (168, 142, 88),
        "east_africa": (154, 138, 86),
        "middle_east": (170, 146, 96),
        "pakistan": (162, 140, 98),
        "india": (148, 150, 96),
        "southeast_asia": (156, 144, 90),
    }
    return palette.get(region_id, (164, 146, 100))


def sea_color(region_id: str) -> tuple[int, int, int]:
    return {
        "north_atlantic": (58, 102, 130),
        "north_sea": (50, 94, 122),
        "mediterranean": (54, 110, 128),
        "north_pacific": (46, 90, 122),
        "south_pacific": (42, 86, 118),
        "indian_ocean": (48, 98, 126),
    }[region_id]


def parchment() -> np.ndarray:
    img = np.zeros((H, W, 3), np.uint8)
    img[:] = (214, 200, 168)
    rng = np.random.default_rng(2027)
    noise = rng.integers(-10, 11, (H, W, 1), dtype=np.int16)
    img = np.clip(img.astype(np.int16) + noise, 0, 255).astype(np.uint8)
    return img


def rasterize() -> tuple[np.ndarray, np.ndarray, dict[str, tuple[int, int]]]:
    ids = {name: i + 1 for i, name in enumerate(LAND_REGIONS + SEA_REGIONS)}
    region = np.zeros((H, W), np.int16)
    rgb = parchment()

    data = json.loads(GEOJSON.read_text())
    unmapped: set[str] = set()
    land_mask = np.zeros((H, W), np.uint8)

    for feature in data["features"]:
        props = feature.get("properties") or {}
        adm = props.get("ADM0_A3") or props.get("ISO_A3") or ""
        for rings in polygons(feature["geometry"]):
            mask = np.zeros((H, W), np.uint8)
            draw_poly(mask, rings, 1)
            if not mask.any():
                continue
            ys, xs = np.where(mask == 1)
            # Split Russia by longitude after projecting.
            if adm == "RUS":
                for y, x in zip(ys, xs):
                    lon, lat = unproject(x, y)
                    rid = region_for(adm, lat, lon)
                    if rid:
                        region[y, x] = ids[rid]
                        land_mask[y, x] = 1
                continue
            lon, lat = unproject(float(xs.mean()), float(ys.mean()))
            rid = region_for(adm, lat, lon)
            if rid is None:
                unmapped.add(adm)
                land_mask[mask == 1] = 1
                continue
            region[mask == 1] = ids[rid]
            land_mask[mask == 1] = 1

    if unmapped:
        print("unmapped", sorted(unmapped))

    # Give leftover islands to the nearest game land territory.
    leftover = (land_mask == 1) & (region == 0)
    if leftover.any():
        land_ids = np.array([ids[n] for n in LAND_REGIONS], np.int16)
        work = region.copy()
        remain = leftover.copy()
        for _ in range(160):
            if not remain.any():
                break
            progressed = False
            for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)):
                shifted = np.roll(np.roll(work, dy, axis=0), dx, axis=1)
                take = remain & np.isin(shifted, land_ids)
                if take.any():
                    work[take] = shifted[take]
                    remain[take] = False
                    progressed = True
            if not progressed:
                break
        region = work

    left, top, right, bottom = MAP
    ys, xs = np.mgrid[top:bottom, left:right]
    lon = (xs + 0.5 - left) / (right - left) * 360.0 - 180.0
    lat = LAT_MAX - (ys + 0.5 - top) / (bottom - top) * (LAT_MAX - LAT_MIN)
    sea_ids = np.full(lon.shape, ids["north_atlantic"], np.int16)
    best = np.full(lon.shape, 1e9, np.float32)
    for sea_id, (slat, slon) in SEA_SEEDS.items():
        dlon = np.abs(lon - slon)
        dlon = np.minimum(dlon, 360.0 - dlon)
        dist = (lat - slat) ** 2 + dlon ** 2
        take = dist < best
        sea_ids[take] = ids[sea_id]
        best[take] = dist[take]
    sea_ids[(lat >= 50) & (lat <= 62) & (lon >= -5) & (lon <= 13)] = ids["north_sea"]
    sea_ids[(lat >= 30) & (lat <= 46) & (lon >= -6) & (lon <= 36)] = ids["mediterranean"]
    water = land_mask[top:bottom, left:right] == 0
    region[top:bottom, left:right][water] = sea_ids[water]

    # Paint fills with a light paper grain.
    rng = np.random.default_rng(77)
    grain = rng.integers(-7, 8, (H, W), dtype=np.int16)
    id_to_name = {v: k for k, v in ids.items()}
    for rid, idx in ids.items():
        sel = region == idx
        base = np.array(land_color(rid) if rid in LAND_REGIONS else sea_color(rid), np.int16)
        painted = np.clip(base + grain[sel, None], 0, 255).astype(np.uint8)
        rgb[sel] = painted

    # Thin country texture is skipped; game-region borders are the readable lines.
    border = np.zeros((H, W), np.uint8)
    border[1:-1, 1:-1] = (
        (region[1:-1, 1:-1] != region[1:-1, :-2])
        | (region[1:-1, 1:-1] != region[1:-1, 2:])
        | (region[1:-1, 1:-1] != region[:-2, 1:-1])
        | (region[1:-1, 1:-1] != region[2:, 1:-1])
    ) & (region[1:-1, 1:-1] > 0)
    kernel = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3))
    thick = cv2.dilate(border, kernel, iterations=1)
    rgb[thick == 1] = (42, 32, 24)

    # Coast emphasis: land next to sea gets a slightly heavier edge.
    coast = np.zeros((H, W), np.uint8)
    land = np.isin(region, [ids[n] for n in LAND_REGIONS])
    sea = np.isin(region, [ids[n] for n in SEA_REGIONS])
    coast[1:-1, 1:-1] = land[1:-1, 1:-1] & (
        sea[1:-1, :-2] | sea[1:-1, 2:] | sea[:-2, 1:-1] | sea[2:, 1:-1]
    )
    rgb[coast == 1] = (28, 24, 20)

    anchors: dict[str, tuple[int, int]] = {}
    for name, idx in ids.items():
        ys, xs = np.where(region == idx)
        if len(xs) == 0:
            raise SystemExit(f"region {name} has no pixels")
        cx, cy = int(xs.mean()), int(ys.mean())
        # Keep the anchor inside the region if the centroid falls outside.
        if region[cy, cx] != idx:
            d = (xs - cx) ** 2 + (ys - cy) ** 2
            i = int(np.argmin(d))
            cx, cy = int(xs[i]), int(ys[i])
        anchors[name] = (cx, cy)

    # Sea zones wrap the map edge, so seed the piece anchors in open water.
    for name, (slat, slon) in {
        "north_atlantic": (38.0, -42.0),
        "north_pacific": (30.0, 158.0),
        "south_pacific": (-18.0, 168.0),
        "indian_ocean": (-18.0, 78.0),
        "north_sea": (56.5, 3.0),
        "mediterranean": (36.0, 16.0),
        "canada": (56.0, -96.0),
        "washington": (39.5, -98.0),
        "russia_east": (62.0, 120.0),
        "beijing": (35.0, 104.0),
        "latin_america": (-12.0, -58.0),
        "australia": (-25.0, 134.0),
    }.items():
        x, y = project(slon, slat)
        cx, cy = int(x), int(y)
        idx = ids[name]
        if 0 <= cx < W and 0 <= cy < H and region[cy, cx] == idx:
            anchors[name] = (cx, cy)
        else:
            ys, xs = np.where(region == idx)
            d = (xs - cx) ** 2 + (ys - cy) ** 2
            i = int(np.argmin(d))
            anchors[name] = (int(xs[i]), int(ys[i]))

    return rgb, region, anchors


def draw_star(draw: ImageDraw.ImageDraw, x: int, y: int, r: int = 11) -> None:
    pts = []
    for i in range(10):
        ang = -np.pi / 2 + i * np.pi / 5
        rad = r if i % 2 == 0 else r * 0.42
        pts.append((x + rad * np.cos(ang), y + rad * np.sin(ang)))
    draw.polygon(pts, fill=(236, 214, 120), outline=(72, 52, 24))


def decorate(rgb: np.ndarray, anchors: dict[str, tuple[int, int]]) -> Image.Image:
    image = Image.fromarray(rgb, "RGB")
    draw = ImageDraw.Draw(image)
    # Frame
    draw.rectangle((8, 8, W - 9, H - 9), outline=(78, 58, 36), width=6)
    draw.rectangle((18, 18, W - 19, H - 19), outline=(122, 96, 62), width=2)
    draw.rectangle(MAP, outline=(48, 38, 28), width=3)

    # Title plate
    plate = (48, 28, 430, 82)
    draw.rounded_rectangle(plate, radius=8, fill=(28, 58, 92), outline=(18, 36, 58), width=2)
    draw.text((68, 40), "WORLD WAR 2027", fill=(232, 236, 238), font=font(28, bold=True))

    # Legend
    legend = (2140, 28, 2638, 82)
    draw.rounded_rectangle(legend, radius=8, fill=(232, 222, 196), outline=(78, 58, 36), width=2)
    draw.rectangle((2160, 44, 2184, 66), fill=(78, 112, 142), outline=(42, 32, 24))
    draw.text((2192, 44), "Maritime", fill=(36, 28, 20), font=font(16))
    draw.rectangle((2300, 44, 2324, 66), fill=(158, 82, 70), outline=(42, 32, 24))
    draw.text((2332, 44), "Axis", fill=(36, 28, 20), font=font(16))
    draw.rectangle((2410, 44, 2434, 66), fill=(164, 146, 100), outline=(42, 32, 24))
    draw.text((2442, 44), "Neutral", fill=(36, 28, 20), font=font(16))

    # Compass
    cx, cy = 2528, 1360
    draw.ellipse((cx - 34, cy - 34, cx + 34, cy + 34), outline=(48, 38, 28), width=2)
    draw.polygon([(cx, cy - 30), (cx - 8, cy + 6), (cx + 8, cy + 6)], fill=(92, 48, 40))
    draw.polygon([(cx, cy + 30), (cx - 8, cy - 6), (cx + 8, cy - 6)], fill=(48, 58, 72))
    draw.text((cx - 6, cy - 52), "N", fill=(36, 28, 20), font=font(16, bold=True))

    label_font = font(18)
    small_font = font(14)
    sea_font = font(16)
    for name, (x, y) in anchors.items():
        dx, dy = LABEL_NUDGE.get(name, (0, -22))
        text = LABELS[name]
        use = sea_font if name in SEA_REGIONS else (small_font if name in {"belarus", "taiwan", "north_korea", "south_korea", "north_sea"} else label_font)
        bbox = draw.textbbox((0, 0), text, font=use)
        tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
        tx, ty = x + dx - tw // 2, y + dy - th // 2
        # Soft plate so labels stay readable on both land and sea.
        pad = 3
        fill = (232, 224, 204) if name not in SEA_REGIONS else (214, 226, 232)
        draw.rounded_rectangle((tx - pad, ty - pad, tx + tw + pad, ty + th + pad), radius=3, fill=fill)
        draw.text((tx, ty), text, fill=(28, 24, 20), font=use)
        income = str(INCOME[name])
        ib = draw.textbbox((0, 0), income, font=small_font)
        iw = ib[2] - ib[0]
        ix, iy = x - iw // 2, y + 8
        draw.ellipse((x - 11, y + 4, x + 11, y + 26), fill=(236, 228, 206), outline=(62, 48, 32))
        draw.text((ix, iy), income, fill=(28, 24, 20), font=small_font)
        if name in CAPITALS:
            draw_star(draw, x, y - 8)

    draw.text((56, 1474), "Land territories follow the game regions. Sea zones hold naval and air pieces.", fill=(62, 48, 32), font=font(14))
    return image


def main() -> None:
    rgb, region, anchors = rasterize()
    board = decorate(rgb, anchors)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    board.save(OUT)
    names = LAND_REGIONS + SEA_REGIONS
    index = np.zeros(region.shape, np.uint8)
    for i, name in enumerate(names, start=1):
        index[region == i] = i
    Image.fromarray(index, "L").save(REGIONS_OUT)
    ANCHORS_OUT.write_text(json.dumps({
        "width": W,
        "height": H,
        "regions": names,
        "anchors": {k: list(v) for k, v in anchors.items()},
    }, indent=2) + "\n")
    print("wrote", OUT, board.size)
    for name, (x, y) in anchors.items():
        print(f"{name:16} {x:4} {y:4}")


if __name__ == "__main__":
    main()
