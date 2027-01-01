using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SolWar.Core;

namespace SolWar.Game.Rendering;

/// <summary>
/// Tabletop miniatures cropped from the uploaded piece sheet.
/// </summary>
public static class ShipArt
{
    public static Color FactionColor(FactionId id) => id switch
    {
        FactionId.Maritime => new Color(42, 78, 128),
        FactionId.Axis => new Color(148, 52, 48),
        _ => new Color(120, 116, 108)
    };

    public static Color BoardWash(FactionId id) => id switch
    {
        FactionId.Maritime => new Color(92, 122, 108, 150),
        FactionId.Axis => new Color(150, 96, 78, 150),
        _ => new Color(176, 164, 132, 90)
    };

    private static readonly Dictionary<string, Texture2D> Sprites = new(StringComparer.Ordinal);

    public static void Load(GraphicsDevice gd)
    {
        var dir = ResolvePieceDir();
        if (dir is null)
        {
            return;
        }

        foreach (var path in Directory.GetFiles(dir, "*.png"))
        {
            using var stream = File.OpenRead(path);
            Sprites[Path.GetFileNameWithoutExtension(path)] = Texture2D.FromStream(gd, stream);
        }
    }

    private static string? ResolvePieceDir()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "Content", "Pieces"),
            Path.Combine(Directory.GetCurrentDirectory(), "Content", "Pieces"),
            Path.Combine(Directory.GetCurrentDirectory(), "src", "SolWar.Game", "Content", "Pieces")
        ];
        return candidates.FirstOrDefault(Directory.Exists);
    }

    public static Rectangle DrawUnit(DrawUtil d, UnitTypeId type, Vector2 pos, float scale, FactionId owner, float facing, float time, bool hitFlash)
    {
        var sprite = SpriteFor(type, owner);
        if (sprite is not null)
        {
            var maxH = 28f * scale;
            var maxW = 36f * scale;
            var aspect = sprite.Width / (float)Math.Max(1, sprite.Height);
            float h, w;
            if (aspect > maxW / maxH)
            {
                w = maxW;
                h = w / aspect;
            }
            else
            {
                h = maxH;
                w = h * aspect;
            }

            var dest = new Rectangle((int)(pos.X - w / 2f), (int)(pos.Y - h / 2f), Math.Max(8, (int)w), Math.Max(8, (int)h));
            d.FillCircle(pos + new Vector2(1.2f * scale, h * 0.28f), Math.Max(4f, w * 0.28f), new Color(18, 14, 10, 90));
            d.Batch.Draw(sprite, dest, hitFlash ? Color.White : Color.White);
            return dest;
        }

        var c = hitFlash ? Color.White : FactionColor(owner);
        Shadow(d, pos, scale);
        Base(d, pos, scale, c);
        switch (type)
        {
            case UnitTypeId.Infantry:
                DrawInfantry(d, pos, scale, c);
                break;
            case UnitTypeId.Armor:
                DrawTank(d, pos, scale, c, facing);
                break;
            case UnitTypeId.Artillery:
                DrawArtillery(d, pos, scale, c, facing);
                break;
            case UnitTypeId.SamBattery:
                DrawSam(d, pos, scale, c);
                break;
            case UnitTypeId.CombatRobot:
                DrawRobot(d, pos, scale, c);
                break;
            case UnitTypeId.Fighter:
                DrawJet(d, pos, scale, c, facing, bomber: false);
                break;
            case UnitTypeId.Bomber:
                DrawJet(d, pos, scale, c, facing, bomber: true);
                break;
            case UnitTypeId.DroneSwarm:
                DrawDrones(d, pos, scale, c, facing);
                break;
            case UnitTypeId.Destroyer:
                DrawShip(d, pos, scale, c, facing, length: 15, beam: 4.2f, guns: 2);
                break;
            case UnitTypeId.Battleship:
                DrawShip(d, pos, scale, c, facing, length: 18, beam: 4.8f, guns: 3);
                break;
            case UnitTypeId.Carrier:
                DrawCarrier(d, pos, scale, c, facing);
                break;
            case UnitTypeId.Submarine:
                DrawSub(d, pos, scale, c, facing);
                break;
            case UnitTypeId.Satellite:
                DrawSatellite(d, pos, scale, c);
                break;
            case UnitTypeId.OrbitalPlatform:
                DrawPlatform(d, pos, scale, c);
                break;
            case UnitTypeId.SpaceFighter:
                DrawJet(d, pos, scale * 0.9f, c, facing, bomber: false);
                break;
            default:
                DrawShuttle(d, pos, scale, c, facing);
                break;
        }

        var fallback = 18f * scale;
        return new Rectangle((int)(pos.X - fallback), (int)(pos.Y - fallback), Math.Max(8, (int)(fallback * 2f)), Math.Max(8, (int)(fallback * 2f)));
    }

    public static Texture2D? SpriteFor(UnitTypeId type, FactionId owner)
    {
        var axis = owner == FactionId.Axis;
        var key = type switch
        {
            UnitTypeId.Infantry => axis ? "inf_a" : "inf_m",
            UnitTypeId.Armor => axis ? "tank_a" : "tank_m",
            UnitTypeId.Artillery => axis ? "arty_a" : "arty_m",
            UnitTypeId.SamBattery => axis ? "sam_a" : "sam_m",
            UnitTypeId.CombatRobot => axis ? "robot_a" : "robot",
            UnitTypeId.Fighter => axis ? "fighter_a" : "fighter_m",
            UnitTypeId.Bomber => axis ? "bomber_a" : "bomber_m",
            UnitTypeId.DroneSwarm => axis ? "airdrone_a" : "airdrone",
            UnitTypeId.Destroyer or UnitTypeId.Battleship => axis ? "destroyer_a" : "destroyer_m",
            UnitTypeId.Carrier => axis ? "carrier_a" : "carrier",
            UnitTypeId.Submarine => axis ? "sub_a" : "sub_m",
            UnitTypeId.Satellite => axis ? "satellite_a" : "satellite",
            UnitTypeId.OrbitalPlatform => axis ? "platform_a" : "platform",
            UnitTypeId.SpaceFighter => axis ? "spacefighter_a" : "spacefighter",
            _ => axis ? "shuttle_a" : "shuttle"
        };
        return Sprites.GetValueOrDefault(key);
    }

    public static void Shield(DrawUtil d, Vector2 pos, float radius, Color color, float time)
    {
        d.Circle(pos, radius, color * 0.45f, 20, 1.4f);
    }

    private static void Shadow(DrawUtil d, Vector2 pos, float s)
    {
        d.FillCircle(pos + new Vector2(2.4f * s, 3.6f * s), 8.5f * s, new Color(20, 16, 12, 80));
    }

    private static void Base(DrawUtil d, Vector2 pos, float s, Color c)
    {
        d.FillCircle(pos + new Vector2(0, 5.5f * s), 6.2f * s, Shade(c));
        d.FillCircle(pos + new Vector2(0, 4.6f * s), 5.4f * s, new Color(
            Math.Min(255, c.R + 18),
            Math.Min(255, c.G + 18),
            Math.Min(255, c.B + 18)));
    }

    private static Vector2 Rot(Vector2 p, float a)
    {
        var ca = MathF.Cos(a);
        var sa = MathF.Sin(a);
        return new Vector2(p.X * ca - p.Y * sa, p.X * sa + p.Y * ca);
    }

    private static void DrawInfantry(DrawUtil d, Vector2 pos, float s, Color c)
    {
        for (var i = -1; i <= 1; i++)
        {
            var p = pos + new Vector2(i * 4.2f * s, (i == 0 ? -1 : 1) * s);
            d.FillCircle(p + new Vector2(0, -5.2f * s), 1.7f * s, Light(c));
            d.Fill(new Rectangle((int)(p.X - 1.5f * s), (int)(p.Y - 3.6f * s), Math.Max(2, (int)(3f * s)), Math.Max(3, (int)(6.2f * s))), c);
            d.Line(p + new Vector2(1.4f * s, -1.5f * s), p + new Vector2(4.2f * s, -3.4f * s), Shade(c), Math.Max(1f, 1.1f * s));
        }
    }

    private static void DrawTank(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        Vector2[] tracks =
        [
            pos + Rot(new Vector2(10, 4.5f) * s, facing),
            pos + Rot(new Vector2(-10, 4.5f) * s, facing),
            pos + Rot(new Vector2(-10, -4.5f) * s, facing),
            pos + Rot(new Vector2(10, -4.5f) * s, facing)
        ];
        d.FillPoly(tracks, Shade(c));
        Vector2[] hull =
        [
            pos + Rot(new Vector2(8, 3.2f) * s, facing),
            pos + Rot(new Vector2(-8, 3.2f) * s, facing),
            pos + Rot(new Vector2(-8, -3.2f) * s, facing),
            pos + Rot(new Vector2(8, -3.2f) * s, facing)
        ];
        d.FillPoly(hull, c);
        d.FillCircle(pos, 3.1f * s, Light(c));
        d.Line(pos, pos + Rot(new Vector2(11, 0) * s, facing), Shade(c), Math.Max(1.2f, 1.5f * s));
    }

    private static void DrawArtillery(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        DrawTank(d, pos, s * 0.92f, c, facing);
        var rack = pos + Rot(new Vector2(-2, 0) * s, facing);
        d.Fill(new Rectangle((int)(rack.X - 4 * s), (int)(rack.Y - 3.5f * s), Math.Max(3, (int)(7 * s)), Math.Max(2, (int)(5 * s))), Light(c));
        d.Line(rack, rack + Rot(new Vector2(8, -5) * s, facing), Shade(c), Math.Max(1.2f, 1.4f * s));
    }

    private static void DrawSam(DrawUtil d, Vector2 pos, float s, Color c)
    {
        d.Fill(new Rectangle((int)(pos.X - 6 * s), (int)(pos.Y - 2 * s), Math.Max(4, (int)(12 * s)), Math.Max(3, (int)(6 * s))), c);
        d.Line(pos + new Vector2(-2 * s, -1 * s), pos + new Vector2(-5 * s, -8 * s), Light(c), Math.Max(1.2f, 1.4f * s));
        d.Line(pos + new Vector2(2 * s, -1 * s), pos + new Vector2(5 * s, -8 * s), Light(c), Math.Max(1.2f, 1.4f * s));
        d.FillCircle(pos + new Vector2(0, -3 * s), 2.2f * s, Shade(c));
    }

    private static void DrawRobot(DrawUtil d, Vector2 pos, float s, Color c)
    {
        d.Fill(new Rectangle((int)(pos.X - 4.5f * s), (int)(pos.Y - 5 * s), Math.Max(4, (int)(9 * s)), Math.Max(4, (int)(8 * s))), c);
        d.Fill(new Rectangle((int)(pos.X - 3 * s), (int)(pos.Y - 9 * s), Math.Max(3, (int)(6 * s)), Math.Max(2, (int)(4 * s))), Light(c));
        d.Line(pos + new Vector2(-4 * s, 2 * s), pos + new Vector2(-7 * s, 7 * s), Shade(c), Math.Max(1.2f, 1.5f * s));
        d.Line(pos + new Vector2(4 * s, 2 * s), pos + new Vector2(7 * s, 7 * s), Shade(c), Math.Max(1.2f, 1.5f * s));
        d.Line(pos + new Vector2(-4 * s, -2 * s), pos + new Vector2(-8 * s, 1 * s), c, Math.Max(1.1f, 1.3f * s));
        d.Line(pos + new Vector2(4 * s, -2 * s), pos + new Vector2(8 * s, 1 * s), c, Math.Max(1.1f, 1.3f * s));
    }

    private static void DrawJet(DrawUtil d, Vector2 pos, float s, Color c, float facing, bool bomber)
    {
        var span = bomber ? 13f : 10f;
        var nose = bomber ? 8f : 11f;
        Vector2[] body =
        [
            pos + Rot(new Vector2(nose, 0) * s, facing),
            pos + Rot(new Vector2(-2, span * 0.72f) * s, facing),
            pos + Rot(new Vector2(-6, 2.2f) * s, facing),
            pos + Rot(new Vector2(-8, 0) * s, facing),
            pos + Rot(new Vector2(-6, -2.2f) * s, facing),
            pos + Rot(new Vector2(-2, -span * 0.72f) * s, facing)
        ];
        d.FillPoly(body, c);
        d.Poly(body, Shade(c), 1f);
        d.FillCircle(pos + Rot(new Vector2(2, 0) * s, facing), 1.6f * s, Light(c));
    }

    private static void DrawDrones(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        DrawJet(d, pos + new Vector2(-5 * s, 1 * s), s * 0.62f, c, facing, bomber: true);
        DrawJet(d, pos + new Vector2(4 * s, -2 * s), s * 0.55f, Light(c), facing, bomber: true);
        DrawJet(d, pos + new Vector2(1 * s, 3 * s), s * 0.5f, Shade(c), facing, bomber: true);
    }

    private static void DrawShip(DrawUtil d, Vector2 pos, float s, Color c, float facing, float length, float beam, int guns)
    {
        Vector2[] hull =
        [
            pos + Rot(new Vector2(length, 0) * s, facing),
            pos + Rot(new Vector2(length * 0.35f, beam) * s, facing),
            pos + Rot(new Vector2(-length, beam * 0.72f) * s, facing),
            pos + Rot(new Vector2(-length, -beam * 0.72f) * s, facing),
            pos + Rot(new Vector2(length * 0.35f, -beam) * s, facing)
        ];
        d.FillPoly(hull, c);
        d.Poly(hull, Shade(c), 1.1f);
        d.Fill(new Rectangle((int)(pos.X - 3 * s), (int)(pos.Y - 2.4f * s), Math.Max(3, (int)(6 * s)), Math.Max(2, (int)(4.2f * s))), Light(c));
        for (var i = 0; i < guns; i++)
        {
            var gun = pos + Rot(new Vector2(length * 0.35f - i * 4.2f, 0) * s, facing);
            d.FillCircle(gun, 1.3f * s, Shade(c));
        }
    }

    private static void DrawCarrier(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        Vector2[] deck =
        [
            pos + Rot(new Vector2(16, 1) * s, facing),
            pos + Rot(new Vector2(12, 6) * s, facing),
            pos + Rot(new Vector2(-16, 6) * s, facing),
            pos + Rot(new Vector2(-18, 0) * s, facing),
            pos + Rot(new Vector2(-16, -6) * s, facing),
            pos + Rot(new Vector2(12, -6) * s, facing)
        ];
        d.FillPoly(deck, c);
        d.Poly(deck, Shade(c), 1.1f);
        d.Line(pos + Rot(new Vector2(-12, 0) * s, facing), pos + Rot(new Vector2(12, 0) * s, facing), new Color(226, 216, 190), Math.Max(1f, 1.1f * s));
        d.Fill(new Rectangle((int)(pos.X - 1 * s), (int)(pos.Y - 5.5f * s), Math.Max(2, (int)(4 * s)), Math.Max(2, (int)(3.5f * s))), Light(c));
    }

    private static void DrawSub(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        Vector2[] hull =
        [
            pos + Rot(new Vector2(13, 0) * s, facing),
            pos + Rot(new Vector2(6, 2.6f) * s, facing),
            pos + Rot(new Vector2(-12, 2.2f) * s, facing),
            pos + Rot(new Vector2(-14, 0) * s, facing),
            pos + Rot(new Vector2(-12, -2.2f) * s, facing),
            pos + Rot(new Vector2(6, -2.6f) * s, facing)
        ];
        d.FillPoly(hull, Shade(c));
        d.Fill(new Rectangle((int)(pos.X - 1.5f * s), (int)(pos.Y - 4.2f * s), Math.Max(2, (int)(3.2f * s)), Math.Max(2, (int)(3.4f * s))), c);
    }

    private static void DrawSatellite(DrawUtil d, Vector2 pos, float s, Color c)
    {
        d.Fill(new Rectangle((int)(pos.X - 2.6f * s), (int)(pos.Y - 2.6f * s), Math.Max(3, (int)(5.2f * s)), Math.Max(3, (int)(5.2f * s))), Light(c));
        d.Fill(new Rectangle((int)(pos.X - 12 * s), (int)(pos.Y - 2.2f * s), Math.Max(4, (int)(8 * s)), Math.Max(2, (int)(4.4f * s))), c);
        d.Fill(new Rectangle((int)(pos.X + 4 * s), (int)(pos.Y - 2.2f * s), Math.Max(4, (int)(8 * s)), Math.Max(2, (int)(4.4f * s))), c);
        d.Line(pos + new Vector2(-4 * s, 0), pos + new Vector2(-12 * s, 0), Shade(c), 1f);
        d.Line(pos + new Vector2(4 * s, 0), pos + new Vector2(12 * s, 0), Shade(c), 1f);
    }

    private static void DrawPlatform(DrawUtil d, Vector2 pos, float s, Color c)
    {
        d.Circle(pos, 8 * s, c, 18, Math.Max(1.4f, 1.8f * s));
        d.FillCircle(pos, 3.2f * s, Light(c));
        d.Line(pos + new Vector2(-8 * s, 0), pos + new Vector2(8 * s, 0), Shade(c), 1.2f);
        d.Line(pos + new Vector2(0, -8 * s), pos + new Vector2(0, 8 * s), Shade(c), 1.2f);
    }

    private static void DrawShuttle(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        Vector2[] body =
        [
            pos + Rot(new Vector2(10, 0) * s, facing),
            pos + Rot(new Vector2(-2, 5) * s, facing),
            pos + Rot(new Vector2(-8, 2) * s, facing),
            pos + Rot(new Vector2(-8, -2) * s, facing),
            pos + Rot(new Vector2(-2, -5) * s, facing)
        ];
        d.FillPoly(body, c);
        d.Poly(body, Shade(c), 1f);
        d.FillCircle(pos + Rot(new Vector2(3, 0) * s, facing), 1.5f * s, Light(c));
    }

    private static Color Shade(Color c) => new((int)(c.R * 0.55f), (int)(c.G * 0.55f), (int)(c.B * 0.55f));

    private static Color Light(Color c) => new(
        Math.Min(255, c.R + 36),
        Math.Min(255, c.G + 36),
        Math.Min(255, c.B + 36));
}
