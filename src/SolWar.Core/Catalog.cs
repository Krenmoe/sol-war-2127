namespace SolWar.Core;

public static class Catalog
{
    public const string MaritimeName = "Maritime Alliance";
    public const string AxisName = "Continental Axis";
    public const string MaritimeCapitalId = "washington";
    public const string AxisCapitalId = "beijing";
    public const int KeyWorldsToWin = 10;
    public const int StartingCredits = 20;

    public static readonly IReadOnlyDictionary<UnitTypeId, UnitDef> Units = new Dictionary<UnitTypeId, UnitDef>
    {
        [UnitTypeId.Infantry] = U(UnitTypeId.Infantry, "Infantry", "Inf", "Ground", UnitDomain.Ground, 3, 1, 2, 1, true,
            "Rifle formations. Board-game stats only. Holds land and cities."),
        [UnitTypeId.Armor] = U(UnitTypeId.Armor, "Main Battle Tank", "Tank", "Ground", UnitDomain.Ground, 5, 3, 3, 2, true,
            "Tank counters in the Abrams / Type 99 / T-90 class. Game stats, not real performance data."),
        [UnitTypeId.Artillery] = U(UnitTypeId.Artillery, "Rocket Artillery", "Rkt", "Ground", UnitDomain.Ground, 4, 3, 2, 1, true,
            "Rocket artillery counters in the HIMARS / PCL-191 class. Game stats, not real performance data."),
        [UnitTypeId.CombatRobot] = U(UnitTypeId.CombatRobot, "Combat Robot", "Bot", "Ground", UnitDomain.Ground, 5, 2, 2, 1, true,
            "Unmanned ground pieces. At the start of each combat round, each combat robot suppresses one enemy piece."),
        [UnitTypeId.DroneSwarm] = U(UnitTypeId.DroneSwarm, "Drone Swarm", "Drn", "Air", UnitDomain.Air, 4, 2, 1, 2, true,
            "Air drone pieces. They can cross land and sea within their move."),
        [UnitTypeId.Battleship] = U(UnitTypeId.Battleship, "Battleship", "BB", "Sea", UnitDomain.Sea, 14, 4, 4, 2, true,
            "Heavy sea pieces. They stay in sea zones."),
        [UnitTypeId.Satellite] = U(UnitTypeId.Satellite, "Satellite", "Sat", "Space", UnitDomain.Space, 6, 1, 2, 2, true,
            "Orbital pieces. They stay in space zones and can support a battle in an adjacent territory below."),
        [UnitTypeId.OrbitalPlatform] = U(UnitTypeId.OrbitalPlatform, "Orbital Weapons Platform", "OWP", "Space", UnitDomain.Space, 12, 3, 3, 1, true,
            "Orbital strike pieces. They remain in space and can fire into an adjacent battle below."),
        [UnitTypeId.SpaceFighter] = U(UnitTypeId.SpaceFighter, "Space Fighter", "SpF", "Space", UnitDomain.Space, 9, 3, 2, 3, true,
            "Fast orbital pieces. Space zones only."),
        [UnitTypeId.Shuttle] = U(UnitTypeId.Shuttle, "Shuttle", "Sht", "Space", UnitDomain.Space, 7, 1, 2, 2, true,
            "Lift pieces that move between orbital zones. They do not land."),
        [UnitTypeId.Destroyer] = U(UnitTypeId.Destroyer, "Guided-Missile Destroyer", "DDG", "Naval", UnitDomain.Sea, 8, 3, 3, 2, true,
            "Destroyer counters in the Burke / Type 055 class. Game stats, not real performance data."),
        [UnitTypeId.Submarine] = U(UnitTypeId.Submarine, "Attack Submarine", "SSN", "Naval", UnitDomain.Sea, 6, 3, 2, 3, true,
            "Attack submarine counters in the Virginia / Yasen class. Game stats, not real performance data."),
        [UnitTypeId.Carrier] = U(UnitTypeId.Carrier, "Aircraft Carrier", "CVN", "Naval", UnitDomain.Sea, 12, 1, 3, 2, true,
            "Carrier counters. While a Carrier is present, friendly fighter wings in the same battle gain +1 defense."),
        [UnitTypeId.Bomber] = U(UnitTypeId.Bomber, "Strategic Bomber", "Bmb", "Air", UnitDomain.Air, 14, 4, 2, 3, true,
            "Bomber counters in the B-21 / H-20 class. High strike, thinner defense. Game stats only."),
        [UnitTypeId.Fighter] = U(UnitTypeId.Fighter, "Multirole Fighter", "Ftr", "Air", UnitDomain.Air, 10, 3, 3, 3, true,
            "Fighter counters in the F-35 / J-20 class. Long move across land and sea. Game stats only."),
        [UnitTypeId.SamBattery] = U(UnitTypeId.SamBattery, "Air Defense Battery", "AD", "Air defense", UnitDomain.Ground, 5, 1, 3, 0, true,
            "Static SAM counters in the Patriot / S-400 / HQ-9 class. Cannot move. Each battery cancels one incoming hit per round.")
    };

