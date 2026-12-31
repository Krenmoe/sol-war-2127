namespace SolWar.Core;

public static class CampaignSetup
{
    public static GameState CreateNew(GameMode mode, int seed)
    {
        var state = new GameState
        {
            Mode = mode,
            Seed = seed,
            TurnNumber = 1,
            ActiveFaction = FactionId.Concord,
            Phase = TurnPhase.ResearchBuild,
            StatusMessage = "Terran Concord: Research and Build."
        };

        state.Factions[FactionId.Concord] = new FactionState
        {
            Id = FactionId.Concord,
            Credits = Catalog.StartingCredits,
            IsHuman = true
        };
        state.Factions[FactionId.Combine] = new FactionState
        {
            Id = FactionId.Combine,
            Credits = Catalog.StartingCredits,
            IsHuman = mode == GameMode.Hotseat
        };

        foreach (var def in Catalog.Regions)
        {
            state.Regions[def.Id] = new RegionState { Id = def.Id, Owner = FactionId.Neutral };
        }

        foreach (var id in ConcordStartRegions)
        {
            state.Regions[id].Owner = FactionId.Concord;
        }

        foreach (var id in CombineStartRegions)
        {
            state.Regions[id].Owner = FactionId.Combine;
        }

        Place(state, FactionId.Concord, "earth", UnitTypeId.IronLegion, 3);
        Place(state, FactionId.Concord, "earth", UnitTypeId.NeedleSwarm, 2);
        Place(state, FactionId.Concord, "earth", UnitTypeId.RailFrigate, 2);
        Place(state, FactionId.Concord, "earth", UnitTypeId.AegisLattice, 1);
        Place(state, FactionId.Concord, "earth", UnitTypeId.CipherLance, 1);
        Place(state, FactionId.Concord, "luna", UnitTypeId.IronLegion, 2);
        Place(state, FactionId.Concord, "luna", UnitTypeId.RailFrigate, 1);
        Place(state, FactionId.Concord, "luna", UnitTypeId.HeliosLance, 1);
        Place(state, FactionId.Concord, "mars", UnitTypeId.IronLegion, 2);
        Place(state, FactionId.Concord, "mars", UnitTypeId.SiegeWalker, 1);
        Place(state, FactionId.Concord, "mars", UnitTypeId.GhostCorvette, 1);
        Place(state, FactionId.Concord, "venus", UnitTypeId.IronLegion, 1);
        Place(state, FactionId.Concord, "venus", UnitTypeId.NeedleSwarm, 1);
        Place(state, FactionId.Concord, "mercury", UnitTypeId.NeedleSwarm, 1);
        Place(state, FactionId.Concord, "selene_gate", UnitTypeId.RailFrigate, 1);
        Place(state, FactionId.Concord, "sol_watch", UnitTypeId.GhostCorvette, 1);
        Place(state, FactionId.Concord, "phobos", UnitTypeId.RailFrigate, 1);

        Place(state, FactionId.Combine, "titan", UnitTypeId.IronLegion, 3);
        Place(state, FactionId.Combine, "titan", UnitTypeId.NeedleSwarm, 2);
        Place(state, FactionId.Combine, "titan", UnitTypeId.RailFrigate, 2);
        Place(state, FactionId.Combine, "titan", UnitTypeId.AegisLattice, 1);
        Place(state, FactionId.Combine, "titan", UnitTypeId.CipherLance, 1);
        Place(state, FactionId.Combine, "saturn", UnitTypeId.IronLegion, 2);
        Place(state, FactionId.Combine, "saturn", UnitTypeId.RailFrigate, 1);
        Place(state, FactionId.Combine, "saturn", UnitTypeId.HeliosLance, 1);
        Place(state, FactionId.Combine, "ganymede", UnitTypeId.IronLegion, 2);
        Place(state, FactionId.Combine, "ganymede", UnitTypeId.SiegeWalker, 1);
        Place(state, FactionId.Combine, "ganymede", UnitTypeId.GhostCorvette, 1);
        Place(state, FactionId.Combine, "callisto", UnitTypeId.IronLegion, 1);
        Place(state, FactionId.Combine, "enceladus", UnitTypeId.NeedleSwarm, 1);
        Place(state, FactionId.Combine, "neptune", UnitTypeId.IronLegion, 1);
        Place(state, FactionId.Combine, "triton", UnitTypeId.RailFrigate, 1);
        Place(state, FactionId.Combine, "outer_lane", UnitTypeId.GhostCorvette, 1);
        Place(state, FactionId.Combine, "kuiper_a", UnitTypeId.NeedleSwarm, 1);

        ResetMoves(state, FactionId.Concord);
        return state;
    }

    public static readonly string[] ConcordStartRegions =
    [
        "mercury", "venus", "earth", "luna", "selene_gate", "sol_watch", "mars", "phobos"
    ];

    public static readonly string[] CombineStartRegions =
    [
        "ganymede", "callisto", "outer_lane", "saturn", "titan", "enceladus", "neptune", "triton", "kuiper_a"
    ];

    public static void ResetMoves(GameState state, FactionId faction)
    {
        var fs = state.Factions[faction];
        foreach (var unit in state.Units.Where(u => u.Owner == faction))
        {
            unit.RemainingMove = Catalog.EffectiveMove(unit.Type, fs);
            unit.HasMoved = false;
            unit.CameFromRegionId = null;
            unit.DisabledThisRound = false;
        }
    }

    private static void Place(GameState state, FactionId owner, string region, UnitTypeId type, int count)
    {
        for (var i = 0; i < count; i++)
        {
            state.Units.Add(new UnitInstance
            {
                Type = type,
                Owner = owner,
                RegionId = region
            });
        }
    }
}
