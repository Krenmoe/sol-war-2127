using System.Text.Json;
using System.Text.Json.Serialization;

namespace SolWar.Core;

public enum NetCommandKind
{
    Research,
    QueueBuild,
    CancelBuild,
    Deploy,
    Move,
    EndPhase,
    BeginCombat,
    ResolveRound,
    AssignCasualty,
    AutoCasualties,
    Retreat,
    CloseBattle
}

public sealed class NetCommand
{
    public NetCommandKind Kind { get; set; }
    public PlayerId Player { get; set; }
    public TechId Tech { get; set; }
    public UnitTypeId Unit { get; set; }
    public string RegionId { get; set; } = "";
    public Guid UnitId { get; set; }
    public int Count { get; set; } = 1;
}

public sealed class NetEnvelope
{
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public int PlayerCount { get; set; } = 2;
    public int Seed { get; set; }
    public int Slot { get; set; }
    public string Payload { get; set; } = "";
    public NetCommand? Command { get; set; }
}

public static class NetCommandBus
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static bool Apply(GameEngine engine, NetCommand command)
    {
        if (engine.State.ActivePlayer != command.Player && command.Kind != NetCommandKind.CloseBattle)
        {
            engine.State.StatusMessage = "It is not that commander's turn.";
            return false;
        }

        return command.Kind switch
        {
            NetCommandKind.Research => engine.TryResearch(command.Tech),
            NetCommandKind.QueueBuild => engine.TryQueueBuild(command.Unit, Math.Max(1, command.Count)),
            NetCommandKind.CancelBuild => engine.TryCancelBuild(command.Unit, Math.Max(1, command.Count)),
            NetCommandKind.Deploy => engine.TryDeploy(command.RegionId, command.Unit, Math.Max(1, command.Count)),
            NetCommandKind.Move => engine.TryMove(command.UnitId, command.RegionId),
            NetCommandKind.EndPhase => engine.EndPhase(),
            NetCommandKind.BeginCombat => engine.BeginCombat(command.RegionId),
            NetCommandKind.ResolveRound => engine.ResolveCombatRound(),
            NetCommandKind.AssignCasualty => engine.AssignCasualty(command.UnitId),
            NetCommandKind.AutoCasualties => Auto(engine),
            NetCommandKind.Retreat => engine.Retreat(),
            NetCommandKind.CloseBattle => Close(engine),
            _ => false
        };
    }

    public static string SerializeState(GameState state) => JsonSerializer.Serialize(state, CampaignStore.JsonOptions);

    public static GameState DeserializeState(string json) => CampaignStore.Deserialize(json);

    public static string SerializeEnvelope(NetEnvelope envelope) => JsonSerializer.Serialize(envelope, JsonOptions);

    public static NetEnvelope DeserializeEnvelope(string json) =>
        JsonSerializer.Deserialize<NetEnvelope>(json, JsonOptions) ?? new NetEnvelope();

    private static bool Auto(GameEngine engine)
    {
        engine.AutoAssignCasualties();
        return true;
    }

    private static bool Close(GameEngine engine)
    {
        engine.CloseBattle();
        return true;
    }
}
