namespace SolWar.Core;

public sealed class GameEngine
{
    public GameEngine(IRng rng)
    {
        Rng = rng;
        State = CampaignSetup.CreateNew(GameMode.SinglePlayer, 1);
    }

    public GameEngine(GameState state, IRng rng)
    {
        CampaignSetup.EnsurePlayers(state);
        State = state;
        Rng = rng;
    }

    public GameState State { get; private set; }
    public IRng Rng { get; }

    public void NewCampaign(GameMode mode, int seed, int playerCount = 2, int aiDifficulty = 5)
    {
        State = CampaignSetup.CreateNew(mode, seed, playerCount, aiDifficulty);
    }

    public PlayerState Active => State.Players.First(p => p.Id == State.ActivePlayer);

    public PlayerState Player(PlayerId id) => State.Players.First(p => p.Id == id);

    public IEnumerable<UnitInstance> UnitsIn(string regionId) =>
        State.Units.Where(u => u.RegionId == regionId);

    public int IncomeOf(PlayerId player) =>
        Catalog.Regions.Where(r => State.Regions[r.Id].Controller == player).Sum(r => r.Income);

    public int IncomeOf(FactionId faction) =>
        Catalog.Regions.Where(r => State.Regions[r.Id].Owner == faction).Sum(r => r.Income);

    public int KeyWorldsHeld(FactionId faction) =>
        Catalog.KeyWorldIds.Count(id => State.Regions[id].Owner == faction);

    public bool TryResearch(TechId tech)
    {
        if (State.Phase != TurnPhase.ResearchBuild || State.Victor is not null)
        {
            return Fail("Research is only available in the Research/Build phase.");
        }

        var def = Catalog.ResearchDef(tech);
        if (Active.Researched.Contains(tech))
        {
            return Fail($"{def.Name} is already complete.");
        }

        if (Active.Credits < def.Cost)
        {
            return Fail("Not enough credits.");
        }

        Active.Credits -= def.Cost;
        Active.Researched.Add(tech);
        State.StatusMessage = $"{Active.Name} completed {def.Name}.";
        return true;
    }

    public bool TryQueueBuild(UnitTypeId type, int count = 1)
    {
        if (State.Phase != TurnPhase.ResearchBuild || count <= 0)
        {
            return Fail("Units can only be queued during Research/Build.");
        }

        var cost = Catalog.Units[type].Cost * count;
        if (Active.Credits < cost)
        {
            return Fail("Not enough credits.");
        }

        Active.Credits -= cost;
        Active.PendingDeploy[type] = Active.PendingDeploy.GetValueOrDefault(type) + count;
        State.StatusMessage = $"Queued {count} {Catalog.Units[type].Name}.";
        if (type == UnitTypeId.Armor)
        {
            TutorialScript.Notify(State, "queue_armor");
        }

        return true;
    }

    public bool TryCancelBuild(UnitTypeId type, int count = 1)
    {
        if (State.Phase != TurnPhase.ResearchBuild)
        {
            return false;
        }

        var have = Active.PendingDeploy.GetValueOrDefault(type);
        if (have <= 0)
        {
            return false;
        }

        var n = Math.Min(count, have);
        Active.PendingDeploy[type] = have - n;
        if (Active.PendingDeploy[type] == 0)
        {
            Active.PendingDeploy.Remove(type);
        }

        Active.Credits += Catalog.Units[type].Cost * n;
        return true;
    }

    public int FactoryCapacityRemaining(string regionId)
    {
        var def = Catalog.RegionById[regionId];
        if (!def.IsFactory || State.Regions[regionId].Controller != State.ActivePlayer)
        {
            return 0;
        }

        var deployed = State.DeployedThisTurn.GetValueOrDefault(regionId);
        return Math.Max(0, def.Income - deployed);
    }

    public string? DeployFactoryFor(string regionId, UnitTypeId type)
    {
        if (!Catalog.RegionById.TryGetValue(regionId, out var dest) || !Catalog.CanOccupy(type, dest.Kind))
        {
            return null;
        }

        var domain = Catalog.Units[type].Domain;
        if (domain is UnitDomain.Ground or UnitDomain.Air)
        {
            return dest.IsFactory && State.Regions[regionId].Controller == State.ActivePlayer ? regionId : null;
        }

        foreach (var adj in dest.Adjacent)
        {
            if (Catalog.RegionById[adj].IsFactory && State.Regions[adj].Controller == State.ActivePlayer &&
                FactoryCapacityRemaining(adj) > 0)
            {
                return adj;
            }
        }

        return dest.Adjacent.FirstOrDefault(adj =>
            Catalog.RegionById[adj].IsFactory && State.Regions[adj].Controller == State.ActivePlayer);
    }

