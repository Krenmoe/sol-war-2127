namespace SolWar.Core;

public sealed class AiOpponent
{
    private readonly GameEngine _engine;

    public AiOpponent(GameEngine engine)
    {
        _engine = engine;
    }

    public void PlayTurn()
    {
        var state = _engine.State;
        if (state.Victor is not null || _engine.Active.IsHuman)
        {
            return;
        }

        if (state.Phase != TurnPhase.ResearchBuild)
        {
            return;
        }

        var difficulty = Math.Clamp(_engine.State.AiDifficulty, 1, 10);
        if (difficulty <= 2 && _engine.Rng.Next(3) == 0)
        {
            _engine.TryQueueBuild(UnitTypeId.Infantry);
        }
        else
        {
            ResearchAndBuild();
        }
        _engine.EndPhase();
        DeployAndMove();
        _engine.EndPhase();
        Fight();
        _engine.EndPhase();
        _engine.EndPhase();
    }

    private void ResearchAndBuild()
    {
        var active = _engine.Active;
        TryBuyTech(active);

        var threatenedCapital = CapitalThreatened();
        var guard = 0;
        while (active.Credits >= 3 && guard++ < 40)
        {
            var pick = ChooseBuild(active, threatenedCapital);
            if (pick is null || !_engine.TryQueueBuild(pick.Value))
            {
                break;
            }
        }
    }

    private void TryBuyTech(PlayerState active)
    {
        TechId[] order =
        [
            TechId.CombinedArms,
            TechId.AerialRefueling,
            TechId.ReactiveArmor,
            TechId.PrecisionMunitions,
            TechId.ElectronicWarfare,
            TechId.HardenedCommand
        ];

        foreach (var tech in order)
        {
            if (active.Researched.Contains(tech))
            {
                continue;
            }

            var cost = Catalog.Techs[tech].Cost;
            var reserve = _engine.State.AiDifficulty >= 8 ? 4 : 10;
            if (active.Credits >= cost + reserve)
            {
                _engine.TryResearch(tech);
                return;
            }

            if (_engine.State.AiDifficulty >= 7)
            {
                foreach (var super in Catalog.Superweapons.Values)
                {
                    if (!active.Researched.Contains(super.Id) && active.Credits >= super.Cost + 6)
                    {
                        _engine.TryResearch(super.Id);
                        return;
                    }
                }
            }
        }
    }

    private UnitTypeId? ChooseBuild(PlayerState active, bool threatenedCapital)
    {
        if (threatenedCapital && active.Credits >= 4)
        {
            return active.Credits >= 8 && _engine.Rng.Next(2) == 0 ? UnitTypeId.Destroyer : UnitTypeId.Armor;
        }

        if (active.Credits >= 12 && Count(UnitTypeId.OrbitalPlatform) < 1 && _engine.State.AiDifficulty >= 6)
        {
            return UnitTypeId.OrbitalPlatform;
        }

        if (active.Credits >= 16 && Count(UnitTypeId.Bomber) < 2)
        {
            return UnitTypeId.Bomber;
        }

        if (active.Credits >= 10 && Count(UnitTypeId.Fighter) < 3)
        {
            return UnitTypeId.Fighter;
        }

        if (active.Credits >= 8)
        {
            return _engine.Rng.Next(3) == 0 ? UnitTypeId.Submarine : UnitTypeId.Destroyer;
        }

        if (active.Credits >= 6)
        {
            return UnitTypeId.Artillery;
        }

        if (active.Credits >= 5)
        {
            return UnitTypeId.CombatRobot;
        }

        if (active.Credits >= 4)
        {
            return UnitTypeId.Armor;
        }

        return active.Credits >= 3 ? UnitTypeId.Infantry : null;
    }

    private void DeployAndMove()
    {
        var factories = Catalog.Regions
            .Where(r => r.IsFactory && _engine.State.Regions[r.Id].Controller == _engine.State.ActivePlayer)
            .OrderByDescending(r => r.Income)
            .ToList();

        foreach (var (type, count) in _engine.Active.PendingDeploy.ToList())
        {
            var left = count;
            foreach (var factory in factories)
            {
                while (left > 0 && _engine.FactoryCapacityRemaining(factory.Id) > 0)
                {
                    var dest = DeploySpot(factory, type);
                    if (dest is null || !_engine.TryDeploy(dest, type))
                    {
                        break;
                    }

                    left--;
                }
            }
        }

        var movers = _engine.State.Units
            .Where(u => u.Controller == _engine.State.ActivePlayer && u.RemainingMove > 0)
            .OrderByDescending(u => Catalog.Units[u.Type].Move)
            .Select(u => u.Id)
            .ToList();

        foreach (var id in movers)
        {
            var unit = _engine.State.Units.FirstOrDefault(u => u.Id == id);
            if (unit is null || unit.RemainingMove <= 0)
            {
                continue;
            }

            var dest = ChooseDestination(unit);
            if (dest is null)
            {
                continue;
            }

            var guard = 0;
            while (unit.RemainingMove > 0 && unit.RegionId != dest && guard++ < 6)
            {
                var step = NextStep(unit, dest);
                if (step is null || !_engine.TryMove(unit.Id, step))
                {
                    break;
                }
            }
        }
    }

