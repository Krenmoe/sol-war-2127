namespace SolWar.Core;

public sealed class UnitInstance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public UnitTypeId Type { get; set; }
    public FactionId Owner { get; set; }
    public PlayerId Controller { get; set; } = PlayerId.P0;
    public string RegionId { get; set; } = "";
    public int RemainingMove { get; set; }
    public bool HasMoved { get; set; }
    public string? CameFromRegionId { get; set; }
    public bool DisabledThisRound { get; set; }
    public bool HardenedShrugUsed { get; set; }
}

public sealed class RegionState
{
    public string Id { get; set; } = "";
    public FactionId Owner { get; set; } = FactionId.Neutral;
    public PlayerId Controller { get; set; } = PlayerId.None;
    public bool Contested { get; set; }
}

public sealed class PlayerState
{
    public PlayerId Id { get; set; }
    public string Name { get; set; } = "";
    public FactionId Faction { get; set; }
    public int Credits { get; set; }
    public HashSet<TechId> Researched { get; set; } = [];
    public Dictionary<UnitTypeId, int> PendingDeploy { get; set; } = [];
    public bool IsHuman { get; set; } = true;
    public bool Connected { get; set; } = true;
}

public sealed class FactionState
{
    public FactionId Id { get; set; }
    public int Credits { get; set; }
    public HashSet<TechId> Researched { get; set; } = [];
    public Dictionary<UnitTypeId, int> PendingDeploy { get; set; } = [];
    public bool IsHuman { get; set; } = true;
}

public sealed class CombatLogEntry
{
    public int Round { get; set; }
    public string Text { get; set; } = "";
}

public sealed class BattleState
{
    public string RegionId { get; set; } = "";
    public FactionId Attacker { get; set; }
    public FactionId Defender { get; set; }
    public int Round { get; set; }
    public int PendingAttackerHits { get; set; }
    public int PendingDefenderHits { get; set; }
    public bool AwaitingCasualties { get; set; }
    public bool AttackerMustAssign { get; set; }
    public bool Finished { get; set; }
    public FactionId? Winner { get; set; }
    public List<CombatLogEntry> Log { get; set; } = [];
    public List<ShotEvent> LastShots { get; set; } = [];
    public bool AttackerHypersonicUsed { get; set; }
    public bool DefenderHypersonicUsed { get; set; }
}

public sealed class ShotEvent
{
    public Guid SourceId { get; set; }
    public UnitTypeId SourceType { get; set; }
    public FactionId SourceOwner { get; set; }
    public int Roll { get; set; }
    public int Needed { get; set; }
    public bool Hit { get; set; }
    public bool Disabled { get; set; }
}

public sealed class GameState
{
    public int Version { get; set; } = 1;
    public string CampaignName { get; set; } = "World War 2027";
    public int AiDifficulty { get; set; } = 5;
    public GameMode Mode { get; set; }
    public int Seed { get; set; }
    public int TurnNumber { get; set; } = 1;
    public FactionId ActiveFaction { get; set; } = FactionId.Maritime;
    public PlayerId ActivePlayer { get; set; } = PlayerId.P0;
    public int PlayerCount { get; set; } = 2;
    public TurnPhase Phase { get; set; } = TurnPhase.ResearchBuild;
    public FactionId? Victor { get; set; }
    public string VictoryReason { get; set; } = "";
    public Dictionary<FactionId, FactionState> Factions { get; set; } = [];
    public List<PlayerState> Players { get; set; } = [];
    public int TutorialStep { get; set; }
    public bool TutorialComplete { get; set; }
    public Dictionary<string, RegionState> Regions { get; set; } = [];
    public List<UnitInstance> Units { get; set; } = [];
    public BattleState? ActiveBattle { get; set; }
    public List<string> ContestedRegionIds { get; set; } = [];
    public Dictionary<string, int> DeployedThisTurn { get; set; } = [];
    public string StatusMessage { get; set; } = "";
}

public sealed class UnitDef
{
    public required UnitTypeId Id { get; init; }
    public required string Name { get; init; }
    public required string ShortName { get; init; }
    public required string Role { get; init; }
    public required UnitDomain Domain { get; init; }
    public required int Cost { get; init; }
    public required int Attack { get; init; }
    public required int Defense { get; init; }
    public required int Move { get; init; }
    public required bool IsAiControlled { get; init; }
    public required string Codex { get; init; }
}

public sealed class TechDef
{
    public required TechId Id { get; init; }
    public required string Name { get; init; }
    public required int Cost { get; init; }
    public required string Codex { get; init; }
}

public sealed class RegionDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Body { get; init; }
    public required RegionKind Kind { get; init; }
    public required int Income { get; init; }
    public required bool IsKeyWorld { get; init; }
    public required bool IsFactory { get; init; }
    public required float MapX { get; init; }
    public required float MapY { get; init; }
    public float Lat { get; init; }
    public float Lon { get; init; }
    public required string[] Adjacent { get; init; }
    public required string Codex { get; init; }
}
