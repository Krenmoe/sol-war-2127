using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SolWar.Core;

namespace SolWar.Game.Rendering;

/// <summary>
/// World board. When the printed region map is loaded, territory anchors sit on
/// that artwork. Otherwise the fallback atlas uses an equirectangular projection.
/// </summary>
public static class WorldMap
{
    public const int Left = 132;
    public const int Top = 152;
    public const int Width = 1216;
    public const int Height = 684;
    public static int BoardPixelsW { get; private set; } = 2688;
    public static int BoardPixelsH { get; private set; } = 1512;

    public static Vector2 Project(float lat, float lon)
    {
        var x = Left + (lon + 180f) / 360f * Width;
        var y = Top + (90f - lat) / 180f * Height;
        return new Vector2(x, y);
    }

    public static float Zoom { get; private set; } = 1f;
    public static Vector2 Focus { get; private set; } = new(Left + Width / 2f, Top + Height / 2f);
    public static MapAtlas? Atlas { get; set; }
    public static Texture2D? Board { get; set; }
    private static byte[]? _regionMask;
    private static string[] _regionNames = [];
    private static int _regionMaskW;
    private static int _regionMaskH;

    public static Vector2 MapCenter => new(Left + Width / 2f, Top + Height / 2f);

    public static Rectangle MapBounds => new(Left, Top, Width, Height);

    public static Vector2 WorldPoint(RegionDef region)
    {
        if (region.Kind == RegionKind.Orbit)
        {
            return OrbitSlot(region.Id);
        }

        if (Board is not null && BoardAnchors.TryGetValue(region.Id, out var px))
        {
            return new Vector2(
                Left + px.X / BoardPixelsW * Width,
                Top + px.Y / BoardPixelsH * Height);
        }

        return region.Lat != 0 || region.Lon != 0
            ? Project(region.Lat, region.Lon)
            : new Vector2(Left + region.MapX * Width, Top + region.MapY * Height);
    }

    public static string? HitBoard(Vector2 screen)
    {
        if (!MapBounds.Contains(screen))
        {
            return null;
        }

        if (_regionMask is not null && _regionNames.Length > 0)
        {
            var world = ToWorld(screen);
            var u = (world.X - Left) / Width;
            var v = (world.Y - Top) / Height;
            var x = Math.Clamp((int)(u * _regionMaskW), 0, _regionMaskW - 1);
            var y = Math.Clamp((int)(v * _regionMaskH), 0, _regionMaskH - 1);
            var idx = _regionMask[y * _regionMaskW + x];
            if (idx > 0 && idx <= _regionNames.Length)
            {
                return _regionNames[idx - 1];
            }
        }

        string? best = null;
        var bestD = float.MaxValue;
        foreach (var region in Catalog.Regions)
        {
            if (region.Kind == RegionKind.Orbit)
            {
                continue;
            }

            var d = Vector2.DistanceSquared(Project(region), screen);
            if (d < bestD)
            {
                bestD = d;
                best = region.Id;
            }
        }

        return best;
    }

    public static void LoadBoardMeta(string mapDir, GraphicsDevice gd)
    {
        var anchorsPath = Path.Combine(mapDir, "anchors.json");
        if (File.Exists(anchorsPath))
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(anchorsPath));
            var root = doc.RootElement;
            if (root.TryGetProperty("width", out var width))
            {
                BoardPixelsW = width.GetInt32();
            }

            if (root.TryGetProperty("height", out var height))
            {
                BoardPixelsH = height.GetInt32();
            }

            if (root.TryGetProperty("regions", out var regions))
            {
                _regionNames = regions.EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
            }

