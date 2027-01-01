namespace SolWar.Core;

public static class CombatResolver
{
    public static BattleState Start(GameState state, string regionId)
    {
        var units = Participants(state, regionId);
        var attacker = state.ActiveFaction;
        var defenderUnits = units.Where(u => u.Owner != attacker).ToList();
        var defender = defenderUnits.Count == 0
            ? FactionId.Neutral
            : defenderUnits[0].Owner;

        var battle = new BattleState
        {
            RegionId = regionId,
            Attacker = attacker,
            Defender = defender,
            Round = 0
        };

        if (defenderUnits.Count == 0)
        {
            battle.Finished = true;
            battle.Winner = attacker;
            battle.Log.Add(new CombatLogEntry { Round = 0, Text = "Region occupied without resistance." });
            state.Regions[regionId].Owner = attacker;
            state.Regions[regionId].Controller = state.ActivePlayer;
            state.Regions[regionId].Contested = false;
        }

        state.ActiveBattle = battle;
        return battle;
    }

    public static void ResolveRound(GameState state, IRng rng)
    {
        var battle = state.ActiveBattle ?? throw new InvalidOperationException("No active battle.");
        if (battle.Finished || battle.AwaitingCasualties)
        {
            return;
        }

        battle.Round++;
        battle.LastShots.Clear();
        foreach (var unit in Participants(state, battle.RegionId))
        {
            unit.DisabledThisRound = false;
            if (battle.Round == 1)
            {
                unit.HardenedShrugUsed = false;
            }
        }

        ApplyEmp(state, battle, battle.Attacker, battle.Defender);
        ApplyEmp(state, battle, battle.Defender, battle.Attacker);

        var attackers = Living(state, battle.RegionId, battle.Attacker);
        var defenders = Living(state, battle.RegionId, battle.Defender);
        var attackerHits = Fire(state, battle, attackers, attackers, attacking: true, rng);
        var defenderHits = Fire(state, battle, defenders, defenders, attacking: false, rng);

        attackerHits = Math.Max(0, attackerHits - BatteryCancel(state, defenders));
        defenderHits = Math.Max(0, defenderHits - BatteryCancel(state, attackers));
        attackerHits += HypersonicBonus(state, battle, attackers, attacker: true);
        defenderHits += HypersonicBonus(state, battle, defenders, attacker: false);

        battle.PendingAttackerHits = attackerHits;
        battle.PendingDefenderHits = defenderHits;
        battle.Log.Add(new CombatLogEntry
        {
            Round = battle.Round,
            Text = $"Round {battle.Round}: attackers scored {attackerHits} hits, defenders scored {defenderHits} hits."
        });

        if (attackerHits == 0 && defenderHits == 0)
        {
            CheckBattleEnd(state, battle);
            return;
        }

        battle.AwaitingCasualties = true;
        battle.AttackerMustAssign = defenderHits > 0;
    }

    public static bool AssignCasualty(GameState state, Guid unitId)
    {
        var battle = state.ActiveBattle;
        if (battle is null || !battle.AwaitingCasualties)
        {
            return false;
        }

        var unit = Participants(state, battle.RegionId).FirstOrDefault(u => u.Id == unitId);
        if (unit is null)
        {
            return false;
        }

        if (battle.AttackerMustAssign)
        {
            if (unit.Owner != battle.Attacker || battle.PendingDefenderHits <= 0)
            {
                return false;
            }

            state.Units.Remove(unit);
            battle.PendingDefenderHits--;
        }
        else
        {
            if (unit.Owner != battle.Defender || battle.PendingAttackerHits <= 0)
            {
                return false;
            }

            state.Units.Remove(unit);
            battle.PendingAttackerHits--;
        }

        AdvanceCasualtyPhase(state, battle);
        return true;
    }

    public static void AutoAssignCasualties(GameState state)
    {
        var battle = state.ActiveBattle;
        if (battle is null)
        {
            return;
        }

        while (battle.AwaitingCasualties)
        {
            var owner = battle.AttackerMustAssign ? battle.Attacker : battle.Defender;
            var pick = Living(state, battle.RegionId, owner)
                .OrderBy(u => Catalog.Units[u.Type].Cost)
                .ThenBy(u => u.Type)
                .FirstOrDefault();
            if (pick is null)
            {
                if (battle.AttackerMustAssign)
                {
                    battle.PendingDefenderHits = 0;
                }
                else
                {
                    battle.PendingAttackerHits = 0;
                }

                AdvanceCasualtyPhase(state, battle);
                continue;
            }

            if (!AssignCasualty(state, pick.Id))
            {
                break;
            }
        }
    }

