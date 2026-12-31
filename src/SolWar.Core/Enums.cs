namespace SolWar.Core;

public enum FactionId
{
    Neutral = 0,
    Concord = 1,
    Combine = 2
}

public enum GameMode
{
    SinglePlayer = 0,
    Hotseat = 1,
    Tutorial = 2,
    Online = 3
}

public enum PlayerId
{
    None = -1,
    P0 = 0,
    P1 = 1,
    P2 = 2,
    P3 = 3
}

public enum TurnPhase
{
    ResearchBuild = 0,
    DeployMove = 1,
    Combat = 2,
    Income = 3,
    GameOver = 4
}

public enum UnitDomain
{
    Ground = 0,
    Space = 1,
    Orbital = 2
}

public enum UnitTypeId
{
    NeedleSwarm = 0,
    IronLegion = 1,
    SiegeWalker = 2,
    CipherLance = 3,
    RailFrigate = 4,
    GhostCorvette = 5,
    ArkCarrier = 6,
    AegisDreadnought = 7,
    HeliosLance = 8,
    AegisLattice = 9
}

public enum TechId
{
    AutonomyMesh = 0,
    AegisFields = 1,
    AntimatterTips = 2,
    GhostProtocols = 3,
    FusionTorches = 4,
    HardenedCores = 5
}

public enum RegionKind
{
    World = 0,
    Station = 1,
    Lane = 2
}