            if (root.TryGetProperty("anchors", out var anchors))
            {
                foreach (var item in anchors.EnumerateObject())
                {
                    var xy = item.Value.EnumerateArray().Select(e => e.GetSingle()).ToArray();
                    if (xy.Length >= 2)
                    {
                        BoardAnchors[item.Name] = new Vector2(xy[0], xy[1]);
                    }
                }
            }
        }

        var maskPath = Path.Combine(mapDir, "board_regions.png");
        if (!File.Exists(maskPath))
        {
            return;
        }

        using var stream = File.OpenRead(maskPath);
        using var tex = Texture2D.FromStream(gd, stream);
        var pixels = new Color[tex.Width * tex.Height];
        tex.GetData(pixels);
        _regionMaskW = tex.Width;
        _regionMaskH = tex.Height;
        _regionMask = new byte[pixels.Length];
        for (var i = 0; i < pixels.Length; i++)
        {
            _regionMask[i] = pixels[i].R;
        }
    }

    public static Vector2 Project(RegionDef region)
    {
        var world = WorldPoint(region);
        return region.Kind == RegionKind.Orbit ? world : ToScreen(world);
    }

    public static Vector2 ToScreen(Vector2 world) => MapCenter + (world - Focus) * Zoom;

    public static Vector2 ToWorld(Vector2 screen) => Focus + (screen - MapCenter) / Zoom;

    public static void ResetCamera()
    {
        Zoom = 1f;
        Focus = MapCenter;
    }

    public static void ZoomTo(RegionDef region)
    {
        if (region.Kind == RegionKind.Orbit)
        {
            ResetCamera();
            return;
        }

        Focus = WorldPoint(region);
        Zoom = region.Kind == RegionKind.Sea ? 2.4f : 3.1f;
        ClampFocus();
    }

    public static void NudgeZoom(float delta, Vector2 screen)
    {
        var before = ToWorld(screen);
        Zoom = Math.Clamp(Zoom + delta, 1f, 5.5f);
        if (Zoom <= 1.01f)
        {
            ResetCamera();
            return;
        }

        var after = ToWorld(screen);
        Focus += before - after;
        ClampFocus();
    }

    private static void ClampFocus()
    {
        var halfW = Width / (2f * Zoom);
        var halfH = Height / (2f * Zoom);
        Focus = new Vector2(
            Math.Clamp(Focus.X, Left + halfW, Left + Width - halfW),
            Math.Clamp(Focus.Y, Top + halfH, Top + Height - halfH));
    }

    public static Vector2 OrbitSlot(string id) => id switch
    {
        "lunar" => new Vector2(740, 108),
        "geo_west" => new Vector2(280, 108),
        "geo_east" => new Vector2(1200, 108),
        "leo_americas" => new Vector2(150, 136),
        "leo_atlantic" => new Vector2(420, 136),
        "leo_europe" => new Vector2(700, 136),
        "leo_asia" => new Vector2(980, 136),
        "leo_pacific" => new Vector2(1280, 136),
        _ => new Vector2(740, 108)
    };

    public static void Draw(DrawUtil d)
    {
        d.Fill(0, 78, 1480, 1002, new Color(28, 32, 40));
        if (Board is null)
        {
            d.Fill(18, 88, 1444, 742, new Color(214, 204, 180));
            DrawLinen(d);
        }

        if (Board is not null)
        {
            DrawBoard(d);
        }
        else if (Atlas is not null)
        {
            DrawAtlas(d);
        }
        else
        {
            d.Fill(Left, Top, Width, Height, new Color(46, 78, 96));
            foreach (var land in Continents)
            {
                var pts = land.Select(p => ToScreen(Project(p.Lat, p.Lon))).ToArray();
                d.FillPoly(pts, new Color(176, 164, 132));
            }
        }

        d.Rect(new Rectangle(Left, Top, Width, Height), new Color(62, 50, 38), 2);
        d.Fill(28, 90, 1424, 62, new Color(198, 188, 168));
        d.Rect(new Rectangle(28, 90, 1424, 62), new Color(78, 62, 44), 1);
        d.Text("ORBITAL BAND", new Vector2(40, 94), new Color(78, 62, 44), true);
        if (Zoom > 1.05f)
        {
            d.Text("Esc or World returns to the full board", new Vector2(1080, 96), new Color(78, 62, 44));
        }
    }

    private static readonly Dictionary<string, Vector2> BoardAnchors = new(StringComparer.Ordinal)
    {
        ["washington"] = new(637, 529),
        ["canada"] = new(651, 367),
        ["mexico"] = new(603, 681),
        ["latin_america"] = new(925, 1035),
        ["north_atlantic"] = new(1041, 544),
        ["united_kingdom"] = new(1312, 385),
        ["north_sea"] = new(1365, 362),
        ["scandinavia"] = new(1455, 274),
        ["western_europe"] = new(1372, 488),
        ["eastern_nato"] = new(1518, 435),
        ["belarus"] = new(1545, 391),
        ["mediterranean"] = new(1459, 563),
        ["west_africa"] = new(1393, 780),
        ["east_africa"] = new(1570, 939),
        ["middle_east"] = new(1656, 637),
        ["iran"] = new(1734, 597),
        ["russia_west"] = new(1742, 318),
        ["russia_east"] = new(2209, 308),
        ["central_asia"] = new(1896, 462),
        ["pakistan"] = new(1832, 605),
        ["india"] = new(1922, 693),
        ["beijing"] = new(2093, 573),
        ["north_korea"] = new(2260, 523),
        ["south_korea"] = new(2265, 560),
        ["japan"] = new(2334, 549),
        ["taiwan"] = new(2215, 683),
        ["philippines"] = new(2229, 803),
        ["southeast_asia"] = new(2113, 832),
        ["australia"] = new(2310, 1163),
        ["north_pacific"] = new(2483, 622),
        ["south_pacific"] = new(2555, 1094),
        ["indian_ocean"] = new(1906, 1094)
    };

    private static void DrawBoard(DrawUtil d)
    {
        DrawTexture(d, Board!);
    }

    private static void DrawAtlas(DrawUtil d)
    {
        DrawTexture(d, Atlas!.Texture);
    }

    private static void DrawTexture(DrawUtil d, Texture2D tex)
    {
        var halfW = Width / (2f * Zoom);
        var halfH = Height / (2f * Zoom);
        var srcX = (Focus.X - halfW - Left) / Width * tex.Width;
        var srcY = (Focus.Y - halfH - Top) / Height * tex.Height;
        var srcW = tex.Width / Zoom;
        var srcH = tex.Height / Zoom;
        var src = new Rectangle(
            (int)MathF.Floor(srcX),
            (int)MathF.Floor(srcY),
            Math.Max(1, (int)MathF.Ceiling(srcW)),
            Math.Max(1, (int)MathF.Ceiling(srcH)));
        src.X = Math.Clamp(src.X, 0, tex.Width - 1);
        src.Y = Math.Clamp(src.Y, 0, tex.Height - 1);
        src.Width = Math.Min(src.Width, tex.Width - src.X);
        src.Height = Math.Min(src.Height, tex.Height - src.Y);
        d.Batch.Draw(tex, MapBounds, src, Color.White);
    }

    public static Vector2[] Cell(RegionDef region)
    {
        var c = WorldPoint(region);
        var rx = region.Kind == RegionKind.Sea ? 34f : region.Kind == RegionKind.Orbit ? 46f : 20f;
        var ry = region.Kind == RegionKind.Sea ? 20f : region.Kind == RegionKind.Orbit ? 12f : 14f;
        var pts = new Vector2[8];
        for (var i = 0; i < 8; i++)
        {
            var a = i / 8f * MathF.Tau + 0.2f;
            var wobble = 0.86f + 0.14f * MathF.Sin(i * 1.7f + region.Id.Length);
            pts[i] = c + new Vector2(MathF.Cos(a) * rx * wobble, MathF.Sin(a) * ry * wobble);
        }

        return pts;
    }

    public static int SeaNumber(string id)
    {
        var seas = Catalog.Regions.Where(r => r.Kind is RegionKind.Sea or RegionKind.Strait).Select(r => r.Id).ToArray();
        return Array.IndexOf(seas, id) + 1;
    }

    private static void DrawLinen(DrawUtil d)
    {
        for (var y = 92; y < 820; y += 4)
        {
            for (var x = 22; x < 1450; x += 5)
            {
                var n = (x * 13 + y * 7) % 11;
                if (n < 3)
                {
                    d.Fill(x, y, 1, 1, new Color(150, 132, 104, 50));
                }
            }
        }
    }

    private static void DrawGraticule(DrawUtil d)
    {
        for (var lon = -180; lon <= 180; lon += 30)
        {
            var a = Project(80, lon);
            var b = Project(-60, lon);
            d.Line(a, b, new Color(30, 70, 110, 90), 1f);
        }

        for (var lat = -60; lat <= 80; lat += 20)
        {
            var a = Project(lat, -180);
            var b = Project(lat, 180);
            d.Line(a, b, new Color(30, 70, 110, 90), 1f);
        }
    }

    private readonly record struct Geo(float Lat, float Lon);

    private static readonly Geo[][] Continents =
    [
        // North America
        [
            new(71, -156), new(70, -130), new(69, -105), new(73, -85), new(68, -75), new(60, -65),
            new(52, -56), new(47, -53), new(45, -61), new(41, -70), new(35, -75), new(30, -81),
            new(25, -80), new(25, -97), new(22, -97), new(18, -94), new(16, -93), new(21, -105),
            new(23, -110), new(32, -117), new(38, -123), new(48, -125), new(55, -132), new(58, -137),
            new(60, -148), new(64, -165), new(66, -168), new(71, -156)
        ],
        // Greenland
        [
            new(83, -35), new(80, -20), new(76, -18), new(70, -22), new(65, -40), new(68, -52),
            new(76, -68), new(82, -50), new(83, -35)
        ],
        // South America
        [
            new(12, -72), new(10, -62), new(7, -55), new(4, -51), new(-5, -35), new(-8, -35),
            new(-15, -39), new(-23, -42), new(-30, -50), new(-38, -57), new(-46, -67), new(-52, -68),
            new(-55, -68), new(-52, -74), new(-42, -73), new(-30, -72), new(-18, -71), new(-5, -80),
            new(2, -79), new(8, -77), new(12, -72)
        ],
        // Europe
        [
            new(71, 28), new(70, 20), new(65, 12), new(62, 5), new(58, 6), new(54, 8), new(51, 2),
            new(48, -4), new(43, -9), new(42, -8), new(37, -9), new(36, -6), new(36, -2), new(41, 3),
            new(43, 5), new(44, 9), new(41, 15), new(40, 18), new(38, 16), new(40, 20), new(41, 28),
            new(45, 30), new(46, 32), new(45, 36), new(47, 38), new(55, 38), new(60, 30), new(65, 30),
            new(70, 28), new(71, 28)
        ],
        // Africa
        [
            new(37, 10), new(32, 32), new(31, 32), new(22, 37), new(12, 43), new(11, 51), new(2, 45),
            new(-5, 40), new(-15, 40), new(-25, 35), new(-34, 26), new(-34, 18), new(-28, 16),
            new(-18, 12), new(-5, 12), new(4, 9), new(4, -2), new(5, -8), new(10, -15), new(15, -17),
            new(21, -17), new(28, -13), new(32, -9), new(35, -6), new(36, 0), new(37, 10)
        ],
        // Asia
        [
            new(77, 105), new(73, 140), new(70, 160), new(66, 170), new(65, 180), new(60, 163),
            new(59, 150), new(55, 142), new(52, 141), new(45, 142), new(43, 132), new(39, 128),
            new(35, 129), new(35, 126), new(31, 122), new(22, 114), new(21, 110), new(10, 109),
            new(8, 105), new(1, 104), new(6, 100), new(8, 98), new(16, 96), new(21, 92), new(22, 89),
            new(21, 87), new(16, 82), new(8, 77), new(8, 73), new(20, 70), new(24, 67), new(25, 62),
            new(25, 57), new(27, 56), new(30, 48), new(37, 36), new(41, 29), new(41, 28), new(45, 36),
            new(47, 38), new(55, 50), new(60, 60), new(66, 70), new(70, 70), new(73, 80), new(76, 100),
            new(77, 105)
        ],
        // Australia
        [
            new(-11, 142), new(-14, 136), new(-12, 132), new(-14, 127), new(-20, 119), new(-22, 114),
            new(-28, 114), new(-32, 116), new(-35, 118), new(-35, 137), new(-38, 145), new(-37, 150),
            new(-32, 153), new(-25, 153), new(-19, 146), new(-14, 144), new(-11, 142)
        ],
        // Japan
        [
            new(45, 142), new(43, 145), new(41, 141), new(35, 140), new(33, 132), new(31, 131),
            new(33, 130), new(35, 133), new(37, 137), new(41, 140), new(43, 141), new(45, 142)
        ],
        // United Kingdom
        [
            new(58.5f, -5), new(57, -2), new(55, -1.5f), new(53, 0), new(51, 1.5f), new(50, -5),
            new(51.5f, -5.5f), new(53, -4.5f), new(55, -6), new(58.5f, -5)
        ]
    ];
}
