namespace SolWar.Core;

public static class CampaignSetup
{
    public static GameState CreateNew(GameMode mode, int seed, int playerCount = 2, int aiDifficulty = 5)
    {
        playerCount = Math.Clamp(playerCount, 2, 4);
        aiDifficulty = Math.Clamp(aiDifficulty, 1, 10);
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
            AiDifficulty = aiDifficulty,
            ActivePlayer = PlayerId.P0,
            ActiveFaction = FactionId.Maritime,
            Phase = TurnPhase.ResearchBuild,
            StatusMessage = "Maritime Alliance: Research and Build.",
            CampaignName = "World War 2027",
            Version = 3
        };

        state.Factions[FactionId.Maritime] = new FactionState { Id = FactionId.Maritime, Credits = 0, IsHuman = true };
        state.Factions[FactionId.Axis] = new FactionState
        {
            Id = FactionId.Axis,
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
        ApplyDifficultyOpening(state);
        ResetMoves(state, PlayerId.P0);
        if (mode == GameMode.Tutorial)
        {
            state.StatusMessage = TutorialScript.Steps[0].Prompt;
        }

        return state;
    }

    public static readonly string[] MaritimeStartRegions =
    [
        "alaska", "western_us", "washington", "canada", "united_kingdom", "western_europe",
        "japan", "south_korea", "australia", "philippines", "taiwan", "scandinavia", "eastern_nato",
        "north_atlantic", "north_pacific", "leo_americas", "leo_atlantic", "leo_pacific", "geo_west"
    ];

    public static readonly string[] AxisStartRegions =
    [
        "beijing", "china_interior", "south_china", "manchuria", "russia_west", "russia_east", "iran",
        "north_korea", "central_asia", "belarus", "north_sea", "leo_europe", "leo_asia", "geo_east"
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
        state.ActivePlayer = state.ActiveFaction == FactionId.Axis ? PlayerId.P1 : PlayerId.P0;
    }

    private static void AddPlayers(GameState state, GameMode mode, int playerCount)
    {
        var credits = playerCount == 2 ? Catalog.StartingCredits : 16;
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

        Add(PlayerId.P0, FactionId.Maritime, true);
        Add(PlayerId.P1, FactionId.Axis, mode is not GameMode.SinglePlayer and not GameMode.Tutorial);
        if (playerCount >= 3)
        {
            Add(PlayerId.P2, FactionId.Maritime, true);
        }

        if (playerCount >= 4)
        {
            Add(PlayerId.P3, FactionId.Axis, true);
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
            foreach (var id in MaritimeStartRegions)
            {
                Give(id, FactionId.Maritime, PlayerId.P0);
            }

            foreach (var id in AxisStartRegions)
            {
                Give(id, FactionId.Axis, PlayerId.P1);
            }

            return;
        }

        // US capital stays with the senior allied commander. China stays with the senior Axis commander.
        foreach (var id in new[] { "washington", "western_us", "alaska", "canada", "united_kingdom", "western_europe", "scandinavia", "eastern_nato", "north_atlantic", "leo_americas", "leo_atlantic", "geo_west" })
        {
            Give(id, FactionId.Maritime, PlayerId.P0);
        }

        foreach (var id in new[] { "japan", "south_korea", "australia", "philippines", "taiwan", "north_pacific", "leo_pacific" })
        {
            Give(id, FactionId.Maritime, PlayerId.P2);
        }

        if (playerCount == 3)
        {
            foreach (var id in AxisStartRegions)
            {
                Give(id, FactionId.Axis, PlayerId.P1);
            }

            return;
        }

        foreach (var id in new[] { "beijing", "china_interior", "south_china", "manchuria", "north_korea", "north_sea", "leo_asia", "geo_east" })
        {
            Give(id, FactionId.Axis, PlayerId.P1);
        }

        foreach (var id in new[] { "russia_west", "russia_east", "iran", "central_asia", "belarus", "leo_europe" })
        {
            Give(id, FactionId.Axis, PlayerId.P3);
        }
    }

