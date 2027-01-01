using Microsoft.Xna.Framework;
using SolWar.Core;

namespace SolWar.Game.Rendering;

public static class ShipArt
{
    public static Color FactionColor(FactionId id) => id switch
    {
        FactionId.Maritime => new Color(46, 78, 112),
        FactionId.Axis => new Color(132, 52, 46),
        _ => new Color(110, 104, 92)
    };

    public static Color BoardWash(FactionId id) => id switch
    {
        FactionId.Maritime => new Color(92, 122, 108, 150),
        FactionId.Axis => new Color(150, 96, 78, 150),
        _ => new Color(176, 164, 132, 90)
    };

    public static void DrawUnit(DrawUtil d, UnitTypeId type, Vector2 pos, float scale, Color color, float facing, float time, bool hitFlash)
    {
        var c = hitFlash ? Color.White : color;
        Shadow(d, pos, scale);
        switch (Catalog.Units[type].Domain)
        {
            case UnitDomain.Ground:
                DrawGround(d, type, pos, scale, c);
                break;
            case UnitDomain.Air:
                DrawAir(d, type, pos, scale, c, facing);
                break;
            case UnitDomain.Sea:
                DrawSea(d, type, pos, scale, c, facing);
                break;
            default:
                DrawSpace(d, type, pos, scale, c);
                break;
        }
    }

    public static void Shield(DrawUtil d, Vector2 pos, float radius, Color color, float time)
    {
        d.Circle(pos, radius, color * 0.45f, 20, 1.4f);
    }

    private static void Shadow(DrawUtil d, Vector2 pos, float s)
    {
        d.FillCircle(pos + new Vector2(2.2f * s, 3.2f * s), 7.5f * s, new Color(40, 30, 20, 70));
    }

    private static Vector2 Rot(Vector2 p, float a)
    {
        var ca = MathF.Cos(a);
        var sa = MathF.Sin(a);
        return new Vector2(p.X * ca - p.Y * sa, p.X * sa + p.Y * ca);
    }

    private static void DrawGround(DrawUtil d, UnitTypeId type, Vector2 pos, float s, Color c)
    {
        switch (type)
        {
            case UnitTypeId.Infantry:
                d.FillCircle(pos + new Vector2(0, -5 * s), 2.4f * s, c);
                d.Fill(new Rectangle((int)(pos.X - 2.2f * s), (int)(pos.Y - 3 * s), (int)(4.4f * s), (int)(8 * s)), c);
                d.Line(pos + new Vector2(2 * s, -1 * s), pos + new Vector2(7 * s, -4 * s), c, 1.3f);
                break;
            case UnitTypeId.Armor:
                Hull(d, pos, s, c, 11, 7);
                d.FillCircle(pos, 3.2f * s, Shade(c));
                d.Line(pos, pos + new Vector2(9 * s, 0), Shade(c), 1.6f);
                break;
            case UnitTypeId.Artillery:
                Hull(d, pos, s, c, 10, 6);
                d.Line(pos + new Vector2(-1 * s, -1 * s), pos + new Vector2(10 * s, -6 * s), Shade(c), 1.8f);
                break;
            case UnitTypeId.CombatRobot:
                d.Fill(new Rectangle((int)(pos.X - 5 * s), (int)(pos.Y - 6 * s), (int)(10 * s), (int)(11 * s)), c);
                d.Fill(new Rectangle((int)(pos.X - 3 * s), (int)(pos.Y - 10 * s), (int)(6 * s), (int)(4 * s)), Shade(c));
                d.Line(pos + new Vector2(-5 * s, 4 * s), pos + new Vector2(-8 * s, 8 * s), c, 1.5f);
                d.Line(pos + new Vector2(5 * s, 4 * s), pos + new Vector2(8 * s, 8 * s), c, 1.5f);
                break;
            default:
                d.Fill(new Rectangle((int)(pos.X - 6 * s), (int)(pos.Y - 4 * s), (int)(12 * s), (int)(8 * s)), c);
                d.Line(pos, pos + new Vector2(0, -9 * s), Shade(c), 1.5f);
                break;
        }
    }

    private static void DrawAir(DrawUtil d, UnitTypeId type, Vector2 pos, float s, Color c, float facing)
    {
        var span = type == UnitTypeId.Bomber ? 13f : type == UnitTypeId.DroneSwarm ? 6f : 10f;
        if (type == UnitTypeId.DroneSwarm)
        {
            for (var i = 0; i < 3; i++)
            {
                var p = pos + new Vector2((i - 1) * 6 * s, (i % 2) * 3 * s);
                Wing(d, p, s * 0.7f, c, facing, 5);
            }

            return;
        }

        Wing(d, pos, s, c, facing, span);
    }

