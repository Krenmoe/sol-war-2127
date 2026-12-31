namespace SolWar.Core;

public static class CampaignSetup
{
    public static GameState CreateNew(GameMode mode, int seed, int playerCount = 2)
    {
        playerCount = Math.Clamp(playerCount, 2, 4);
        if (mode is GameMode.SinglePlayer or GameMode.Tutorial)
        {
            playerCount = 2;
        }

        var state = new GameState
        {
            Mode = mode,
            Seed = seed,
            TurnNumber = 1,
            PlayerCount = playerCount,
            ActivePlayer = PlayerId.P0,
            ActiveFaction = FactionId.Concord,
            Phase = TurnPhase.ResearchBuild,
            StatusMessage = "Terran Concord: Research and Build.",
            Version = 2
        };

        state.Factions[FactionId.Concord] = new FactionState { Id = FactionId.Concord, Credits = 0, IsHuman = true };
        state.Factions[FactionId.Combine] = new FactionState
        {
            Id = FactionId.Combine,
            Credits = 0,
            IsHuman = mode is GameMode.Hotseat or GameMode.Online
        };

        AddPlayers(state, mode, playerCount);

        foreach (var def in Catalog.Regions)
        {
            state.Regions[def.Id] = new RegionState { Id = def.Id, Owner = FactionId.Neutral, Controller = PlayerId.None };
        }

        AssignTerritory(state, playerCount);
        PlaceStartingUnits(state);
        ResetMoves(state, PlayerId.P0);
        if (mode == GameMode.Tutorial)
        {
            state.StatusMessage = TutorialScript.Steps[0].Prompt;
        }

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

    public static void ResetMoves(GameState state, PlayerId player)
    {
        var ps = state.Players.First(p => p.Id == player);
        foreach (var unit in state.Units.Where(u => u.Controller == player))
        {
            unit.RemainingMove = Catalog.EffectiveMove(unit.Type, ps);
            unit.HasMoved = false;
            unit.CameFromRegionId = null;
            unit.DisabledThisRound = false;
        }
    }

    public static void ResetMoves(GameState state, FactionId faction)
    {
        foreach (var player in state.Players.Where(p => p.Faction == faction))
        {
            ResetMoves(state, player.Id);
        }
    }

    public static void EnsurePlayers(GameState state)
    {
        if (state.Players.Count > 0)
        {
            return;
        }

        state.PlayerCount = 2;
        AddPlayers(state, state.Mode, 2);
        foreach (var region in state.Regions.Values)
        {
            region.Controller = region.Owner switch
            {
                FactionId.Concord => PlayerId.P0,
                FactionId.Combine => PlayerId.P1,
                _ => PlayerId.None
            };
        }

        foreach (var unit in state.Units)
        {
            unit.Controller = unit.Owner == FactionId.Combine ? PlayerId.P1 : PlayerId.P0;
        }

        if (state.Factions.TryGetValue(FactionId.Concord, out var concord))
        {
            state.Players[0].Credits = concord.Credits;
            state.Players[0].Researched = concord.Researched;
            state.Players[0].PendingDeploy = concord.PendingDeploy;
        }

        if (state.Factions.TryGetValue(FactionId.Combine, out var combine))
        {
            state.Players[1].Credits = combine.Credits;
            state.Players[1].Researched = combine.Researched;
            state.Players[1].PendingDeploy = combine.PendingDeploy;
            state.Players[1].IsHuman = combine.IsHuman;
        }

        state.ActivePlayer = state.ActiveFaction == FactionId.Combine ? PlayerId.P1 : PlayerId.P0;
    }

    private static void AddPlayers(GameState state, GameMode mode, int playerCount)
    {
        var credits = playerCount == 2 ? Catalog.StartingCredits : 14;
        void Add(PlayerId id, FactionId faction, bool human)
        {
            state.Players.Add(new PlayerState
            {
                Id = id,
                Faction = faction,
                Name = Catalog.PlayerName(id, faction),
                Credits = credits,
                IsHuman = human,
                Connected = true
            });
        }

        Add(PlayerId.P0, FactionId.Concord, true);
        Add(PlayerId.P1, FactionId.Combine, mode is not GameMode.SinglePlayer and not GameMode.Tutorial);
        if (playerCount >= 3)
        {
            Add(PlayerId.P2, FactionId.Concord, true);
        }

        if (playerCount >= 4)
        {
            Add(PlayerId.P3, FactionId.Combine, true);
        }
    }

    private static void AssignTerritory(GameState state, int playerCount)
    {
        void Give(string id, FactionId faction, PlayerId controller)
        {
            state.Regions[id].Owner = faction;
            state.Regions[id].Controller = controller;
        }

        if (playerCount == 2)
        {
            foreach (var id in ConcordStartRegions)
            {
                Give(id, FactionId.Concord, PlayerId.P0);
            }

            foreach (var id in CombineStartRegions)
            {
                Give(id, FactionId.Combine, PlayerId.P1);
            }

            return;
        }

        // Two main worlds stay with the senior commanders. Remaining starts are split.
        foreach (var id in new[] { "earth", "luna", "selene_gate", "sol_watch", "venus", "mercury" })
        {
            Give(id, FactionId.Concord, PlayerId.P0);
        }

        foreach (var id in new[] { "mars", "phobos" })
        {
            Give(id, FactionId.Concord, PlayerId.P2);
        }

        if (playerCount == 3)
        {
            foreach (var id in CombineStartRegions)
            {
                Give(id, FactionId.Combine, PlayerId.P1);
            }

            return;
        }

        foreach (var id in new[] { "titan", "saturn", "enceladus" })
        {
            Give(id, FactionId.Combine, PlayerId.P1);
        }

        foreach (var id in new[] { "ganymede", "callisto", "outer_lane", "neptune", "triton", "kuiper_a" })
        {
            Give(id, FactionId.Combine, PlayerId.P3);
        }
    }

    private static void PlaceStartingUnits(GameState state)
    {
        Place(state, "earth", UnitTypeId.IronLegion, 3);
        Place(state, "earth", UnitTypeId.NeedleSwarm, 2);
        Place(state, "earth", UnitTypeId.RailFrigate, 2);
        Place(state, "earth", UnitTypeId.AegisLattice, 1);
        Place(state, "earth", UnitTypeId.CipherLance, 1);
        Place(state, "luna", UnitTypeId.IronLegion, 2);
        Place(state, "luna", UnitTypeId.RailFrigate, 1);
        Place(state, "luna", UnitTypeId.HeliosLance, 1);
        Place(state, "mars", UnitTypeId.IronLegion, 2);
        Place(state, "mars", UnitTypeId.SiegeWalker, 1);
        Place(state, "mars", UnitTypeId.GhostCorvette, 1);
        Place(state, "venus", UnitTypeId.IronLegion, 1);
        Place(state, "venus", UnitTypeId.NeedleSwarm, 1);
        Place(state, "mercury", UnitTypeId.NeedleSwarm, 1);
        Place(state, "selene_gate", UnitTypeId.RailFrigate, 1);
        Place(state, "sol_watch", UnitTypeId.GhostCorvette, 1);
        Place(state, "phobos", UnitTypeId.RailFrigate, 1);

        Place(state, "titan", UnitTypeId.IronLegion, 3);
        Place(state, "titan", UnitTypeId.NeedleSwarm, 2);
        Place(state, "titan", UnitTypeId.RailFrigate, 2);
        Place(state, "titan", UnitTypeId.AegisLattice, 1);
        Place(state, "titan", UnitTypeId.CipherLance, 1);
        Place(state, "saturn", UnitTypeId.IronLegion, 2);
        Place(state, "saturn", UnitTypeId.RailFrigate, 1);
        Place(state, "saturn", UnitTypeId.HeliosLance, 1);
        Place(state, "ganymede", UnitTypeId.IronLegion, 2);
        Place(state, "ganymede", UnitTypeId.SiegeWalker, 1);
        Place(state, "ganymede", UnitTypeId.GhostCorvette, 1);
        Place(state, "callisto", UnitTypeId.IronLegion, 1);
        Place(state, "enceladus", UnitTypeId.NeedleSwarm, 1);
        Place(state, "neptune", UnitTypeId.IronLegion, 1);
        Place(state, "triton", UnitTypeId.RailFrigate, 1);
        Place(state, "outer_lane", UnitTypeId.GhostCorvette, 1);
        Place(state, "kuiper_a", UnitTypeId.NeedleSwarm, 1);
    }

    private static void Place(GameState state, string region, UnitTypeId type, int count)
    {
        var rs = state.Regions[region];
        for (var i = 0; i < count; i++)
        {
            state.Units.Add(new UnitInstance
            {
                Type = type,
                Owner = rs.Owner,
                Controller = rs.Controller,
                RegionId = region
            });
        }
    }
}