    public static readonly IReadOnlyDictionary<TechId, TechDef> Techs = new Dictionary<TechId, TechDef>
    {
        [TechId.CombinedArms] = T(TechId.CombinedArms, "Combined Arms", 8, "Infantry, Armor, and Artillery gain +1 attack."),
        [TechId.ReactiveArmor] = T(TechId.ReactiveArmor, "Reactive Armor", 10, "Main Battle Tanks gain +1 defense."),
        [TechId.PrecisionMunitions] = T(TechId.PrecisionMunitions, "Precision Munitions", 12, "Rocket Artillery, Destroyers, Fighters, and Bombers gain +1 attack."),
        [TechId.ElectronicWarfare] = T(TechId.ElectronicWarfare, "Electronic Warfare", 8, "Combat robots suppress two enemy pieces per round and gain +1 defense."),
        [TechId.AerialRefueling] = T(TechId.AerialRefueling, "Aerial Refueling", 8, "Air Wings and naval units gain +1 move."),
        [TechId.HardenedCommand] = T(TechId.HardenedCommand, "Hardened Command", 10, "The first suppression against each of your counters in a battle is ignored.")
    };

    public static readonly IReadOnlyDictionary<TechId, TechDef> Superweapons = new Dictionary<TechId, TechDef>
    {
        [TechId.HypersonicGlide] = T(TechId.HypersonicGlide, "Hypersonic Glide Corps", 16,
            "Future hypersonic strike program. Once per battle, your side adds 2 automatic hits. Board-game effect only."),
        [TechId.DirectedEnergy] = T(TechId.DirectedEnergy, "Directed-Energy Grid", 14,
            "Future laser air defense. Each of your Air Defense Batteries cancels 2 incoming hits instead of 1."),
        [TechId.CollaborativeAircraft] = T(TechId.CollaborativeAircraft, "Collaborative Combat Aircraft", 14,
            "Future loyal-wingman drones. Multirole Fighters gain +1 attack."),
        [TechId.RailBattery] = T(TechId.RailBattery, "Electromagnetic Rail Battery", 15,
            "Future shipboard railguns. Guided-Missile Destroyers gain +1 attack."),
        [TechId.SpaceSensors] = T(TechId.SpaceSensors, "Space Sensor Mesh", 12,
            "Future orbital sensing. You collect +2 income each turn.")
    };

    public static IEnumerable<TechDef> AllResearch => Techs.Values.Concat(Superweapons.Values);

    public static TechDef ResearchDef(TechId id) =>
        Techs.TryGetValue(id, out var tech) ? tech : Superweapons[id];

    public static readonly IReadOnlyList<RegionDef> Regions = LinkOrbits(ApplyGeo(BuildRegions()));
    public static readonly IReadOnlyDictionary<string, RegionDef> RegionById =
        Regions.ToDictionary(r => r.Id, StringComparer.Ordinal);
    public static readonly IReadOnlyList<string> KeyWorldIds =
        Regions.Where(r => r.IsKeyWorld).Select(r => r.Id).ToArray();

    public static string FactionName(FactionId id) => id switch
    {
        FactionId.Maritime => MaritimeName,
        FactionId.Axis => AxisName,
        _ => "Neutral"
    };

    public static FactionId Opponent(FactionId id) =>
        id == FactionId.Maritime ? FactionId.Axis : FactionId.Maritime;

    public static string CapitalOf(FactionId id) =>
        id == FactionId.Maritime ? MaritimeCapitalId : AxisCapitalId;