    private static void DrawSea(DrawUtil d, UnitTypeId type, Vector2 pos, float s, Color c, float facing)
    {
        var len = type == UnitTypeId.Battleship ? 16f : type == UnitTypeId.Carrier ? 15f : type == UnitTypeId.Submarine ? 12f : 13f;
        var beam = type == UnitTypeId.Carrier ? 6.5f : type == UnitTypeId.Submarine ? 3.2f : 4.4f;
        Vector2[] hull =
        [
            pos + Rot(new Vector2(len, 0) * s, facing),
            pos + Rot(new Vector2(len * 0.3f, beam) * s, facing),
            pos + Rot(new Vector2(-len, beam * 0.7f) * s, facing),
            pos + Rot(new Vector2(-len, -beam * 0.7f) * s, facing),
            pos + Rot(new Vector2(len * 0.3f, -beam) * s, facing)
        ];
        d.FillPoly(hull, c);
        d.Poly(hull, Shade(c), 1.1f);
        if (type == UnitTypeId.Carrier)
        {
            d.Line(pos + Rot(new Vector2(-8, 0) * s, facing), pos + Rot(new Vector2(8, 0) * s, facing), new Color(220, 210, 180), 1.2f);
        }
        else if (type == UnitTypeId.Battleship)
        {
            d.FillCircle(pos + Rot(new Vector2(2, 0) * s, facing), 2.2f * s, Shade(c));
        }
        else if (type != UnitTypeId.Submarine)
        {
            d.Fill(new Rectangle((int)(pos.X - 2 * s), (int)(pos.Y - 3 * s), (int)(4 * s), (int)(5 * s)), Shade(c));
        }
    }

    private static void DrawSpace(DrawUtil d, UnitTypeId type, Vector2 pos, float s, Color c)
    {
        switch (type)
        {
            case UnitTypeId.Satellite:
                d.Fill(new Rectangle((int)(pos.X - 3 * s), (int)(pos.Y - 3 * s), (int)(6 * s), (int)(6 * s)), c);
                d.Fill(new Rectangle((int)(pos.X - 11 * s), (int)(pos.Y - 2 * s), (int)(7 * s), (int)(4 * s)), Shade(c));
                d.Fill(new Rectangle((int)(pos.X + 4 * s), (int)(pos.Y - 2 * s), (int)(7 * s), (int)(4 * s)), Shade(c));
                break;
            case UnitTypeId.OrbitalPlatform:
                d.Circle(pos, 8 * s, c, 16, 2f);
                d.FillCircle(pos, 3.4f * s, Shade(c));
                d.Line(pos + new Vector2(-8 * s, 0), pos + new Vector2(8 * s, 0), c, 1.4f);
                break;
            case UnitTypeId.SpaceFighter:
                Wing(d, pos, s, c, -0.4f, 8);
                break;
            default:
                Hull(d, pos, s, c, 9, 5);
                d.FillCircle(pos + new Vector2(0, -4 * s), 2.2f * s, Shade(c));
                break;
        }
    }

    private static void Wing(DrawUtil d, Vector2 pos, float s, Color c, float facing, float span)
    {
        Vector2[] body =
        [
            pos + Rot(new Vector2(span, 0) * s, facing),
            pos + Rot(new Vector2(-span * 0.2f, span * 0.7f) * s, facing),
            pos + Rot(new Vector2(-span * 0.55f, 0) * s, facing),
            pos + Rot(new Vector2(-span * 0.2f, -span * 0.7f) * s, facing)
        ];
        d.FillPoly(body, c);
        d.Poly(body, Shade(c), 1f);
    }

    private static void Hull(DrawUtil d, Vector2 pos, float s, Color c, float w, float h)
    {
        d.Fill(new Rectangle((int)(pos.X - w * s), (int)(pos.Y - h * s * 0.5f), (int)(w * 2 * s), (int)(h * s)), c);
        d.Rect(new Rectangle((int)(pos.X - w * s), (int)(pos.Y - h * s * 0.5f), (int)(w * 2 * s), (int)(h * s)), Shade(c));
    }

    private static Color Shade(Color c) => new((int)(c.R * 0.55f), (int)(c.G * 0.55f), (int)(c.B * 0.55f));
}
