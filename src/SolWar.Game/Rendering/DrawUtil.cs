using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SolWar.Game.Rendering;

public sealed class DrawUtil
{
    public Texture2D Pixel { get; }
    public SpriteBatch Batch { get; }
    public SpriteFont Font { get; }
    public SpriteFont Bold { get; }
    public SpriteFont Title { get; }

    public DrawUtil(GraphicsDevice gd, SpriteBatch batch, SpriteFont font, SpriteFont bold, SpriteFont title)
    {
        Batch = batch;
        Font = font;
        Bold = bold;
        Title = title;
        Pixel = new Texture2D(gd, 1, 1);
        Pixel.SetData([Color.White]);
    }

    public void Fill(Rectangle r, Color c) => Batch.Draw(Pixel, r, c);

    public void Fill(int x, int y, int w, int h, Color c) => Fill(new Rectangle(x, y, w, h), c);

    public void Rect(Rectangle r, Color c, int t = 1)
    {
        Fill(r.X, r.Y, r.Width, t, c);
        Fill(r.X, r.Bottom - t, r.Width, t, c);
        Fill(r.X, r.Y, t, r.Height, c);
        Fill(r.Right - t, r.Y, t, r.Height, c);
    }

    public void Line(Vector2 a, Vector2 b, Color c, float thickness = 1.5f)
    {
        var d = b - a;
        var len = d.Length();
        if (len < 0.01f)
        {
            return;
        }

        var rot = MathF.Atan2(d.Y, d.X);
        Batch.Draw(Pixel, a, null, c, rot, new Vector2(0, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0);
    }

    public void Circle(Vector2 center, float radius, Color c, int segments = 28, float thickness = 1.5f)
    {
        var prev = center + new Vector2(radius, 0);
        for (var i = 1; i <= segments; i++)
        {
            var a = i / (float)segments * MathF.Tau;
            var next = center + new Vector2(MathF.Cos(a) * radius, MathF.Sin(a) * radius);
            Line(prev, next, c, thickness);
            prev = next;
        }
    }

    public void FillCircle(Vector2 center, float radius, Color c)
    {
        var r = (int)MathF.Ceiling(radius);
        for (var y = -r; y <= r; y++)
        {
            var span = (int)MathF.Sqrt(Math.Max(0, radius * radius - y * y));
            Fill((int)center.X - span, (int)center.Y + y, span * 2 + 1, 1, c);
        }
    }

    public void Glow(Vector2 center, float radius, Color c, int rings = 5)
    {
        for (var i = rings; i >= 1; i--)
        {
            var t = i / (float)rings;
            var col = c * (0.08f + 0.12f * (1 - t));
            FillCircle(center, radius * t, col);
        }
    }

    public void Poly(IReadOnlyList<Vector2> pts, Color c, float thickness = 1.5f)
    {
        for (var i = 0; i < pts.Count; i++)
        {
            Line(pts[i], pts[(i + 1) % pts.Count], c, thickness);
        }
    }

    public void FillPoly(IReadOnlyList<Vector2> pts, Color c)
    {
        if (pts.Count < 3)
        {
            return;
        }

        var minY = (int)MathF.Floor(pts.Min(p => p.Y));
        var maxY = (int)MathF.Ceiling(pts.Max(p => p.Y));
        for (var y = minY; y <= maxY; y++)
        {
            var xs = new List<float>();
            for (var i = 0; i < pts.Count; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Count];
                if ((a.Y <= y && b.Y > y) || (b.Y <= y && a.Y > y))
                {
                    var t = (y - a.Y) / (b.Y - a.Y);
                    xs.Add(a.X + t * (b.X - a.X));
                }
            }

            xs.Sort();
            for (var i = 0; i + 1 < xs.Count; i += 2)
            {
                var x0 = (int)MathF.Floor(xs[i]);
                var x1 = (int)MathF.Ceiling(xs[i + 1]);
                Fill(x0, y, Math.Max(1, x1 - x0), 1, c);
            }
        }
    }

    public void Text(string text, Vector2 pos, Color c, bool bold = false) =>
        Batch.DrawString(bold ? Bold : Font, text, pos, c);

    public void TextTitle(string text, Vector2 pos, Color c) =>
        Batch.DrawString(Title, text, pos, c);

    public Vector2 Measure(string text, bool bold = false) =>
        (bold ? Bold : Font).MeasureString(text);

    public void TextCentered(string text, Rectangle r, Color c, bool bold = false)
    {
        var m = Measure(text, bold);
        Text(text, new Vector2(r.X + (r.Width - m.X) / 2f, r.Y + (r.Height - m.Y) / 2f), c, bold);
    }

    public int Wrap(string text, Vector2 pos, int width, Color c, int lineH = 20)
    {
        var y = pos.Y;
        var lines = 0;
        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var line = "";
            foreach (var word in words)
            {
                var trial = string.IsNullOrEmpty(line) ? word : line + " " + word;
                if (Measure(trial).X > width && line.Length > 0)
                {
                    Text(line, new Vector2(pos.X, y), c);
                    y += lineH;
                    lines++;
                    line = word;
                }
                else
                {
                    line = trial;
                }
            }

            if (line.Length > 0)
            {
                Text(line, new Vector2(pos.X, y), c);
                y += lineH;
                lines++;
            }
            else if (words.Length == 0)
            {
                y += lineH;
                lines++;
            }
        }

        return Math.Max(1, lines);
    }
}