    public bool TryDeploy(string regionId, UnitTypeId type, int count = 1)
    {
        if (State.Phase != TurnPhase.DeployMove || count <= 0)
        {
            return Fail("Deployment happens in Deploy & Move.");
        }

        if (!Active.PendingDeploy.TryGetValue(type, out var pending) || pending < count)
        {
            return Fail("No queued units of that type.");
        }

        var region = Catalog.RegionById[regionId];
        if (!Catalog.CanOccupy(type, region.Kind))
        {
            return Fail("That unit cannot deploy to this region.");
        }

        var factoryId = DeployFactoryFor(regionId, type);
        if (factoryId is null || FactoryCapacityRemaining(factoryId) < count)
        {
            return Fail("Factory capacity exhausted or you do not control a factory that can place this piece.");
        }

        Active.PendingDeploy[type] = pending - count;
        if (Active.PendingDeploy[type] == 0)
        {
            Active.PendingDeploy.Remove(type);
        }

        for (var i = 0; i < count; i++)
        {
            State.Units.Add(new UnitInstance
            {
                Type = type,
                Owner = State.ActiveFaction,
                Controller = State.ActivePlayer,
                RegionId = regionId,
                RemainingMove = Catalog.EffectiveMove(type, Active),
                CameFromRegionId = regionId
            });
        }

        State.DeployedThisTurn[factoryId] = State.DeployedThisTurn.GetValueOrDefault(factoryId) + count;
        State.StatusMessage = $"Deployed {count} {Catalog.Units[type].Name} to {region.Name}.";
        if (type == UnitTypeId.Armor && regionId == "washington")
        {
            TutorialScript.Notify(State, "deploy_armor");
        }

        return true;
    }

    public bool TryMove(Guid unitId, string destinationId)
    {
        if (State.Phase != TurnPhase.DeployMove)
        {
            return Fail("Movement happens in Deploy & Move.");
        }

        var unit = State.Units.FirstOrDefault(u => u.Id == unitId);
        if (unit is null || unit.Controller != State.ActivePlayer)
        {
            return Fail("That unit cannot move.");
        }

        if (unit.RemainingMove <= 0)
        {
            return Fail("That unit has no movement left.");
        }

        var from = Catalog.RegionById[unit.RegionId];
        if (!from.Adjacent.Contains(destinationId))
        {
            return Fail("Destination is not adjacent.");
        }

        var destDef = Catalog.RegionById[destinationId];
        if (!Catalog.CanOccupy(unit.Type, destDef.Kind))
        {
            return Fail("That unit cannot enter this region.");
        }

        var enemyPresent = State.Units.Any(u => u.RegionId == destinationId && u.Owner != State.ActiveFaction);
        unit.CameFromRegionId = unit.RegionId;
        unit.RegionId = destinationId;
        unit.RemainingMove -= 1;
        unit.HasMoved = true;

        if (enemyPresent)
        {
            unit.RemainingMove = 0;
            State.Regions[destinationId].Contested = true;
        }

        RefreshContested();
        State.StatusMessage = $"{Catalog.Units[unit.Type].Name} moved to {destDef.Name}.";
        if (destinationId == "southeast_asia")
        {
            TutorialScript.Notify(State, "move_sea");
        }

        return true;
    }