    public static bool Retreat(GameState state, string? destinationRegionId = null)
    {
        var battle = state.ActiveBattle;
        if (battle is null || battle.Finished)
        {
            return false;
        }

        if (battle.AwaitingCasualties)
        {
            AutoAssignCasualties(state);
            battle = state.ActiveBattle;
            if (battle is null || battle.Finished)
            {
                return true;
            }
        }

        var attackers = Living(state, battle.RegionId, battle.Attacker);
        if (attackers.Count == 0)
        {
            return false;
        }

        var dest = destinationRegionId ?? ChooseRetreat(state, battle);
        if (dest is null)
        {
            return false;
        }

        foreach (var unit in attackers)
        {
            if (Catalog.CanOccupy(unit.Type, Catalog.RegionById[dest].Kind))
            {
                unit.RegionId = dest;
                unit.RemainingMove = 0;
            }
        }

        battle.Finished = true;
        battle.Winner = battle.Defender;
        battle.Log.Add(new CombatLogEntry { Round = battle.Round, Text = $"Attacker retreated to {Catalog.RegionById[dest].Name}." });
        state.Regions[battle.RegionId].Contested = Living(state, battle.RegionId, battle.Attacker).Count > 0;
        return true;
    }

    public static void FinishIfIdle(GameState state)
    {
        if (state.ActiveBattle is { Finished: false, AwaitingCasualties: false } battle)
        {
            CheckBattleEnd(state, battle);
        }
    }

    private static void AdvanceCasualtyPhase(GameState state, BattleState battle)
    {
        if (battle.AttackerMustAssign && battle.PendingDefenderHits <= 0)
        {
            battle.AttackerMustAssign = false;
        }

        if (!battle.AttackerMustAssign && battle.PendingAttackerHits <= 0)
        {
            battle.AwaitingCasualties = false;
            CheckBattleEnd(state, battle);
            return;
        }

        if (battle.AttackerMustAssign && Living(state, battle.RegionId, battle.Attacker).Count == 0)
        {
            battle.PendingDefenderHits = 0;
            battle.AttackerMustAssign = false;
        }

        if (!battle.AttackerMustAssign && battle.PendingAttackerHits > 0 &&
            Living(state, battle.RegionId, battle.Defender).Count == 0)
        {
            battle.PendingAttackerHits = 0;
        }

        if (battle.PendingAttackerHits <= 0 && battle.PendingDefenderHits <= 0)
        {
            battle.AwaitingCasualties = false;
            CheckBattleEnd(state, battle);
        }
        else if (battle.AttackerMustAssign && battle.PendingDefenderHits <= 0)
        {
            battle.AttackerMustAssign = false;
            if (battle.PendingAttackerHits <= 0)
            {
                battle.AwaitingCasualties = false;
                CheckBattleEnd(state, battle);
            }
        }
    }

    private static void CheckBattleEnd(GameState state, BattleState battle)
    {
        var attackers = Living(state, battle.RegionId, battle.Attacker);
        var defenders = Living(state, battle.RegionId, battle.Defender);
        if (attackers.Count > 0 && defenders.Count > 0)
        {
            return;
        }

        battle.Finished = true;
        battle.AwaitingCasualties = false;
        if (attackers.Count > 0)
        {
            battle.Winner = battle.Attacker;
            state.Regions[battle.RegionId].Owner = battle.Attacker;
            state.Regions[battle.RegionId].Controller = attackers[0].Controller;
            battle.Log.Add(new CombatLogEntry { Round = battle.Round, Text = "Attacker holds the region." });
        }
        else if (defenders.Count > 0)
        {
            battle.Winner = battle.Defender;
            battle.Log.Add(new CombatLogEntry { Round = battle.Round, Text = "Defender holds the region." });
        }
        else
        {
            battle.Winner = null;
            state.Regions[battle.RegionId].Owner = FactionId.Neutral;
            state.Regions[battle.RegionId].Controller = PlayerId.None;
            battle.Log.Add(new CombatLogEntry { Round = battle.Round, Text = "Both sides were wiped out. The region is independent." });
        }

        state.Regions[battle.RegionId].Contested = false;
    }