    public static bool CanOccupy(UnitTypeId type, RegionKind kind)
    {
        var domain = Units[type].Domain;
        return domain switch
        {
            UnitDomain.Ground => kind == RegionKind.Land,
            UnitDomain.Sea => kind is RegionKind.Sea or RegionKind.Strait,
            UnitDomain.Air => kind is RegionKind.Land or RegionKind.Sea or RegionKind.Strait,
            UnitDomain.Space => kind == RegionKind.Orbit,
            _ => false
        };
    }

    public static bool IsOrbitalSupport(UnitInstance unit, string battleRegionId)
    {
        if (Units[unit.Type].Domain != UnitDomain.Space)
        {
            return false;
        }

        var battle = RegionById[battleRegionId];
        return battle.Kind != RegionKind.Orbit && battle.Adjacent.Contains(unit.RegionId);
    }

    public static int EffectiveMove(UnitTypeId type, PlayerState player)
    {
        var move = Units[type].Move;
        if (move > 0 && Units[type].Domain is UnitDomain.Sea or UnitDomain.Air or UnitDomain.Space &&
            player.Researched.Contains(TechId.AerialRefueling))
        {
            move += 1;
        }

        return move;
    }

    public static int EffectiveMove(UnitTypeId type, FactionState faction) =>
        EffectiveMove(type, new PlayerState { Researched = faction.Researched });

    public static int EffectiveAttack(UnitInstance unit, PlayerState player, IReadOnlyList<UnitInstance> allies)
    {
        var def = Units[unit.Type];
        var atk = def.Attack;
        if (player.Researched.Contains(TechId.CombinedArms) &&
            unit.Type is UnitTypeId.Infantry or UnitTypeId.Armor or UnitTypeId.Artillery)
        {
            atk += 1;
        }

        if (player.Researched.Contains(TechId.PrecisionMunitions) &&
            unit.Type is UnitTypeId.Artillery or UnitTypeId.Destroyer or UnitTypeId.Fighter or UnitTypeId.Bomber)
        {
            atk += 1;
        }

        if (player.Researched.Contains(TechId.CollaborativeAircraft) && unit.Type == UnitTypeId.Fighter)
        {
            atk += 1;
        }

        if (player.Researched.Contains(TechId.RailBattery) && unit.Type == UnitTypeId.Destroyer)
        {
            atk += 1;
        }

        return Math.Clamp(atk, 1, 5);
    }

    public static int EffectiveAttack(UnitInstance unit, FactionState faction, IReadOnlyList<UnitInstance> allies) =>
        EffectiveAttack(unit, new PlayerState { Researched = faction.Researched }, allies);

    public static int EffectiveDefense(UnitInstance unit, PlayerState player, IReadOnlyList<UnitInstance> allies)
    {
        var def = Units[unit.Type];
        var defense = def.Defense;
        if (player.Researched.Contains(TechId.ReactiveArmor) &&
            unit.Type is UnitTypeId.Armor)
        {
            defense += 1;
        }

        if (player.Researched.Contains(TechId.ElectronicWarfare) && unit.Type == UnitTypeId.CombatRobot)
        {
            defense += 1;
        }

        if (unit.Type == UnitTypeId.Fighter && allies.Any(a => a.Type == UnitTypeId.Carrier && a.Owner == unit.Owner))
        {
            defense += 1;
        }

        return Math.Clamp(defense, 1, 5);
    }

    public static int EffectiveDefense(UnitInstance unit, FactionState faction, IReadOnlyList<UnitInstance> allies) =>
        EffectiveDefense(unit, new PlayerState { Researched = faction.Researched }, allies);

    public static string PlayerName(PlayerId id, FactionId faction) =>
        $"{FactionName(faction)} Commander {(int)id + 1}";

    public static string DifficultyName(int level) => level switch
    {
        1 => "Recruit",
        2 => "Militia",
        3 => "Regular",
        4 => "Veteran",
        5 => "Elite",
        6 => "Commander",
        7 => "Strategist",
        8 => "Warlord",
        9 => "Grandmaster",
        _ => "Impossible"
    };

    private static UnitDef U(UnitTypeId id, string name, string shortName, string role, UnitDomain domain,
        int cost, int atk, int def, int move, bool ai, string codex) => new()
    {
        Id = id, Name = name, ShortName = shortName, Role = role, Domain = domain,
        Cost = cost, Attack = atk, Defense = def, Move = move, IsAiControlled = ai, Codex = codex
    };

    private static TechDef T(TechId id, string name, int cost, string codex) =>
        new() { Id = id, Name = name, Cost = cost, Codex = codex };

