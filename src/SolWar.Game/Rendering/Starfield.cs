using Microsoft.Xna.Framework;
using SolWar.Game.Rendering;

namespace SolWar.Game;

public sealed class Starfield
{
    private readonly Star[] _stars;
    private readonly Nebula[] _nebulae;
    private float _time;

    public Starfield(int seed = 2127)
    {
        var rng = new Random(seed);
        _stars = new Star[420];
        for (var i = 0; i < _stars.Length; i++)
        {
            _stars[i] = new Star
            {
                X = rng.NextSingle(),
                Y = rng.NextSingle(),
                Z = 0.25f + rng.NextSingle() * 0.75f,
                Twinkle = rng.NextSingle() * MathF.Tau
            };
        }

        _nebulae = new Nebula[7];
        for (var i = 0; i < _nebulae.Length; i++)
        {
            _nebulae[i] = new Nebula
            {
                X = rng.NextSingle(),
                Y = rng.NextSingle(),
                R = 80 + rng.Next(180),
                Hue = rng.Next(3)
            };
        }
    }

    public void Update(float dt) => _time += dt;

    public void Draw(DrawUtil d, int width, int height, Vector2 parallax)
    {
        d.Fill(0, 0, width, height, new Color(4, 6, 16));
        foreach (var n in _nebulae)
        {
            var p = new Vector2(n.X * width + parallax.X * 8, n.Y * height + parallax.Y * 8);
            var c = n.Hue switch
            {
                0 => new Color(40, 20, 80, 40),
                1 => new Color(10, 40, 70, 36),
                _ => new Color(70, 20, 40, 32)
            };
            d.Glow(p, n.R, c, 6);
        }

        foreach (var s in _stars)
        {
            var px = (s.X * width + parallax.X * 30 * s.Z + width) % width;
            var py = (s.Y * height + parallax.Y * 18 * s.Z + height) % height;
            var tw = 0.55f + 0.45f * MathF.Sin(_time * (1.5f + s.Z) + s.Twinkle);
            var b = (int)(140 + 115 * tw * s.Z);
            var size = s.Z > 0.8f ? 2 : 1;
            d.Fill((int)px, (int)py, size, size, new Color(b, b, Math.Min(255, b + 20)));
        }
    }

    private struct Star
    {
        public float X, Y, Z, Twinkle;
    }

    private struct Nebula
    {
        public float X, Y, R;
        public int Hue;
    }
}
