namespace SolWar.Core;

public static class Catalog
{
    public const string ConcordName = "Terran Concord";
    public const string CombineName = "Outer Reach Combine";
    public const string ConcordCapitalId = "earth";
    public const string CombineCapitalId = "titan";
    public const int KeyWorldsToWin = 6;
    public const int StartingCredits = 18;

    public static readonly IReadOnlyDictionary<UnitTypeId, UnitDef> Units = new Dictionary<UnitTypeId, UnitDef>
    {
        [UnitTypeId.NeedleSwarm] = new()
        {
            Id = UnitTypeId.NeedleSwarm,
            Name = "Needle Swarm",
            ShortName = "Swarm",
            Role = "Drone swarm",
            Domain = UnitDomain.Ground,
            Cost = 3,
            Attack = 1,
            Defense = 2,
            Move = 1,
            IsAiControlled = true,
            Codex = "Cheap autonomous needles that flood a battlespace. Fragile alone, dangerous in numbers. Vulnerable to Cipher Lances."
        },
        [UnitTypeId.IronLegion] = new()
        {
            Id = UnitTypeId.IronLegion,
            Name = "Iron Legion",
            ShortName = "Legion",
            Role = "Robot legion",
            Domain = UnitDomain.Ground,
            Cost = 4,
            Attack = 2,
            Defense = 3,
            Move = 1,
            IsAiControlled = true,
            Codex = "Standard robotic infantry of both powers. Holds habitats, foundries, and ice vaults."
        },
        [UnitTypeId.SiegeWalker] = new()
        {
            Id = UnitTypeId.SiegeWalker,
            Name = "Siege Walker",
            ShortName = "Walker",
            Role = "Heavy robot",
            Domain = UnitDomain.Ground,
            Cost = 6,
            Attack = 3,
            Defense = 3,
            Move = 1,
            IsAiControlled = true,
            Codex = "Four-legged assault frames built to crack fortified domes. Slow, expensive, and hard to ignore."
        },
        [UnitTypeId.CipherLance] = new()
        {
            Id = UnitTypeId.CipherLance,
            Name = "Cipher Lance",
            ShortName = "Cipher",
            Role = "EMP / hacking cadre",
            Domain = UnitDomain.Ground,
            Cost = 5,
            Attack = 1,
            Defense = 1,
            Move = 1,
            IsAiControlled = false,
            Codex = "Human-supervised intrusion teams. At the start of each combat round, each Cipher Lance disables one enemy AI-controlled unit so it cannot fire. Ghost Protocols raises this to two."
        },
        [UnitTypeId.RailFrigate] = new()
        {
            Id = UnitTypeId.RailFrigate,
            Name = "Rail Frigate",
            ShortName = "Frigate",
            Role = "Railgun warship",
            Domain = UnitDomain.Space,
            Cost = 8,
            Attack = 3,
            Defense = 3,
            Move = 2,
            IsAiControlled = true,
            Codex = "Workhorse escort with spinal rail batteries. The backbone of any serious picket."
        },
        [UnitTypeId.GhostCorvette] = new()
        {
            Id = UnitTypeId.GhostCorvette,
            Name = "Ghost Corvette",
            ShortName = "Corvette",
            Role = "Stealth corvette",
            Domain = UnitDomain.Space,
            Cost = 6,
            Attack = 3,
            Defense = 2,
            Move = 3,
            IsAiControlled = true,
            Codex = "Fast, quiet hulls that slip along transfer lanes. High strike, thin armor."
        },
        [UnitTypeId.ArkCarrier] = new()
        {
            Id = UnitTypeId.ArkCarrier,
            Name = "Ark Carrier",
            ShortName = "Carrier",
            Role = "Fleet carrier",
            Domain = UnitDomain.Space,
            Cost = 12,
            Attack = 1,
            Defense = 3,
            Move = 2,
            IsAiControlled = true,
            Codex = "Hangar ship. Weak guns, stout screens. While an Ark Carrier is present, friendly Needle Swarms in the same battle gain +1 defense."
        },
        [UnitTypeId.AegisDreadnought] = new()
        {
            Id = UnitTypeId.AegisDreadnought,
            Name = "Aegis Dreadnought",
            ShortName = "Dread",
            Role = "AI battle dreadnought",
            Domain = UnitDomain.Space,
            Cost = 16,
            Attack = 4,
            Defense = 4,
            Move = 2,
            IsAiControlled = true,
            Codex = "Capital hull flown by a battle mind. Hits on 4 or less and soaks fire. A favorite target for Cipher Lances."
        },
        [UnitTypeId.HeliosLance] = new()
        {
            Id = UnitTypeId.HeliosLance,
            Name = "Helios Lance",
            ShortName = "Lance",
            Role = "Orbital laser platform",
            Domain = UnitDomain.Orbital,
            Cost = 10,
            Attack = 3,
            Defense = 4,
            Move = 0,
            IsAiControlled = true,
            Codex = "Fixed orbital mirror-cannon. Cannot move. Anchors a region's high guard."
        },
        [UnitTypeId.AegisLattice] = new()
        {
            Id = UnitTypeId.AegisLattice,
            Name = "Aegis Lattice",
            ShortName = "Lattice",
            Role = "Point-defense station",
            Domain = UnitDomain.Orbital,
            Cost = 5,
            Attack = 1,
            Defense = 3,
            Move = 0,
            IsAiControlled = true,
            Codex = "Fixed interceptor grid. Cannot move. Each Lattice cancels one incoming hit per combat round before casualties are assigned."
        }
    };