    public bool TryMoveStack(string fromId, string toId, IReadOnlyCollection<Guid>? unitIds = null)
    {
        var movers = State.Units
            .Where(u => u.RegionId == fromId && u.Controller == State.ActivePlayer && u.RemainingMove > 0)
            .Where(u => unitIds is null || unitIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToList();
        var moved = 0;
        foreach (var id in movers)
        {
            if (TryMove(id, toId))
            {
                moved++;
            }
        }

        return moved > 0;
    }

    public bool BeginCombat(string regionId)
    {
        if (State.Phase != TurnPhase.Combat)
        {
            return Fail("Combat is resolved in the Combat phase.");
        }

        RefreshContested();
        if (!State.ContestedRegionIds.Contains(regionId) && !NeedsOccupation(regionId))
        {
            return Fail("That region is not contested.");
        }

        CombatResolver.Start(State, regionId);
        if (State.ActiveBattle is { Finished: true })
        {
            CloseBattle();
        }

        return true;
    }

    public bool ResolveCombatRound()
    {
        if (State.ActiveBattle is null || State.ActiveBattle.Finished)
        {
            return false;
        }

        CombatResolver.ResolveRound(State, Rng);
        if (State.ActiveBattle.Finished)
        {
            CloseBattle();
        }

        return true;
    }

    public bool AssignCasualty(Guid unitId) => CombatResolver.AssignCasualty(State, unitId);

    public void AutoAssignCasualties()
    {
        CombatResolver.AutoAssignCasualties(State);
        if (State.ActiveBattle is { Finished: true })
        {
            CloseBattle();
        }
    }

    public bool Retreat()
    {
        var ok = CombatResolver.Retreat(State);
        if (ok && State.ActiveBattle is { Finished: true })
        {
            CloseBattle();
        }

        return ok;
    }

    public void CloseBattle()
    {
        if (State.ActiveBattle is null)
        {
            return;
        }

        var regionId = State.ActiveBattle.RegionId;
        State.ActiveBattle = null;
        RefreshContested();
        OccupyIfAbandoned(regionId);
        RefreshContested();
        TutorialScript.Notify(State, "battle_done");
    }

    public bool CollectIncome()
    {
        if (State.Phase != TurnPhase.Income)
        {
            return Fail("Income is collected in the Income phase.");
        }

        var gain = IncomeOf(State.ActivePlayer);
        if (Active.Researched.Contains(TechId.SpaceSensors))
        {
            gain += 2;
        }

        Active.Credits += gain;
        State.StatusMessage = $"{Active.Name} collected {gain} credits.";
        CheckVictory();
        return true;
    }

    public bool EndPhase()
    {
        if (State.Victor is not null)
        {
            State.Phase = TurnPhase.GameOver;
            return true;
        }

        switch (State.Phase)
        {
            case TurnPhase.ResearchBuild:
                State.Phase = TurnPhase.DeployMove;
                State.StatusMessage = $"{Active.Name}: Deploy and Move.";
                TutorialScript.Notify(State, "phase_deploy");
                return true;
            case TurnPhase.DeployMove:
                RefundUndeployed();
                RefreshContested();
                OccupyUncontestedCaptures();
                RefreshContested();
                State.Phase = TurnPhase.Combat;
                State.StatusMessage = State.ContestedRegionIds.Count == 0
                    ? "No battles this turn. End the Combat phase to collect income."
                    : $"{Active.Name}: Combat.";
                TutorialScript.Notify(State, "phase_combat");
                return true;
            case TurnPhase.Combat:
                if (State.ActiveBattle is { Finished: false })
                {
                    return Fail("Finish the current battle first.");
                }

                AutoResolveRemainingBattles();
                State.Phase = TurnPhase.Income;
                State.StatusMessage = $"{Active.Name}: Collect income.";
                TutorialScript.Notify(State, "phase_income");
                return true;
            case TurnPhase.Income:
                CollectIncome();
                if (State.Victor is not null)
                {
                    State.Phase = TurnPhase.GameOver;
                    return true;
                }

                AdvanceTurn();
                TutorialScript.Notify(State, "turn_done");
                return true;
            default:
                return false;
        }
    }

    public void CheckVictory()
    {
        foreach (var faction in new[] { FactionId.Maritime, FactionId.Axis })
        {
            var enemy = Catalog.Opponent(faction);
            if (State.Regions[Catalog.CapitalOf(enemy)].Owner == faction)
            {
                State.Victor = faction;
                State.VictoryReason = $"{Catalog.FactionName(faction)} seized {Catalog.RegionById[Catalog.CapitalOf(enemy)].Name}.";
                State.Phase = TurnPhase.GameOver;
                return;
            }

            if (KeyWorldsHeld(faction) >= Catalog.KeyWorldsToWin)
            {
                State.Victor = faction;
                State.VictoryReason = $"{Catalog.FactionName(faction)} holds {KeyWorldsHeld(faction)} key worlds.";
                State.Phase = TurnPhase.GameOver;
                return;
            }
        }
    }

    public void RefreshContested()
    {
        State.ContestedRegionIds.Clear();
        foreach (var region in State.Regions.Values)
        {
            var present = CombatResolver.Participants(State, region.Id);
            var owners = present.Select(u => u.Owner).Distinct().ToList();
            var fight = owners.Contains(State.ActiveFaction) && owners.Any(o => o != State.ActiveFaction);
            var invade = State.Units.Any(u => u.RegionId == region.Id && u.Owner == State.ActiveFaction) &&
                         (region.Owner != State.ActiveFaction || present.Any(u => u.Owner != State.ActiveFaction));
            region.Contested = fight || (invade && State.Phase is TurnPhase.Combat or TurnPhase.DeployMove);
            if (State.Phase == TurnPhase.Combat && (fight || NeedsOccupation(region.Id)))
            {
                State.ContestedRegionIds.Add(region.Id);
            }
        }
    }

    private bool NeedsOccupation(string regionId)
    {
        var region = State.Regions[regionId];
        var mine = State.Units.Any(u => u.RegionId == regionId && u.Owner == State.ActiveFaction);
        var theirs = CombatResolver.Participants(State, regionId).Any(u => u.Owner != State.ActiveFaction);
        return mine && !theirs && region.Owner != State.ActiveFaction;
    }

    private void OccupyUncontestedCaptures()
    {
        foreach (var region in State.Regions.Values.ToList())
        {
            OccupyIfAbandoned(region.Id);
        }
    }

    private void OccupyIfAbandoned(string regionId)
    {
        var region = State.Regions[regionId];
        var mine = State.Units.Any(u => u.RegionId == regionId && u.Owner == State.ActiveFaction);
        var physicalTheirs = State.Units.Where(u => u.RegionId == regionId && u.Owner != State.ActiveFaction).ToList();
        var supported = CombatResolver.Participants(State, regionId).Any(u => u.Owner != State.ActiveFaction);
        if (mine && !supported)
        {
            region.Owner = State.ActiveFaction;
            var occupier = State.Units.FirstOrDefault(u => u.RegionId == regionId && u.Controller == State.ActivePlayer)
                           ?? State.Units.First(u => u.RegionId == regionId && u.Owner == State.ActiveFaction);
            region.Controller = occupier.Controller;
            region.Contested = false;
        }
        else if (!mine && physicalTheirs.Count > 0)
        {
            var holder = physicalTheirs[0];
            region.Owner = holder.Owner;
            region.Controller = holder.Controller;
            region.Contested = false;
        }
    }

    private void AutoResolveRemainingBattles()
    {
        RefreshContested();
        foreach (var regionId in State.ContestedRegionIds.ToList())
        {
            BeginCombat(regionId);
            var guard = 0;
            while (State.ActiveBattle is { Finished: false } && guard++ < 40)
            {
                if (State.ActiveBattle.AwaitingCasualties)
                {
                    AutoAssignCasualties();
                }
                else
                {
                    ResolveCombatRound();
                }
            }

            if (State.ActiveBattle is not null)
            {
                CloseBattle();
            }
        }
    }

    private void RefundUndeployed()
    {
        foreach (var (type, count) in Active.PendingDeploy.ToList())
        {
            Active.Credits += Catalog.Units[type].Cost * count;
        }

        Active.PendingDeploy.Clear();
    }

    private void AdvanceTurn()
    {
        var order = State.Players.Select(p => p.Id).OrderBy(id => (int)id).ToList();
        var idx = order.IndexOf(State.ActivePlayer);
        var next = order[(idx + 1) % order.Count];
        if (next == PlayerId.P0)
        {
            State.TurnNumber++;
        }

        State.ActivePlayer = next;
        State.ActiveFaction = Player(next).Faction;
        State.Phase = TurnPhase.ResearchBuild;
        CampaignSetup.ResetMoves(State, next);
        State.DeployedThisTurn.Clear();
        RefreshContested();
        State.StatusMessage = $"{Player(next).Name}: Research and Build.";
    }

    private bool Fail(string message)
    {
        State.StatusMessage = message;
        return false;
    }
}
