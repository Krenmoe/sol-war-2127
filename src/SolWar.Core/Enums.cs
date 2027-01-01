namespace SolWar.Core;

public enum FactionId
{
    Neutral = 0,
    Maritime = 1,
    Axis = 2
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
    Sea = 1,
    Air = 2,
    Space = 3
}

public enum UnitTypeId
{
    Infantry = 0,
    Armor = 1,
    Artillery = 2,
    CombatRobot = 3,
    Destroyer = 4,
    Submarine = 5,
    Carrier = 6,
    Bomber = 7,
    Fighter = 8,
    SamBattery = 9,
    DroneSwarm = 10,
    Battleship = 11,
    Satellite = 12,
    OrbitalPlatform = 13,
    SpaceFighter = 14,
    Shuttle = 15
}

public enum TechId
{
    CombinedArms = 0,
    ReactiveArmor = 1,
    PrecisionMunitions = 2,
    ElectronicWarfare = 3,
    AerialRefueling = 4,
    HardenedCommand = 5,
    HypersonicGlide = 6,
    DirectedEnergy = 7,
    CollaborativeAircraft = 8,
    RailBattery = 9,
    SpaceSensors = 10
}

public enum RegionKind
{
    Land = 0,
    Strait = 1,
    Sea = 2,
    Orbit = 3
}