    public static readonly IReadOnlyDictionary<TechId, TechDef> Techs = new Dictionary<TechId, TechDef>
    {
        [TechId.AutonomyMesh] = new()
        {
            Id = TechId.AutonomyMesh,
            Name = "Autonomy Mesh",
            Cost = 8,
            Codex = "Needle Swarms, Iron Legions, and Siege Walkers gain +1 attack."
        },
        [TechId.AegisFields] = new()
        {
            Id = TechId.AegisFields,
            Name = "Aegis Fields",
            Cost = 10,
            Codex = "All space units gain +1 defense."
        },
        [TechId.AntimatterTips] = new()
        {
            Id = TechId.AntimatterTips,
            Name = "Antimatter Tips",
            Cost = 12,
            Codex = "Rail Frigates, Ghost Corvettes, and Aegis Dreadnoughts gain +1 attack."
        },
        [TechId.GhostProtocols] = new()
        {
            Id = TechId.GhostProtocols,
            Name = "Ghost Protocols",
            Cost = 8,
            Codex = "Each Cipher Lance disables two AI units per round instead of one, and Cipher Lances gain +1 defense."
        },
        [TechId.FusionTorches] = new()
        {
            Id = TechId.FusionTorches,
            Name = "Fusion Torches",
            Cost = 8,
            Codex = "Space units gain +1 move."
        },
        [TechId.HardenedCores] = new()
        {
            Id = TechId.HardenedCores,
            Name = "Hardened Cores",
            Cost = 10,
            Codex = "The first EMP disable against each of your AI units in a battle is ignored."
        }
    };

    public static readonly IReadOnlyList<RegionDef> Regions = BuildRegions();

    public static readonly IReadOnlyDictionary<string, RegionDef> RegionById =
        Regions.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyList<string> KeyWorldIds =
        Regions.Where(r => r.IsKeyWorld).Select(r => r.Id).ToArray();

    public static string FactionName(FactionId id) => id switch
    {
        FactionId.Concord => ConcordName,
        FactionId.Combine => CombineName,
        _ => "Independent"
    };

    public static FactionId Opponent(FactionId id) =>
        id == FactionId.Concord ? FactionId.Combine : FactionId.Concord;

    public static string CapitalOf(FactionId id) =>
        id == FactionId.Concord ? ConcordCapitalId : CombineCapitalId;

    public static bool CanOccupy(UnitTypeId type, RegionKind kind)
    {
        var domain = Units[type].Domain;
        if (kind == RegionKind.World)
        {
            return true;
        }

        return domain != UnitDomain.Ground;
    }