    private string? DeploySpot(RegionDef factory, UnitTypeId type)
    {
        if (Catalog.CanOccupy(type, factory.Kind))
        {
            return factory.Id;
        }

        return factory.Adjacent.FirstOrDefault(id => Catalog.CanOccupy(type, Catalog.RegionById[id].Kind));
    }

    private string? ChooseDestination(UnitInstance unit)
    {
        var me = _engine.State.ActiveFaction;
        var here = unit.RegionId;
        var capital = Catalog.CapitalOf(me);
        if (here == capital && CapitalThreatened() && Catalog.Units[unit.Type].Move > 0)
        {
            return capital;
        }

        var options = new List<(string Id, double Score)>();
        foreach (var region in Catalog.Regions)
        {
            if (!Catalog.CanOccupy(unit.Type, region.Kind))
            {
                continue;
            }

            var owner = _engine.State.Regions[region.Id].Owner;
            if (owner == me && region.Id != Catalog.CapitalOf(Catalog.Opponent(me)))
            {
                continue;
            }

            var dist = Distance(here, region.Id, unit);
            if (dist is null || dist > unit.RemainingMove + 2)
            {
                continue;
            }

            var defenders = _engine.State.Units.Where(u => u.RegionId == region.Id && u.Owner != me).ToList();
            var defPower = defenders.Sum(DefensePower);
            var myPower = AttackPower(unit) + _engine.State.Units
                .Where(u => u.Owner == me && u.RegionId == region.Id)
                .Sum(AttackPower);
            var value = region.Income * 2.0 + (region.IsKeyWorld ? 6 : 0) +
                        (region.Id == Catalog.CapitalOf(Catalog.Opponent(me)) ? 20 : 0);
            var odds = myPower / Math.Max(1.0, defPower);
            if (defenders.Count > 0 && odds < 0.85 && region.Id != Catalog.CapitalOf(Catalog.Opponent(me)))
            {
                continue;
            }

            var score = value * Math.Max(0.4, odds) / (1 + dist.Value);
            options.Add((region.Id, score));
        }

        return options.OrderByDescending(o => o.Score).Select(o => o.Id).FirstOrDefault();
    }

    private void Fight()
    {
        _engine.RefreshContested();
        foreach (var regionId in _engine.State.ContestedRegionIds.ToList())
        {
            _engine.BeginCombat(regionId);
            var guard = 0;
            while (_engine.State.ActiveBattle is { Finished: false } && guard++ < 30)
            {
                var battle = _engine.State.ActiveBattle;
                if (battle.AwaitingCasualties)
                {
                    _engine.AutoAssignCasualties();
                    continue;
                }

                var atk = _engine.State.Units.Where(u => u.RegionId == regionId && u.Owner == battle.Attacker).Sum(AttackPower);
                var def = _engine.State.Units.Where(u => u.RegionId == regionId && u.Owner == battle.Defender).Sum(DefensePower);
                if (battle.Round >= 1 && atk < def * 0.55 && atk < 6)
                {
                    if (_engine.Retreat())
                    {
                        break;
                    }
                }

                _engine.ResolveCombatRound();
            }

            if (_engine.State.ActiveBattle is not null)
            {
                _engine.CloseBattle();
            }
        }
    }

    private bool CapitalThreatened()
    {
        var me = _engine.State.ActiveFaction;
        var cap = Catalog.CapitalOf(me);
        if (_engine.State.Units.Any(u => u.RegionId == cap && u.Owner != me))
        {
            return true;
        }

        return Catalog.RegionById[cap].Adjacent.Any(adj =>
            _engine.State.Units.Any(u => u.RegionId == adj && u.Owner != me && u.Owner != FactionId.Neutral));
    }

    private int Count(UnitTypeId type) =>
        _engine.State.Units.Count(u => u.Owner == _engine.State.ActiveFaction && u.Type == type);

    private static double AttackPower(UnitInstance u) => Catalog.Units[u.Type].Attack + Catalog.Units[u.Type].Cost * 0.15;

    private static double DefensePower(UnitInstance u) => Catalog.Units[u.Type].Defense + Catalog.Units[u.Type].Cost * 0.15;

    private int? Distance(string from, string to, UnitInstance unit)
    {
        if (from == to)
        {
            return 0;
        }

        var q = new Queue<(string Id, int D)>();
        var seen = new HashSet<string> { from };
        q.Enqueue((from, 0));
        while (q.Count > 0)
        {
            var (id, d) = q.Dequeue();
            foreach (var adj in Catalog.RegionById[id].Adjacent)
            {
                if (!seen.Add(adj) || !Catalog.CanOccupy(unit.Type, Catalog.RegionById[adj].Kind))
                {
                    continue;
                }

                if (adj == to)
                {
                    return d + 1;
                }

                q.Enqueue((adj, d + 1));
            }
        }

        return null;
    }

    private string? NextStep(UnitInstance unit, string dest)
    {
        string? best = null;
        var bestDist = int.MaxValue;
        foreach (var adj in Catalog.RegionById[unit.RegionId].Adjacent)
        {
            if (!Catalog.CanOccupy(unit.Type, Catalog.RegionById[adj].Kind))
            {
                continue;
            }

            var d = Distance(adj, dest, unit);
            if (d is null)
            {
                continue;
            }

            if (d < bestDist)
            {
                bestDist = d.Value;
                best = adj;
            }
        }

        return best;
    }
}
