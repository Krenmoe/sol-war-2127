string? capture = null;
var battle = false;
var zoom = false;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--capture" && i + 1 < args.Length)
    {
        capture = args[++i];
    }
    else if (args[i] == "--battle")
    {
        battle = true;
    }
    else if (args[i] == "--zoom")
    {
        zoom = true;
    }
}

using var game = new SolWar.Game.SolWarGame(capture, battle, zoom);
game.Run();