    public static int EffectiveMove(UnitTypeId type, PlayerState player)
    {
        var move = Units[type].Move;
        if (move > 0 && Units[type].Domain == UnitDomain.Space && player.Researched.Contains(TechId.FusionTorches))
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
        if (player.Researched.Contains(TechId.AutonomyMesh) &&
            unit.Type is UnitTypeId.NeedleSwarm or UnitTypeId.IronLegion or UnitTypeId.SiegeWalker)
        {
            atk += 1;
        }

        if (player.Researched.Contains(TechId.AntimatterTips) &&
            unit.Type is UnitTypeId.RailFrigate or UnitTypeId.GhostCorvette or UnitTypeId.AegisDreadnought)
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
        if (player.Researched.Contains(TechId.AegisFields) && def.Domain == UnitDomain.Space)
        {
            defense += 1;
        }

        if (player.Researched.Contains(TechId.GhostProtocols) && unit.Type == UnitTypeId.CipherLance)
        {
            defense += 1;
        }

        if (unit.Type == UnitTypeId.NeedleSwarm && allies.Any(a => a.Type == UnitTypeId.ArkCarrier && a.Owner == unit.Owner))
        {
            defense += 1;
        }

        return Math.Clamp(defense, 1, 5);
    }

    public static int EffectiveDefense(UnitInstance unit, FactionState faction, IReadOnlyList<UnitInstance> allies) =>
        EffectiveDefense(unit, new PlayerState { Researched = faction.Researched }, allies);

    public static string PlayerName(PlayerId id, FactionId faction) =>
        $"{FactionName(faction)} Commander {(int)id + 1}";