    private static IReadOnlyList<RegionDef> LinkOrbits(IReadOnlyList<RegionDef> regions)
    {
        var links = new Dictionary<string, string[]>
        {
            ["leo_americas"] = ["alaska", "western_us", "washington", "canada", "mexico", "latin_america", "north_pacific", "north_atlantic", "leo_atlantic", "leo_pacific", "geo_west"],
            ["leo_atlantic"] = ["north_atlantic", "united_kingdom", "western_europe", "west_africa", "scandinavia", "leo_americas", "leo_europe", "geo_west"],
            ["leo_europe"] = ["north_sea", "scandinavia", "eastern_nato", "belarus", "russia_west", "mediterranean", "leo_atlantic", "leo_asia", "geo_east"],
            ["leo_asia"] = ["russia_east", "central_asia", "iran", "india", "china_interior", "beijing", "japan", "south_korea", "leo_europe", "leo_pacific", "geo_east"],
            ["leo_pacific"] = ["north_pacific", "south_pacific", "australia", "philippines", "taiwan", "southeast_asia", "indian_ocean", "leo_americas", "leo_asia", "geo_east"],
            ["geo_west"] = ["leo_americas", "leo_atlantic", "lunar"],
            ["geo_east"] = ["leo_europe", "leo_asia", "leo_pacific", "lunar"],
            ["lunar"] = ["geo_west", "geo_east"]
        };

        var byId = regions.ToDictionary(r => r.Id, StringComparer.Ordinal);
        foreach (var (orbit, neighbors) in links)
        {
            foreach (var n in neighbors)
            {
                if (!byId.ContainsKey(n) && !links.ContainsKey(n))
                {
                    throw new InvalidOperationException($"Orbit link {orbit} -> {n} is missing.");
                }
            }
        }

        return regions.Select(r =>
        {
            var adj = r.Adjacent.ToList();
            foreach (var (orbit, neighbors) in links)
            {
                if (r.Id == orbit)
                {
                    adj.AddRange(neighbors);
                }
                else if (neighbors.Contains(r.Id))
                {
                    adj.Add(orbit);
                }
            }

            return new RegionDef
            {
                Id = r.Id,
                Name = r.Name,
                Body = r.Body,
                Kind = r.Kind,
                Income = r.Income,
                IsKeyWorld = r.IsKeyWorld,
                IsFactory = r.IsFactory,
                MapX = r.MapX,
                MapY = r.MapY,
                Lat = r.Lat,
                Lon = r.Lon,
                Adjacent = adj.Distinct().ToArray(),
                Codex = r.Codex
            };
        }).ToArray();
    }

    private static IReadOnlyList<RegionDef> ApplyGeo(IReadOnlyList<RegionDef> regions)
    {
        var geo = new Dictionary<string, (float Lat, float Lon)>
        {
            ["alaska"] = (64.2f, -153.0f),
            ["western_us"] = (40.0f, -115.0f),
            ["washington"] = (38.9f, -77.0f),
            ["canada"] = (56.0f, -96.0f),
            ["mexico"] = (23.6f, -102.5f),
            ["latin_america"] = (-14.0f, -58.0f),
            ["north_atlantic"] = (40.0f, -40.0f),
            ["united_kingdom"] = (54.0f, -2.5f),
            ["north_sea"] = (56.5f, 3.0f),
            ["scandinavia"] = (62.0f, 15.0f),
            ["western_europe"] = (48.5f, 5.0f),
            ["eastern_nato"] = (52.2f, 21.0f),
            ["belarus"] = (53.7f, 28.0f),
            ["mediterranean"] = (36.0f, 15.0f),
            ["west_africa"] = (10.0f, -4.0f),
            ["east_africa"] = (-2.0f, 37.0f),
            ["middle_east"] = (26.0f, 45.0f),
            ["iran"] = (32.4f, 53.7f),
            ["russia_west"] = (55.8f, 37.6f),
            ["russia_east"] = (62.0f, 129.0f),
            ["central_asia"] = (45.0f, 66.0f),
            ["pakistan"] = (30.4f, 69.3f),
            ["india"] = (22.0f, 79.0f),
            ["china_interior"] = (34.5f, 104.0f),
            ["south_china"] = (23.1f, 113.3f),
            ["beijing"] = (39.9f, 116.4f),
            ["manchuria"] = (45.8f, 126.5f),
            ["north_korea"] = (40.3f, 127.5f),
            ["south_korea"] = (36.5f, 127.9f),
            ["japan"] = (36.2f, 138.3f),
            ["taiwan"] = (23.7f, 121.0f),
            ["philippines"] = (12.9f, 122.0f),
            ["southeast_asia"] = (13.7f, 104.9f),
            ["australia"] = (-25.3f, 133.8f),
            ["north_pacific"] = (32.0f, 168.0f),
            ["south_pacific"] = (-18.0f, 175.0f),
            ["indian_ocean"] = (-12.0f, 78.0f),
            ["leo_americas"] = (48.0f, -100.0f),
            ["leo_atlantic"] = (42.0f, -30.0f),
            ["leo_europe"] = (55.0f, 20.0f),
            ["leo_asia"] = (40.0f, 90.0f),
            ["leo_pacific"] = (10.0f, 160.0f),
            ["geo_west"] = (70.0f, -40.0f),
            ["geo_east"] = (70.0f, 80.0f),
            ["lunar"] = (78.0f, 0.0f)
        };

        return regions.Select(r =>
        {
            var g = geo[r.Id];
            return new RegionDef
            {
                Id = r.Id,
                Name = r.Name,
                Body = r.Body,
                Kind = r.Kind,
                Income = r.Income,
                IsKeyWorld = r.IsKeyWorld,
                IsFactory = r.IsFactory,
                MapX = (g.Lon + 180f) / 360f,
                MapY = (90f - g.Lat) / 180f,
                Lat = g.Lat,
                Lon = g.Lon,
                Adjacent = r.Adjacent,
                Codex = r.Codex
            };
        }).ToArray();
    }

