using Microsoft.Xna.Framework;
using SolWar.Core;

namespace SolWar.Game.Rendering;

public static class ShipArt
{
    public static Color FactionColor(FactionId id) => id switch
    {
        FactionId.Concord => new Color(232, 176, 72),
        FactionId.Combine => new Color(64, 196, 210),
        _ => new Color(160, 160, 170)
    };

    public static void DrawUnit(DrawUtil d, UnitTypeId type, Vector2 pos, float scale, Color color, float facing, float time, bool hitFlash)
    {
        var c = hitFlash ? Color.White : color;
        switch (type)
        {
            case UnitTypeId.NeedleSwarm:
                DrawSwarm(d, pos, scale, c, time);
                break;
            case UnitTypeId.IronLegion:
                DrawRobot(d, pos, scale, c, false);
                break;
            case UnitTypeId.SiegeWalker:
                DrawRobot(d, pos, scale * 1.25f, c, true);
                break;
            case UnitTypeId.CipherLance:
                DrawCipher(d, pos, scale, c, time);
                break;
            case UnitTypeId.RailFrigate:
                DrawShip(d, pos, scale, c, facing, longHull: true);
                break;
            case UnitTypeId.GhostCorvette:
                DrawShip(d, pos, scale * 0.85f, c * 0.85f, facing, longHull: false);
                break;
            case UnitTypeId.ArkCarrier:
                DrawCarrier(d, pos, scale, c, facing);
                break;
            case UnitTypeId.AegisDreadnought:
                DrawDread(d, pos, scale, c, facing, time);
                break;
            case UnitTypeId.HeliosLance:
                DrawLance(d, pos, scale, c, time);
                break;
            default:
                DrawLattice(d, pos, scale, c, time);
                break;
        }
    }

    public static void Shield(DrawUtil d, Vector2 pos, float radius, Color color, float time)
    {
        var pulse = 0.55f + 0.45f * MathF.Sin(time * 6f);
        d.Circle(pos, radius, color * (0.35f + 0.4f * pulse), 32, 2.2f);
        d.Circle(pos, radius * 0.86f, color * 0.2f, 24, 1.2f);
    }

    private static Vector2 Rot(Vector2 p, float a)
    {
        var ca = MathF.Cos(a);
        var sa = MathF.Sin(a);
        return new Vector2(p.X * ca - p.Y * sa, p.X * sa + p.Y * ca);
    }

    private static void DrawShip(DrawUtil d, Vector2 pos, float s, Color c, float facing, bool longHull)
    {
        var nose = longHull ? 22f : 16f;
        Vector2[] hull =
        [
            pos + Rot(new Vector2(nose, 0) * s, facing),
            pos + Rot(new Vector2(-10, 8) * s, facing),
            pos + Rot(new Vector2(-16, 0) * s, facing),
            pos + Rot(new Vector2(-10, -8) * s, facing)
        ];
        d.FillPoly(hull, c * 0.85f);
        d.Poly(hull, Color.White * 0.7f, 1.4f);
        d.Line(pos + Rot(new Vector2(-4, 0) * s, facing), pos + Rot(new Vector2(nose - 4, 0) * s, facing), Color.White * 0.5f, 1.2f);
        d.Glow(pos + Rot(new Vector2(-16, 0) * s, facing), 6 * s, new Color(80, 180, 255) * 0.8f, 3);
    }

    private static void DrawCarrier(DrawUtil d, Vector2 pos, float s, Color c, float facing)
    {
        Vector2[] hull =
        [
            pos + Rot(new Vector2(20, 0) * s, facing),
            pos + Rot(new Vector2(8, 12) * s, facing),
            pos + Rot(new Vector2(-20, 12) * s, facing),
            pos + Rot(new Vector2(-24, 0) * s, facing),
            pos + Rot(new Vector2(-20, -12) * s, facing),
            pos + Rot(new Vector2(8, -12) * s, facing)
        ];
        d.FillPoly(hull, c * 0.8f);
        d.Poly(hull, Color.White * 0.65f, 1.5f);
        d.FillCircle(pos + Rot(new Vector2(-4, 0) * s, facing), 4 * s, Color.Black * 0.4f);
    }

