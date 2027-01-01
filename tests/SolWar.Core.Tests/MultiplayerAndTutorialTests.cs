using SolWar.Core;

namespace SolWar.Core.Tests;

public class MultiplayerAndTutorialTests
{
    [Fact]
    public void Four_player_setup_keeps_two_capitals_and_splits_remaining_starts()
    {
        var state = CampaignSetup.CreateNew(GameMode.Hotseat, 4, 4);
        Assert.Equal(4, state.Players.Count);
        Assert.Equal(PlayerId.P0, state.Regions["washington"].Controller);
        Assert.Equal(PlayerId.P1, state.Regions["beijing"].Controller);
        Assert.Equal(FactionId.Maritime, state.Regions["washington"].Owner);
        Assert.Equal(FactionId.Axis, state.Regions["beijing"].Owner);
        Assert.Equal(PlayerId.P2, state.Regions["south_korea"].Controller);
        Assert.Equal(PlayerId.P3, state.Regions["russia_west"].Controller);
        Assert.Contains(state.Regions.Values, r => r.Controller == PlayerId.P0);
        Assert.Contains(state.Regions.Values, r => r.Controller == PlayerId.P2);
        Assert.All(CampaignSetup.MaritimeStartRegions.Concat(CampaignSetup.AxisStartRegions),
            id => Assert.NotEqual(PlayerId.None, state.Regions[id].Controller));
    }

    [Fact]
    public void Three_player_setup_gives_combine_one_commander()
    {
        var state = CampaignSetup.CreateNew(GameMode.Online, 3, 3);
        Assert.Equal(3, state.Players.Count);
        Assert.Equal(PlayerId.P1, state.Regions["beijing"].Controller);
        Assert.Equal(PlayerId.P2, state.Regions["taiwan"].Controller);
        Assert.All(CampaignSetup.AxisStartRegions, id => Assert.Equal(PlayerId.P1, state.Regions[id].Controller));
    }

    [Fact]
    public void Turn_order_cycles_all_commanders()
    {
        var engine = new GameEngine(new SeededRng(9));
        engine.NewCampaign(GameMode.Hotseat, 9, 4);
        Assert.Equal(PlayerId.P0, engine.State.ActivePlayer);
        for (var i = 0; i < 4; i++)
        {
            engine.EndPhase();
            engine.EndPhase();
            engine.EndPhase();
            engine.EndPhase();
        }

        Assert.Equal(PlayerId.P0, engine.State.ActivePlayer);
        Assert.Equal(2, engine.State.TurnNumber);
    }

    [Fact]
    public void Commander_can_only_move_units_they_control()
    {
        var engine = new GameEngine(new SeededRng(1));
        engine.NewCampaign(GameMode.Hotseat, 1, 4);
        engine.EndPhase();
        var allyShip = engine.State.Units.First(u => u.Controller == PlayerId.P2 && u.Type == UnitTypeId.Destroyer);
        Assert.False(engine.TryMove(allyShip.Id, "india"));
        var own = engine.State.Units.First(u => u.Controller == PlayerId.P0 && u.RegionId == "washington" && u.Type == UnitTypeId.Destroyer);
        Assert.True(engine.TryMove(own.Id, "canada"));
    }

    [Fact]
    public void Tutorial_advances_through_scripted_events()
    {
        var engine = new GameEngine(new SeededRng(2));
        engine.NewCampaign(GameMode.Tutorial, 2);
        Assert.Equal(GameMode.Tutorial, engine.State.Mode);
        TutorialScript.Notify(engine.State, "continue");
        TutorialScript.Notify(engine.State, "select_capital");
        Assert.True(engine.TryQueueBuild(UnitTypeId.Armor));
        engine.EndPhase();
        Assert.True(engine.TryDeploy("washington", UnitTypeId.Armor));
        engine.State.Phase = TurnPhase.DeployMove;
        var frigate = engine.State.Units.First(u => u.RegionId == "taiwan" && u.Controller == PlayerId.P0);
        Assert.True(engine.TryMove(frigate.Id, "southeast_asia"));
        Assert.True(engine.State.TutorialStep >= 5);
    }

    [Fact]
    public void Net_command_round_trip_applies_on_host_engine()
    {
        var engine = new GameEngine(new SeededRng(5));
        engine.NewCampaign(GameMode.Online, 5, 2);
        var cmd = new NetCommand { Kind = NetCommandKind.QueueBuild, Unit = UnitTypeId.Infantry, Player = PlayerId.P0 };
        Assert.True(NetCommandBus.Apply(engine, cmd));
        var json = NetCommandBus.SerializeState(engine.State);
        var clone = NetCommandBus.DeserializeState(json);
        Assert.Equal(engine.State.Players[0].Credits, clone.Players[0].Credits);
        Assert.Equal(1, clone.Players[0].PendingDeploy[UnitTypeId.Infantry]);
    }
}