    private static void ApplyEmp(GameState state, BattleState battle, FactionId source, FactionId target)
    {
        if (target == FactionId.Neutral && !state.Factions.ContainsKey(target))
        {
            // Neutral militia is not used; nothing to disable.
        }

        var lances = Living(state, battle.RegionId, source).Where(u => u.Type == UnitTypeId.CombatRobot).ToList();
        var budget = lances.Sum(l => TechOf(state, l).Researched.Contains(TechId.ElectronicWarfare) ? 2 : 1);
        if (budget <= 0)
        {
            return;
        }

        var candidates = Living(state, battle.RegionId, target)
            .Where(u => Catalog.Units[u.Type].IsAiControlled && !u.DisabledThisRound)
            .OrderByDescending(u => Catalog.Units[u.Type].Attack)
            .ThenByDescending(u => Catalog.Units[u.Type].Cost)
            .ToList();

        foreach (var unit in candidates)
        {
            if (budget <= 0)
            {
                break;
            }

            var hardened = TechOf(state, unit).Researched.Contains(TechId.HardenedCommand);
            if (hardened && !unit.HardenedShrugUsed)
            {
                unit.HardenedShrugUsed = true;
                budget--;
                battle.Log.Add(new CombatLogEntry
                {
                    Round = battle.Round,
                    Text = $"{Catalog.Units[unit.Type].Name} shrugged off suppression thanks to Hardened Command."
                });
                continue;
            }

            unit.DisabledThisRound = true;
            budget--;
            battle.Log.Add(new CombatLogEntry
            {
                Round = battle.Round,
                Text = $"{Catalog.Units[unit.Type].Name} was suppressed by a combat robot."
            });
        }
    }

    private static PlayerState TechOf(GameState state, UnitInstance unit)
    {
        CampaignSetup.EnsurePlayers(state);
        return state.Players.FirstOrDefault(p => p.Id == unit.Controller)
               ?? state.Players.First(p => p.Faction == unit.Owner);
    }

    private static int Fire(
        GameState state,
        BattleState battle,
        List<UnitInstance> firers,
        List<UnitInstance> allies,
        bool attacking,
        IRng rng)
    {
        var hits = 0;
        foreach (var unit in firers)
        {
            var tech = TechOf(state, unit);
            var needed = attacking
                ? Catalog.EffectiveAttack(unit, tech, allies)
                : Catalog.EffectiveDefense(unit, tech, allies);
            if (unit.DisabledThisRound)
            {
                battle.LastShots.Add(new ShotEvent
                {
                    SourceId = unit.Id,
                    SourceType = unit.Type,
                    SourceOwner = unit.Owner,
                    Roll = 0,
                    Needed = needed,
                    Hit = false,
                    Disabled = true
                });
                continue;
            }

            var roll = rng.RollD6();
            var hit = roll <= needed;
            if (hit)
            {
                hits++;
            }

            battle.LastShots.Add(new ShotEvent
            {
                SourceId = unit.Id,
                SourceType = unit.Type,
                SourceOwner = unit.Owner,
                Roll = roll,
                Needed = needed,
                Hit = hit,
                Disabled = false
            });
        }

        return hits;
    }

    private static int BatteryCancel(GameState state, List<UnitInstance> units) =>
        units.Where(u => u.Type == UnitTypeId.SamBattery && !u.DisabledThisRound)
            .Sum(u => TechOf(state, u).Researched.Contains(TechId.DirectedEnergy) ? 2 : 1);

    private static int HypersonicBonus(GameState state, BattleState battle, List<UnitInstance> units, bool attacker)
    {
        if (units.Count == 0)
        {
            return 0;
        }

        var ready = units.Any(u => TechOf(state, u).Researched.Contains(TechId.HypersonicGlide));
        if (!ready)
        {
            return 0;
        }

        if (attacker)
        {
            if (battle.AttackerHypersonicUsed)
            {
                return 0;
            }

            battle.AttackerHypersonicUsed = true;
        }
        else
        {
            if (battle.DefenderHypersonicUsed)
            {
                return 0;
            }

            battle.DefenderHypersonicUsed = true;
        }

        battle.Log.Add(new CombatLogEntry { Round = battle.Round, Text = "Hypersonic glide strike adds 2 hits." });
        return 2;
    }

    public static List<UnitInstance> Participants(GameState state, string regionId) =>
        state.Units.Where(u => u.RegionId == regionId || Catalog.IsOrbitalSupport(u, regionId)).ToList();

    private static List<UnitInstance> Living(GameState state, string regionId, FactionId owner) =>
        Participants(state, regionId).Where(u => u.Owner == owner).ToList();

    private static string? ChooseRetreat(GameState state, BattleState battle)
    {
        var from = battle.RegionId;
        foreach (var adj in Catalog.RegionById[from].Adjacent)
        {
            if (state.Regions[adj].Owner == battle.Attacker &&
                state.Units.All(u => u.RegionId != adj || u.Owner == battle.Attacker))
            {
                return adj;
            }
        }

        var came = state.Units
            .Where(u => u.RegionId == from && u.Owner == battle.Attacker)
            .Select(u => u.CameFromRegionId)
            .FirstOrDefault(id => id is not null);
        return came;
    }
}
