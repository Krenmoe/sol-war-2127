using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SolWar.Game.Rendering;

namespace SolWar.Game.Ui;

public sealed class Button
{
    public Rectangle Bounds;
    public string Label = "";
    public bool Enabled = true;
    public Color Accent = new(232, 176, 72);

    public bool Hover(Point mouse) => Enabled && Bounds.Contains(mouse);

    public bool Clicked(Point mouse, bool pressed) => pressed && Hover(mouse);

    public void Draw(DrawUtil d, Point mouse)
    {
        var hover = Hover(mouse);
        var bg = !Enabled ? new Color(30, 32, 40) : hover ? new Color(48, 42, 28) : new Color(22, 24, 34);
        d.Fill(Bounds, bg);
        d.Rect(Bounds, Enabled ? Accent : new Color(70, 70, 80), hover ? 2 : 1);
        d.TextCentered(Label, Bounds, Enabled ? Color.White : new Color(120, 120, 130), bold: true);
    }
}

public static class Input
{
    public static bool Pressed(MouseState now, MouseState prev) =>
        now.LeftButton == ButtonState.Pressed && prev.LeftButton == ButtonState.Released;

    public static bool Released(MouseState now, MouseState prev) =>
        now.LeftButton == ButtonState.Released && prev.LeftButton == ButtonState.Pressed;

    public static bool RightPressed(MouseState now, MouseState prev) =>
        now.RightButton == ButtonState.Pressed && prev.RightButton == ButtonState.Released;
}