    private static IReadOnlyList<RegionDef> BuildRegions()
    {
        RegionDef R(string id, string name, string body, RegionKind kind, int income, bool key, bool factory,
            float x, float y, string[] adj, string codex) => new()
        {
            Id = id, Name = name, Body = body, Kind = kind, Income = income, IsKeyWorld = key,
            IsFactory = factory, MapX = x, MapY = y, Adjacent = adj, Codex = codex
        };

        return
        [
            R("alaska", "Alaska", "United States", RegionKind.Land, 2, false, false, 0.10f, 0.22f,
                ["canada", "western_us", "north_pacific", "russia_east"], "Northern American flank facing the Russian Far East."),
            R("western_us", "Western United States", "United States", RegionKind.Land, 6, true, true, 0.14f, 0.38f,
                ["alaska", "washington", "canada", "mexico", "north_pacific"], "Pacific industry of the main allied power."),
            R("washington", "Washington", "United States", RegionKind.Land, 8, true, true, 0.22f, 0.36f,
                ["western_us", "canada", "mexico", "north_atlantic"], "Capital of the Maritime Alliance. The United States is the main allied power."),
            R("canada", "Canada", "Canada", RegionKind.Land, 4, false, true, 0.20f, 0.22f,
                ["alaska", "western_us", "washington", "north_atlantic"], "Allied northern industry and Arctic approaches."),
            R("mexico", "Mexico", "Mexico", RegionKind.Land, 2, false, false, 0.16f, 0.50f,
                ["western_us", "washington", "latin_america", "north_pacific"], "Neutral land bridge between the Americas."),
            R("latin_america", "Latin America", "South America", RegionKind.Land, 3, false, false, 0.24f, 0.68f,
                ["mexico", "north_atlantic", "south_pacific", "west_africa"], "Neutral southern continent, still choosing sides."),
            R("north_atlantic", "North Atlantic", "Atlantic", RegionKind.Sea, 1, false, false, 0.34f, 0.32f,
                ["washington", "canada", "united_kingdom", "western_europe", "west_africa", "latin_america", "mediterranean"],
                "Sea lane between America and Europe. Naval and air counters only."),
            R("united_kingdom", "United Kingdom", "England", RegionKind.Land, 5, true, true, 0.42f, 0.28f,
                ["north_atlantic", "western_europe", "north_sea", "scandinavia"], "Allied island factory and Atlantic gate."),
            R("north_sea", "North Sea", "North Sea", RegionKind.Sea, 1, false, false, 0.46f, 0.24f,
                ["united_kingdom", "western_europe", "scandinavia", "russia_west"], "Narrow sea between Britain, Europe, and western Russia."),
            R("scandinavia", "Scandinavia", "Northern Europe", RegionKind.Land, 3, false, true, 0.50f, 0.18f,
                ["united_kingdom", "north_sea", "western_europe", "eastern_nato", "russia_west"], "Allied northern European flank."),
            R("western_europe", "Western Europe", "France and Germany", RegionKind.Land, 6, true, true, 0.48f, 0.34f,
                ["united_kingdom", "north_sea", "scandinavia", "eastern_nato", "north_atlantic", "mediterranean", "west_africa"],
                "Allied continental industry behind the United Kingdom."),
            R("eastern_nato", "Eastern NATO", "Poland and the Baltics", RegionKind.Land, 4, true, true, 0.54f, 0.30f,
                ["western_europe", "scandinavia", "belarus", "russia_west"], "Allied front facing Belarus and western Russia."),
            R("belarus", "Belarus", "Belarus", RegionKind.Land, 2, false, false, 0.56f, 0.26f,
                ["eastern_nato", "russia_west"], "Axis-aligned land between NATO and Moscow."),
            R("mediterranean", "Mediterranean", "Mediterranean", RegionKind.Sea, 1, false, false, 0.50f, 0.42f,
                ["western_europe", "north_atlantic", "middle_east", "west_africa"], "Southern European sea. Naval and air only."),
            R("west_africa", "West Africa", "Africa", RegionKind.Land, 2, false, false, 0.44f, 0.58f,
                ["north_atlantic", "mediterranean", "western_europe", "east_africa", "latin_america"], "Neutral Atlantic African coast."),
            R("east_africa", "East Africa", "Africa", RegionKind.Land, 2, false, false, 0.54f, 0.62f,
                ["west_africa", "middle_east", "indian_ocean"], "Neutral Indian Ocean African coast."),
            R("middle_east", "Middle East", "Gulf", RegionKind.Land, 3, false, false, 0.56f, 0.46f,
                ["iran", "india", "pakistan", "east_africa", "mediterranean", "indian_ocean"], "Neutral oil corridor between Iran and the sea lanes."),
            R("iran", "Iran", "Iran", RegionKind.Land, 4, true, true, 0.60f, 0.40f,
                ["russia_west", "central_asia", "middle_east", "pakistan", "indian_ocean"], "Axis southern factory. Iran anchors the Continental Axis in the Gulf."),
            R("russia_west", "Western Russia", "Russia", RegionKind.Land, 6, true, true, 0.58f, 0.26f,
                ["eastern_nato", "belarus", "scandinavia", "north_sea", "central_asia", "iran", "russia_east"], "Moscow industrial heart of the Axis west."),
            R("russia_east", "Eastern Russia", "Russia", RegionKind.Land, 4, false, true, 0.78f, 0.22f,
                ["russia_west", "central_asia", "china_interior", "manchuria", "alaska", "north_pacific"],
                "Far East Russia facing Alaska and Manchuria."),
            R("central_asia", "Central Asia", "Central Asia", RegionKind.Land, 3, false, false, 0.64f, 0.34f,
                ["russia_west", "russia_east", "china_interior", "iran", "pakistan", "india"], "Axis interior land bridge."),
            R("pakistan", "Pakistan", "Pakistan", RegionKind.Land, 3, false, false, 0.64f, 0.44f,
                ["iran", "central_asia", "india", "middle_east", "indian_ocean"], "Neutral swing state between Iran and India."),
            R("india", "India", "India", RegionKind.Land, 5, true, true, 0.68f, 0.50f,
                ["central_asia", "pakistan", "china_interior", "middle_east", "southeast_asia", "indian_ocean"],
                "Neutral key power. Whoever brings India in changes the balance."),
            R("china_interior", "Interior China", "China", RegionKind.Land, 6, true, true, 0.74f, 0.40f,
                ["beijing", "south_china", "manchuria", "russia_east", "central_asia", "india", "southeast_asia"],
                "Deep Chinese industry behind the Axis capital."),
            R("south_china", "Southern China", "China", RegionKind.Land, 5, true, true, 0.78f, 0.46f,
                ["china_interior", "beijing", "taiwan", "southeast_asia", "north_pacific"],
                "Chinese coastal industry facing Taiwan and the South China Sea."),
            R("beijing", "Beijing", "China", RegionKind.Land, 8, true, true, 0.80f, 0.36f,
                ["china_interior", "south_china", "manchuria", "north_korea", "north_pacific"],
                "Capital of the Continental Axis. China is the main Axis power."),
            R("manchuria", "Manchuria", "China", RegionKind.Land, 4, false, true, 0.82f, 0.28f,
                ["beijing", "china_interior", "north_korea", "south_korea", "russia_east"], "Northern Chinese factory facing Korea and Russia."),
            R("north_korea", "North Korea", "Korea", RegionKind.Land, 2, false, false, 0.84f, 0.34f,
                ["beijing", "manchuria", "south_korea"], "Axis Korean foothold."),
            R("south_korea", "South Korea", "Korea", RegionKind.Land, 4, true, true, 0.86f, 0.38f,
                ["north_korea", "manchuria", "japan", "north_pacific"], "Allied Korean factory."),
            R("japan", "Japan", "Japan", RegionKind.Land, 5, true, true, 0.90f, 0.36f,
                ["south_korea", "taiwan", "north_pacific"], "Allied island industry in the western Pacific."),
            R("taiwan", "Taiwan", "Taiwan", RegionKind.Land, 3, true, false, 0.84f, 0.44f,
                ["south_china", "japan", "philippines", "southeast_asia", "north_pacific"], "Allied island key between China and the Pacific."),
            R("philippines", "Philippines", "Philippines", RegionKind.Land, 2, false, false, 0.86f, 0.52f,
                ["taiwan", "southeast_asia", "north_pacific", "south_pacific"], "Allied archipelago on the South China Sea approaches."),
            R("southeast_asia", "Southeast Asia", "ASEAN", RegionKind.Land, 3, false, false, 0.78f, 0.54f,
                ["china_interior", "south_china", "india", "taiwan", "philippines", "australia", "south_pacific", "indian_ocean"],
                "Neutral crossroads between India, China, and Australia."),
            R("australia", "Australia", "Australia", RegionKind.Land, 4, true, true, 0.86f, 0.72f,
                ["southeast_asia", "south_pacific", "indian_ocean"], "Allied southern factory."),
            R("north_pacific", "North Pacific", "Pacific", RegionKind.Sea, 1, false, false, 0.92f, 0.28f,
                ["alaska", "western_us", "mexico", "russia_east", "beijing", "south_china", "south_korea", "japan", "taiwan", "philippines", "south_pacific"],
                "Northern Pacific sea zone. Naval and air counters only."),
            R("south_pacific", "South Pacific", "Pacific", RegionKind.Sea, 1, false, false, 0.94f, 0.62f,
                ["north_pacific", "philippines", "southeast_asia", "australia", "latin_america"],
                "Southern Pacific sea zone. Naval and air counters only."),
            R("indian_ocean", "Indian Ocean", "Indian Ocean", RegionKind.Sea, 1, false, false, 0.68f, 0.66f,
                ["india", "pakistan", "iran", "middle_east", "east_africa", "southeast_asia", "australia"],
                "Sea between Africa, India, Iran, and Australia. Sea and air pieces only."),
            R("leo_americas", "LEO Americas", "Low orbit", RegionKind.Orbit, 1, false, false, 0.18f, 0.08f,
                [], "Low orbit over the Americas. Space pieces only."),
            R("leo_atlantic", "LEO Atlantic", "Low orbit", RegionKind.Orbit, 1, false, false, 0.36f, 0.08f,
                [], "Low orbit over the Atlantic. Space pieces only."),
            R("leo_europe", "LEO Europe", "Low orbit", RegionKind.Orbit, 1, false, false, 0.52f, 0.08f,
                [], "Low orbit over Europe. Space pieces only."),
            R("leo_asia", "LEO Asia", "Low orbit", RegionKind.Orbit, 1, false, false, 0.70f, 0.08f,
                [], "Low orbit over Asia. Space pieces only."),
            R("leo_pacific", "LEO Pacific", "Low orbit", RegionKind.Orbit, 1, false, false, 0.88f, 0.08f,
                [], "Low orbit over the Pacific. Space pieces only."),
            R("geo_west", "GEO West", "High orbit", RegionKind.Orbit, 1, false, false, 0.30f, 0.04f,
                [], "High orbit over the western hemisphere."),
            R("geo_east", "GEO East", "High orbit", RegionKind.Orbit, 1, false, false, 0.70f, 0.04f,
                [], "High orbit over the eastern hemisphere."),
            R("lunar", "Lunar Orbit", "Lunar orbit", RegionKind.Orbit, 2, true, false, 0.50f, 0.03f,
                [], "Lunar orbit. A key space zone above the board.")
        ];
    }
}
