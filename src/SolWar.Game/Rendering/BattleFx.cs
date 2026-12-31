using Microsoft.Xna.Framework;
using SolWar.Core;

namespace SolWar.Game.Rendering;

public sealed class Particle
{
    public Vector2 Pos;
    public Vector2 Vel;
    public float Life;
    public float MaxLife;
    public Color Color;
    public float Size;
}

public sealed class Tracer
{
    public Vector2 From;
    public Vector2 To;
    public float T;
    public float Speed;
    public Color Color;
    public bool Missile;
    public bool Rail;
}

public sealed class BattleFx
{
    public readonly List<Particle> Particles = [];
    public readonly List<Tracer> Tracers = [];
    public float Shake;
    public float Flash;

    public void Clear()
    {
        Particles.Clear();
        Tracers.Clear();
        Shake = 0;
        Flash = 0;
    }

    public void SpawnShot(Vector2 from, Vector2 to, ShotEvent shot, Random rng)
    {
        var missile = shot.SourceType is UnitTypeId.GhostCorvette or UnitTypeId.ArkCarrier;
        var rail = shot.SourceType is UnitTypeId.RailFrigate or UnitTypeId.AegisDreadnought;
        Tracers.Add(new Tracer
        {
            From = from,
            To = to,
            T = 0,
            Speed = missile ? 0.9f : rail ? 2.4f : 3.2f,
            Color = shot.Hit
                ? (rail ? new Color(255, 220, 140) : missile ? new Color(255, 140, 70) : new Color(120, 220, 255))
                : new Color(80, 90, 110),
            Missile = missile,
            Rail = rail
        });
    }

    public void Explode(Vector2 pos, Color color, Random rng)
    {
        Shake = Math.Min(14f, Shake + 5f);
        Flash = 0.35f;
        for (var i = 0; i < 28; i++)
        {
            var a = rng.NextSingle() * MathF.Tau;
            var sp = 40 + rng.NextSingle() * 180;
            Particles.Add(new Particle
            {
                Pos = pos,
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a)) * sp,
                Life = 0.35f + rng.NextSingle() * 0.45f,
                MaxLife = 0.8f,
                Color = i % 3 == 0 ? Color.White : color,
                Size = 2 + rng.NextSingle() * 4
            });
        }
    }

    public void Update(float dt)
    {
        Shake = Math.Max(0, Shake - dt * 18f);
        Flash = Math.Max(0, Flash - dt);
        foreach (var t in Tracers)
        {
            t.T += dt * t.Speed;
            if (t.Missile)
            {
                var p = Vector2.Lerp(t.From, t.To, Math.Clamp(t.T, 0, 1));
                Particles.Add(new Particle
                {
                    Pos = p,
                    Vel = Vector2.Zero,
                    Life = 0.25f,
                    MaxLife = 0.25f,
                    Color = new Color(255, 160, 80, 180),
                    Size = 3
                });
            }
        }

        Tracers.RemoveAll(t => t.T >= 1.05f);
        foreach (var p in Particles)
        {
            p.Life -= dt;
            p.Pos += p.Vel * dt;
            p.Vel *= 0.92f;
        }

        Particles.RemoveAll(p => p.Life <= 0);
    }

    public void Draw(DrawUtil d)
    {
        foreach (var t in Tracers)
        {
            var u = Math.Clamp(t.T, 0, 1);
            var head = Vector2.Lerp(t.From, t.To, u);
            var tail = Vector2.Lerp(t.From, t.To, Math.Max(0, u - (t.Rail ? 0.18f : 0.08f)));
            d.Line(tail, head, t.Color, t.Rail ? 2.6f : 1.8f);
            d.Glow(head, t.Missile ? 7 : 4, t.Color, 3);
        }

        foreach (var p in Particles)
        {
            var a = Math.Clamp(p.Life / p.MaxLife, 0, 1);
            d.FillCircle(p.Pos, p.Size * a, p.Color * a);
        }
    }
}
