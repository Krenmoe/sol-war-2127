using Microsoft.Xna.Framework;
using SolWar.Core;

namespace SolWar.Game.Rendering;

/// <summary>
/// Equirectangular world board. Continent outlines are simplified geographic polygons
/// so territories sit on a real-world map rather than a stylized star chart.
/// </summary>
public static class WorldMap
{
    public const int Left = 40;
    public const int Top = 88;
    public const int Width = 1420;
    public const int Height = 740;

    public static Vector2 Project(float lat, float lon)
    {
        var x = Left + (lon + 180f) / 360f * Width;
        var y = Top + (90f - lat) / 180f * Height;
        return new Vector2(x, y);
    }

    public static Vector2 Project(RegionDef region) =>
        region.Lat != 0 || region.Lon != 0
            ? Project(region.Lat, region.Lon)
            : new Vector2(Left + region.MapX * Width, Top + region.MapY * Height);

    public static void Draw(DrawUtil d)
    {
        d.Fill(Left, Top, Width, Height, new Color(12, 42, 78));
        DrawGraticule(d);
        foreach (var land in Continents)
        {
            var pts = land.Select(p => Project(p.Lat, p.Lon)).ToArray();
            d.FillPoly(pts, new Color(46, 92, 58));
            d.Poly(pts, new Color(28, 58, 40), 1.4f);
        }

        d.Rect(new Rectangle(Left, Top, Width, Height), new Color(180, 200, 160), 2);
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
