using Microsoft.Xna.Framework;
using SolWar.Core;

namespace SolWar.Game.Rendering;

public enum BattleCutKind
{
    Establish,
    AttackerFire,
    DefenderFire,
    Impact,
    Hypersonic,
    Aftermath
}

public sealed class BattleCuts
{
    public BattleCutKind Kind { get; private set; } = BattleCutKind.Establish;
    public float TimeLeft { get; private set; }
    public string Caption { get; private set; } = "";
    public bool Active => TimeLeft > 0;

    public void BeginBattle(string regionName)
    {
        Play(BattleCutKind.Establish, 1.4f, regionName.ToUpperInvariant());
    }

    public void BeginRound(BattleState battle)
    {
        if (battle.Log.Any(l => l.Text.Contains("Hypersonic", StringComparison.OrdinalIgnoreCase)))
        {
            Play(BattleCutKind.Hypersonic, 1.1f, "HYPERSONIC STRIKE");
            return;
        }

        Play(BattleCutKind.AttackerFire, 0.9f, "ATTACKER FIRE");
    }

    public void Update(float dt)
    {
        if (TimeLeft <= 0)
        {
            return;
        }

        TimeLeft -= dt;
        if (TimeLeft > 0)
        {
            return;
        }

        Kind = Kind switch
        {
            BattleCutKind.Hypersonic => BattleCutKind.Impact,
            BattleCutKind.AttackerFire => BattleCutKind.DefenderFire,
            BattleCutKind.DefenderFire => BattleCutKind.Impact,
            BattleCutKind.Impact => BattleCutKind.Aftermath,
            _ => Kind
        };

        if (Kind is BattleCutKind.DefenderFire or BattleCutKind.Impact or BattleCutKind.Aftermath && TimeLeft <= 0)
        {
            TimeLeft = Kind == BattleCutKind.Aftermath ? 0.55f : 0.75f;
            Caption = Kind switch
            {
                BattleCutKind.DefenderFire => "RETURN FIRE",
                BattleCutKind.Impact => "IMPACT",
                _ => "AFTERMATH"
            };
            if (Kind == BattleCutKind.Aftermath)
            {
                // last beat
            }
        }
    }

    public void Skip() => TimeLeft = 0;

    public Vector2 FocusOffset()
    {
        return Kind switch
        {
            BattleCutKind.AttackerFire => new Vector2(180, 20),
            BattleCutKind.DefenderFire => new Vector2(-180, 20),
            BattleCutKind.Impact => new Vector2(0, -10),
            BattleCutKind.Hypersonic => new Vector2(0, -40),
            _ => Vector2.Zero
        };
    }

    public float Zoom() => Kind switch
    {
        BattleCutKind.AttackerFire or BattleCutKind.DefenderFire => 1.18f,
        BattleCutKind.Impact or BattleCutKind.Hypersonic => 1.28f,
        _ => 1f
    };

    private void Play(BattleCutKind kind, float seconds, string caption)
    {
        Kind = kind;
        TimeLeft = seconds;
        Caption = caption;
    }
}