    private static void PlaceStartingUnits(GameState state)
    {
        Place(state, "washington", UnitTypeId.Armor, 3);
        Place(state, "washington", UnitTypeId.Infantry, 3);
        Place(state, "washington", UnitTypeId.SamBattery, 1);
        Place(state, "washington", UnitTypeId.CombatRobot, 1);
        Place(state, "western_us", UnitTypeId.Armor, 2);
        Place(state, "western_us", UnitTypeId.Fighter, 1);
        Place(state, "canada", UnitTypeId.Infantry, 2);
        Place(state, "united_kingdom", UnitTypeId.Armor, 2);
        Place(state, "western_europe", UnitTypeId.Armor, 2);
        Place(state, "western_europe", UnitTypeId.Artillery, 1);
        Place(state, "eastern_nato", UnitTypeId.Armor, 2);
        Place(state, "eastern_nato", UnitTypeId.Infantry, 2);
        Place(state, "scandinavia", UnitTypeId.Infantry, 1);
        Place(state, "japan", UnitTypeId.Fighter, 1);
        Place(state, "japan", UnitTypeId.Armor, 2);
        Place(state, "south_korea", UnitTypeId.Armor, 2);
        Place(state, "south_korea", UnitTypeId.Infantry, 2);
        Place(state, "australia", UnitTypeId.Infantry, 2);
        Place(state, "taiwan", UnitTypeId.Infantry, 2);
        Place(state, "philippines", UnitTypeId.Infantry, 1);
        Place(state, "north_atlantic", UnitTypeId.Destroyer, 3);
        Place(state, "north_atlantic", UnitTypeId.Carrier, 1);
        Place(state, "north_atlantic", UnitTypeId.Battleship, 1);
        Place(state, "north_pacific", UnitTypeId.Carrier, 1);
        Place(state, "north_pacific", UnitTypeId.Destroyer, 2);
        Place(state, "north_pacific", UnitTypeId.Submarine, 1);
        Place(state, "indian_ocean", UnitTypeId.Destroyer, 1);
        Place(state, "leo_americas", UnitTypeId.Satellite, 1);
        Place(state, "leo_atlantic", UnitTypeId.SpaceFighter, 1);
        Place(state, "geo_west", UnitTypeId.OrbitalPlatform, 1);
        Place(state, "leo_pacific", UnitTypeId.Shuttle, 1);

        Place(state, "beijing", UnitTypeId.Armor, 3);
        Place(state, "beijing", UnitTypeId.Infantry, 3);
        Place(state, "beijing", UnitTypeId.SamBattery, 1);
        Place(state, "beijing", UnitTypeId.CombatRobot, 1);
        Place(state, "china_interior", UnitTypeId.Armor, 2);
        Place(state, "china_interior", UnitTypeId.Artillery, 1);
        Place(state, "south_china", UnitTypeId.Armor, 2);
        Place(state, "south_china", UnitTypeId.Fighter, 1);
        Place(state, "south_china", UnitTypeId.DroneSwarm, 1);
        Place(state, "belarus", UnitTypeId.Infantry, 2);
        Place(state, "beijing", UnitTypeId.Bomber, 1);
        Place(state, "manchuria", UnitTypeId.Armor, 2);
        Place(state, "russia_west", UnitTypeId.Armor, 3);
        Place(state, "russia_west", UnitTypeId.Artillery, 1);
        Place(state, "russia_west", UnitTypeId.Fighter, 1);
        Place(state, "russia_east", UnitTypeId.Infantry, 2);
        Place(state, "iran", UnitTypeId.Armor, 2);
        Place(state, "iran", UnitTypeId.Infantry, 2);
        Place(state, "north_korea", UnitTypeId.Infantry, 2);
        Place(state, "central_asia", UnitTypeId.Infantry, 1);
        Place(state, "north_sea", UnitTypeId.Submarine, 1);
        Place(state, "north_sea", UnitTypeId.Destroyer, 2);
        Place(state, "north_sea", UnitTypeId.Battleship, 1);
        Place(state, "leo_asia", UnitTypeId.Satellite, 1);
        Place(state, "leo_europe", UnitTypeId.SpaceFighter, 1);
        Place(state, "geo_east", UnitTypeId.OrbitalPlatform, 1);
    }

    private static void ApplyDifficultyOpening(GameState state)
    {
        if (state.Mode != GameMode.SinglePlayer)
        {
            return;
        }

        var ai = state.Players.First(p => p.Id == PlayerId.P1);
        if (state.AiDifficulty <= 3)
        {
            ai.Credits = Math.Max(8, ai.Credits - (4 - state.AiDifficulty) * 3);
        }
        else if (state.AiDifficulty >= 8)
        {
            ai.Credits += (state.AiDifficulty - 7) * 4;
            Place(state, "beijing", UnitTypeId.Armor, state.AiDifficulty - 7);
        }
    }

    private static void Place(GameState state, string region, UnitTypeId type, int count)
    {
        var rs = state.Regions[region];
        var owner = rs.Owner;
        var controller = rs.Controller;
        if (owner == FactionId.Neutral)
        {
            owner = type is UnitTypeId.Destroyer or UnitTypeId.Submarine or UnitTypeId.Carrier or UnitTypeId.Battleship
                ? FactionId.Maritime
                : FactionId.Neutral;
            controller = owner == FactionId.Maritime ? PlayerId.P0 : PlayerId.None;
        }

        for (var i = 0; i < count; i++)
        {
            state.Units.Add(new UnitInstance
            {
                Type = type,
                Owner = owner,
                Controller = controller,
                RegionId = region
            });
        }
    }
}
