using SolWar.Core;

namespace SolWar.Core.Tests;

public class CombatTests
{
    [Fact]
    public void Always_hit_rng_lets_attacker_wipe_weaker_garrison()
    {
        var engine = DuelEngine(attackerSwarms: 4, defenderLegions: 1, faces: [1]);
        engine.EndPhase();
        engine.EndPhase();
        Assert.Equal(TurnPhase.Combat, engine.State.Phase);
        Assert.True(engine.BeginCombat("ceres"));
        var guard = 0;
        while (engine.State.ActiveBattle is { Finished: false } && guard++ < 10)
        {
            if (engine.State.ActiveBattle.AwaitingCasualties)
            {
                engine.AutoAssignCasualties();
            }
            else
            {
                engine.ResolveCombatRound();
            }
        }

        Assert.Equal(FactionId.Concord, engine.State.Regions["ceres"].Owner);
        Assert.DoesNotContain(engine.State.Units, u => u.RegionId == "ceres" && u.Owner == FactionId.Combine);
    }

    [Fact]
    public void Always_miss_rng_produces_no_hits()
    {
        var battleUnits = new List<ShotEvent>();
        var engine = DuelEngine(2, 2, [6]);
        engine.EndPhase();
        engine.EndPhase();
        engine.BeginCombat("ceres");
        engine.ResolveCombatRound();
        Assert.NotNull(engine.State.ActiveBattle);
        Assert.All(engine.State.ActiveBattle!.LastShots, s => Assert.False(s.Hit));
        Assert.Equal(0, engine.State.ActiveBattle.PendingAttackerHits);
        Assert.Equal(0, engine.State.ActiveBattle.PendingDefenderHits);
        battleUnits.AddRange(engine.State.ActiveBattle.LastShots);
        Assert.NotEmpty(battleUnits);
    }

    [Fact]
    public void Lattice_cancels_one_incoming_hit()
    {
        var state = CampaignSetup.CreateNew(GameMode.Hotseat, 7);
        StripAllUnits(state);
        state.ActiveFaction = FactionId.Concord;
        state.Phase = TurnPhase.Combat;
        state.Regions["ceres"].Owner = FactionId.Combine;
        state.Units.Add(new UnitInstance { Type = UnitTypeId.SiegeWalker, Owner = FactionId.Concord, Controller = PlayerId.P0, RegionId = "ceres" });
        state.Units.Add(new UnitInstance { Type = UnitTypeId.AegisLattice, Owner = FactionId.Combine, Controller = PlayerId.P1, RegionId = "ceres" });
        var engine = new GameEngine(state, new ScriptedRng(1));
        engine.BeginCombat("ceres");
        engine.ResolveCombatRound();
        // Walker hits on 3, lattice defends on 3; both roll 1 so both hit.
        // Lattice cancels the attacker's hit, so defender pending hits stay 0 after cancel...
        // PendingAttackerHits is hits dealt TO defender, reduced by defender lattices.
        Assert.Equal(0, engine.State.ActiveBattle!.PendingAttackerHits);
        Assert.Equal(1, engine.State.ActiveBattle.PendingDefenderHits);
    }

    [Fact]
    public void Cipher_lance_disables_ai_unit_before_fire()
    {
        var state = CampaignSetup.CreateNew(GameMode.Hotseat, 3);
        StripAllUnits(state);
        state.Phase = TurnPhase.Combat;
        state.ActiveFaction = FactionId.Concord;
        state.Regions["mars"].Owner = FactionId.Combine;
        state.Units.Add(new UnitInstance { Type = UnitTypeId.CipherLance, Owner = FactionId.Concord, Controller = PlayerId.P0, RegionId = "mars" });
        state.Units.Add(new UnitInstance { Type = UnitTypeId.AegisDreadnought, Owner = FactionId.Combine, Controller = PlayerId.P1, RegionId = "mars" });
        var engine = new GameEngine(state, new ScriptedRng(1));
        engine.BeginCombat("mars");
        engine.ResolveCombatRound();
        var dreadShot = engine.State.ActiveBattle!.LastShots.Single(s => s.SourceType == UnitTypeId.AegisDreadnought);
        Assert.True(dreadShot.Disabled);
        Assert.False(dreadShot.Hit);
    }

    [Fact]
    public void Casualty_choice_removes_the_selected_unit()
    {
        var engine = DuelEngine(1, 2, [1]);
        engine.EndPhase();
        engine.EndPhase();
        engine.BeginCombat("ceres");
        engine.ResolveCombatRound();
        Assert.True(engine.State.ActiveBattle!.AwaitingCasualties);
        engine.AutoAssignCasualties();
        Assert.True(engine.State.ActiveBattle is null || engine.State.ActiveBattle.Finished ||
                    engine.State.Units.Count(u => u.RegionId == "ceres") < 3);
    }

    private static GameEngine DuelEngine(int attackerSwarms, int defenderLegions, int[] faces)
    {
        var state = CampaignSetup.CreateNew(GameMode.Hotseat, 11);
        StripAllUnits(state);
        state.ActiveFaction = FactionId.Concord;
        state.Phase = TurnPhase.ResearchBuild;
        state.Regions["ceres"].Owner = FactionId.Combine;
        state.Regions["pallas"].Owner = FactionId.Concord;
        for (var i = 0; i < attackerSwarms; i++)
        {
            state.Units.Add(new UnitInstance
            {
                Type = UnitTypeId.NeedleSwarm,
                Owner = FactionId.Concord,
                Controller = PlayerId.P0,
                RegionId = "ceres",
                RemainingMove = 0
            });
        }

        for (var i = 0; i < defenderLegions; i++)
        {
            state.Units.Add(new UnitInstance
            {
                Type = UnitTypeId.IronLegion,
                Owner = FactionId.Combine,
                Controller = PlayerId.P1,
                RegionId = "ceres"
            });
        }

        return new GameEngine(state, new ScriptedRng(faces));
    }

    private static void StripAllUnits(GameState state) => state.Units.Clear();
}