    private static IReadOnlyList<RegionDef> BuildRegions()
    {
        RegionDef R(string id, string name, string body, RegionKind kind, int income, bool key, bool factory,
            float x, float y, string[] adj, string codex) => new()
        {
            Id = id,
            Name = name,
            Body = body,
            Kind = kind,
            Income = income,
            IsKeyWorld = key,
            IsFactory = factory,
            MapX = x,
            MapY = y,
            Adjacent = adj,
            Codex = codex
        };

        return
        [
            R("mercury", "Mercury Foundries", "Mercury", RegionKind.World, 3, false, false, 0.34f, 0.46f,
                ["sol_watch", "venus"], "Sun-scorched yards that stamp hull plate for the inner fleet."),
            R("venus", "Venus Aerostats", "Venus", RegionKind.World, 4, false, true, 0.30f, 0.58f,
                ["mercury", "earth", "inner_lane"], "Cloud cities above a crushing greenhouse. A Concord industrial prize."),
            R("earth", "Helios Spire", "Earth", RegionKind.World, 8, true, true, 0.38f, 0.64f,
                ["venus", "luna", "selene_gate", "sol_watch"], "Capital of the Terran Concord. Taking the Spire ends the war."),
            R("luna", "Luna Shipyards", "Luna", RegionKind.World, 4, true, true, 0.48f, 0.72f,
                ["earth", "selene_gate", "mars"], "The Concord's drydocks. Key world and factory moon."),
            R("selene_gate", "Selene Gate", "Earth-Moon L1", RegionKind.Station, 2, false, false, 0.43f, 0.58f,
                ["earth", "luna", "inner_lane"], "Lagrange customs fort between Earth and Luna. Space and orbital units only."),
            R("sol_watch", "Sol Watch", "Sun-Earth L1", RegionKind.Station, 2, false, false, 0.36f, 0.54f,
                ["mercury", "earth", "inner_lane"], "Inner-system picket station staring down the solar well."),
            R("mars", "Ares Habitats", "Mars", RegionKind.World, 5, true, true, 0.54f, 0.48f,
                ["luna", "phobos", "deimos", "inner_lane"], "Red-world cities and a Concord forward capital of industry."),
            R("phobos", "Phobos Dock", "Phobos", RegionKind.Station, 2, false, false, 0.58f, 0.40f,
                ["mars", "deimos", "ceres"], "Stickney yards over Mars. Ground cadres cannot deploy here."),
            R("deimos", "Deimos Array", "Deimos", RegionKind.Station, 2, false, false, 0.58f, 0.56f,
                ["mars", "phobos", "inner_lane"], "Listening post and fuel cache on the outer Martian moon."),
            R("inner_lane", "Inner Transfer Lane", "Inner solar lane", RegionKind.Lane, 1, false, false, 0.48f, 0.40f,
                ["venus", "selene_gate", "sol_watch", "mars", "deimos", "ceres"],
                "A plotted corridor of torch-ship traffic linking the inner worlds to the Belt."),
            R("ceres", "Ceres Exchange", "Ceres", RegionKind.World, 4, true, true, 0.60f, 0.42f,
                ["phobos", "inner_lane", "vesta", "pallas", "outer_lane"],
                "Belt freeport. Whoever holds Ceres taxes ice and metal moving sunward."),
            R("vesta", "Vesta Pits", "Vesta", RegionKind.World, 3, false, false, 0.64f, 0.36f,
                ["ceres", "pallas", "io"], "Open-pit mines and mass-driver rails."),
            R("pallas", "Pallas Forge", "Pallas", RegionKind.World, 3, false, true, 0.66f, 0.48f,
                ["ceres", "vesta", "europa"], "Belt foundry that can raise new hulls if a power holds it."),
            R("io", "Io Crucibles", "Io", RegionKind.World, 3, false, false, 0.70f, 0.32f,
                ["vesta", "europa", "ganymede"], "Sulfur hell and fusion-fuel crackers under Jupiter's glare."),
            R("europa", "Europa Vaults", "Europa", RegionKind.World, 4, true, true, 0.72f, 0.40f,
                ["pallas", "io", "ganymede", "callisto"], "Ice-roofed ocean cities. A key world of the Jovian theater."),
            R("ganymede", "Ganymede Yards", "Ganymede", RegionKind.World, 5, true, true, 0.74f, 0.48f,
                ["io", "europa", "callisto", "saturn", "outer_lane"],
                "Largest moon in the system and the Combine's forward yard."),
            R("callisto", "Callisto Relay", "Callisto", RegionKind.World, 3, false, false, 0.76f, 0.56f,
                ["europa", "ganymede", "saturn"], "Quiet cratered relay world on the edge of the Jovian magnetosphere."),
            R("outer_lane", "Outer Transfer Lane", "Outer solar lane", RegionKind.Lane, 1, false, false, 0.68f, 0.62f,
                ["ceres", "ganymede", "saturn", "uranus"],
                "Long-haul corridor between the Belt, Jupiter, Saturn, and the ice giants."),
            R("saturn", "Saturn Ringworks", "Saturn", RegionKind.World, 3, false, true, 0.80f, 0.44f,
                ["ganymede", "callisto", "outer_lane", "titan", "enceladus"],
                "Orbital industry strung through the rings. Factory world for the outer fleet."),
            R("titan", "Kronos Anchorage", "Titan", RegionKind.World, 8, true, true, 0.84f, 0.38f,
                ["saturn", "enceladus"], "Capital of the Outer Reach Combine. Taking Kronos Anchorage ends the war."),
            R("enceladus", "Enceladus Cryolabs", "Enceladus", RegionKind.World, 2, false, false, 0.82f, 0.52f,
                ["saturn", "titan"], "Plume-fed labs under a cracked ice shell."),
            R("uranus", "Uranus Veil", "Uranus", RegionKind.World, 3, false, false, 0.78f, 0.70f,
                ["outer_lane", "neptune", "charon"], "Tilted ice giant and a lonely Combine march."),
            R("neptune", "Neptune Deepwell", "Neptune", RegionKind.World, 3, false, false, 0.86f, 0.66f,
                ["uranus", "triton", "kuiper_a"], "Storm-world fuel scoops on the dark edge of the sun's reach."),
            R("triton", "Triton Harbor", "Triton", RegionKind.World, 3, true, true, 0.90f, 0.60f,
                ["neptune", "kuiper_b"], "Retrograde harbor moon. Key world and outer factory."),
            R("kuiper_a", "Kuiper Beacon A", "Kuiper belt", RegionKind.World, 2, false, false, 0.92f, 0.74f,
                ["neptune", "charon", "kuiper_b"], "A lonely watch fire among the outer rubble."),
            R("kuiper_b", "Kuiper Beacon B", "Kuiper belt", RegionKind.World, 2, false, false, 0.94f, 0.52f,
                ["triton", "kuiper_a", "charon"], "Second beacon covering the Combine's rear approaches."),
            R("charon", "Charon Relay", "Charon", RegionKind.World, 2, true, false, 0.88f, 0.78f,
                ["uranus", "kuiper_a", "kuiper_b"], "Pluto-Charon relay. A key world because every outer plot runs through it.")
        ];
    }
}
