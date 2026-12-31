namespace SolWar.Core;

public static class CombatResolver
{
    public static BattleState Start(GameState state, string regionId)
    {
        var units = state.Units.Where(u => u.RegionId == regionId).ToList();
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
        foreach (var unit in state.Units.Where(u => u.RegionId == battle.RegionId))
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
        var atkFaction = state.Factions[battle.Attacker];
        var defFaction = battle.Defender == FactionId.Neutral
            ? new FactionState { Id = FactionId.Neutral }
            : state.Factions[battle.Defender];

        var attackerHits = Fire(battle, attackers, attackers, atkFaction, attacking: true, rng);
        var defenderHits = Fire(battle, defenders, defenders, defFaction, attacking: false, rng);

        attackerHits = Math.Max(0, attackerHits - LatticeCount(defenders));
        defenderHits = Math.Max(0, defenderHits - LatticeCount(attackers));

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

        var unit = state.Units.FirstOrDefault(u => u.Id == unitId && u.RegionId == battle.RegionId);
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

            AssignCasualty(state, pick.Id);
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

        var sourceFaction = state.Factions[source];
        var disablesPerLance = sourceFaction.Researched.Contains(TechId.GhostProtocols) ? 2 : 1;
        var lances = Living(state, battle.RegionId, source).Count(u => u.Type == UnitTypeId.CipherLance);
        var budget = lances * disablesPerLance;
        if (budget <= 0)
        {
            return;
        }

        var hardened = state.Factions.TryGetValue(target, out var tf) && tf.Researched.Contains(TechId.HardenedCores);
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

            if (hardened && !unit.HardenedShrugUsed)
            {
                unit.HardenedShrugUsed = true;
                budget--;
                battle.Log.Add(new CombatLogEntry
                {
                    Round = battle.Round,
                    Text = $"{Catalog.Units[unit.Type].Name} shrugged off an intrusion thanks to Hardened Cores."
                });
                continue;
            }

            unit.DisabledThisRound = true;
            budget--;
            battle.Log.Add(new CombatLogEntry
            {
                Round = battle.Round,
                Text = $"{Catalog.Units[unit.Type].Name} was disabled by a Cipher Lance."
            });
        }
    }

    private static int Fire(
        BattleState battle,
        List<UnitInstance> firers,
        List<UnitInstance> allies,
        FactionState faction,
        bool attacking,
        IRng rng)
    {
        var hits = 0;
        foreach (var unit in firers)
        {
            var needed = attacking
                ? Catalog.EffectiveAttack(unit, faction, allies)
                : Catalog.EffectiveDefense(unit, faction, allies);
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

    private static int LatticeCount(List<UnitInstance> units) =>
        units.Count(u => u.Type == UnitTypeId.AegisLattice && !u.DisabledThisRound);

    private static List<UnitInstance> Living(GameState state, string regionId, FactionId owner) =>
        state.Units.Where(u => u.RegionId == regionId && u.Owner == owner).ToList();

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