    private static void DrawDread(DrawUtil d, Vector2 pos, float s, Color c, float facing, float time)
    {
        Vector2[] hull =
        [
            pos + Rot(new Vector2(28, 0) * s, facing),
            pos + Rot(new Vector2(10, 10) * s, facing),
            pos + Rot(new Vector2(-18, 14) * s, facing),
            pos + Rot(new Vector2(-26, 6) * s, facing),
            pos + Rot(new Vector2(-26, -6) * s, facing),
            pos + Rot(new Vector2(-18, -14) * s, facing),
            pos + Rot(new Vector2(10, -10) * s, facing)
        ];
        d.FillPoly(hull, c);
        d.Poly(hull, Color.White * 0.8f, 1.8f);
        Shield(d, pos, 34 * s, c, time);
        d.Glow(pos + Rot(new Vector2(18, 0) * s, facing), 8 * s, Color.OrangeRed * 0.7f, 3);
    }

    private static void DrawRobot(DrawUtil d, Vector2 pos, float s, Color c, bool heavy)
    {
        var body = new Rectangle((int)(pos.X - 8 * s), (int)(pos.Y - 10 * s), (int)(16 * s), (int)(18 * s));
        d.Fill(body, c * 0.9f);
        d.Rect(body, Color.White * 0.6f);
        d.FillCircle(pos + new Vector2(0, -14 * s), 5 * s, c);
        d.Line(pos + new Vector2(-8 * s, 8 * s), pos + new Vector2(-12 * s, 18 * s), c, 2.2f);
        d.Line(pos + new Vector2(8 * s, 8 * s), pos + new Vector2(12 * s, 18 * s), c, 2.2f);
        if (heavy)
        {
            d.Line(pos + new Vector2(-10 * s, -2 * s), pos + new Vector2(-20 * s, 6 * s), Color.Orange, 2.5f);
            d.Line(pos + new Vector2(10 * s, -2 * s), pos + new Vector2(20 * s, 6 * s), Color.Orange, 2.5f);
        }
    }

    private static void DrawSwarm(DrawUtil d, Vector2 pos, float s, Color c, float time)
    {
        for (var i = 0; i < 7; i++)
        {
            var a = time * 2.2f + i * 0.9f;
            var p = pos + new Vector2(MathF.Cos(a) * 12 * s, MathF.Sin(a * 1.3f) * 8 * s);
            Vector2[] tri =
            [
                p + new Vector2(5 * s, 0),
                p + new Vector2(-3 * s, 3 * s),
                p + new Vector2(-3 * s, -3 * s)
            ];
            d.FillPoly(tri, c);
        }
    }

    private static void DrawCipher(DrawUtil d, Vector2 pos, float s, Color c, float time)
    {
        d.FillCircle(pos, 8 * s, c * 0.8f);
        d.Circle(pos, 14 * s, Color.MediumPurple * (0.5f + 0.5f * MathF.Sin(time * 5)), 20, 1.6f);
        d.Line(pos + new Vector2(-10 * s, 0), pos + new Vector2(10 * s, 0), Color.White, 1.2f);
        d.Line(pos + new Vector2(0, -10 * s), pos + new Vector2(0, 10 * s), Color.White, 1.2f);
    }

    private static void DrawLance(DrawUtil d, Vector2 pos, float s, Color c, float time)
    {
        d.FillCircle(pos, 10 * s, c);
        d.Circle(pos, 16 * s, Color.Gold * 0.7f, 24, 2f);
        var beam = pos + new Vector2(MathF.Cos(time) * 22 * s, MathF.Sin(time) * 10 * s);
        d.Line(pos, beam, Color.Yellow * 0.8f, 2f);
        d.Glow(pos, 18 * s, Color.Gold * 0.5f, 3);
    }

    private static void DrawLattice(DrawUtil d, Vector2 pos, float s, Color c, float time)
    {
        d.Circle(pos, 14 * s, c, 6, 2f);
        d.Circle(pos, 8 * s, Color.White * 0.6f, 6, 1.4f);
        for (var i = 0; i < 6; i++)
        {
            var a = time + i * MathF.Tau / 6f;
            d.Line(pos, pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 14 * s, c * 0.8f, 1.2f);
        }
    }
}
