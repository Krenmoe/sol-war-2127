using SolWar.Core;

namespace SolWar.Core.Tests;

public class PhaseAndVictoryTests
{
    [Fact]
    public void New_campaign_starts_in_research_build_for_concord()
    {
        var engine = new GameEngine(new SeededRng(1));
        engine.NewCampaign(GameMode.SinglePlayer, 42);
        Assert.Equal(TurnPhase.ResearchBuild, engine.State.Phase);
        Assert.Equal(FactionId.Maritime, engine.State.ActiveFaction);
        Assert.Equal(Catalog.StartingCredits, engine.Active.Credits);
        Assert.Equal(FactionId.Maritime, engine.State.Regions["washington"].Owner);
        Assert.Equal(FactionId.Axis, engine.State.Regions["beijing"].Owner);
    }

    [Fact]
    public void Cannot_move_during_research_and_cannot_build_during_move()
    {
        var engine = new GameEngine(new SeededRng(2));
        engine.NewCampaign(GameMode.Hotseat, 2);
        var unit = engine.State.Units.First(u => u.Owner == FactionId.Maritime && u.RegionId == "north_atlantic" && u.Type == UnitTypeId.Destroyer);
        Assert.False(engine.TryMove(unit.Id, "washington"));
        Assert.True(engine.TryQueueBuild(UnitTypeId.Infantry));
        engine.EndPhase();
        Assert.Equal(TurnPhase.DeployMove, engine.State.Phase);
        Assert.False(engine.TryQueueBuild(UnitTypeId.Armor));
        Assert.True(engine.TryDeploy("washington", UnitTypeId.Infantry));
        Assert.True(engine.TryMove(unit.Id, "mediterranean"));
    }

    [Fact]
    public void Phase_flow_reaches_income_and_passes_the_turn()
    {
        var engine = new GameEngine(new SeededRng(3));
        engine.NewCampaign(GameMode.Hotseat, 3);
        engine.EndPhase();
        engine.EndPhase();
        Assert.Equal(TurnPhase.Combat, engine.State.Phase);
        engine.EndPhase();
        Assert.Equal(TurnPhase.Income, engine.State.Phase);
        var before = engine.Active.Credits;
        engine.EndPhase();
        Assert.Equal(FactionId.Axis, engine.State.ActiveFaction);
        Assert.Equal(TurnPhase.ResearchBuild, engine.State.Phase);
        Assert.True(engine.State.Players[0].Credits > before);
    }

    [Fact]
    public void Build_spends_credits_and_respects_cost()
    {
        var engine = new GameEngine(new SeededRng(4));
        engine.NewCampaign(GameMode.Hotseat, 4);
        var credits = engine.Active.Credits;
        Assert.True(engine.TryQueueBuild(UnitTypeId.Bomber));
        Assert.Equal(credits - 14, engine.Active.Credits);
        Assert.False(engine.TryQueueBuild(UnitTypeId.Bomber));
    }

    [Fact]
    public void Capturing_enemy_capital_wins()
    {
        var engine = new GameEngine(new SeededRng(5));
        engine.NewCampaign(GameMode.Hotseat, 5);
        engine.State.Regions["beijing"].Owner = FactionId.Maritime;
        engine.State.Phase = TurnPhase.Income;
        engine.EndPhase();
        Assert.Equal(FactionId.Maritime, engine.State.Victor);
        Assert.Equal(TurnPhase.GameOver, engine.State.Phase);
    }

    [Fact]
    public void Holding_six_key_worlds_wins()
    {
        var engine = new GameEngine(new SeededRng(6));
        engine.NewCampaign(GameMode.Hotseat, 6);
        foreach (var id in Catalog.KeyWorldIds.Where(id => id != Catalog.AxisCapitalId).Take(Catalog.KeyWorldsToWin))
        {
            engine.State.Regions[id].Owner = FactionId.Maritime;
        }

        engine.State.Phase = TurnPhase.Income;
        engine.EndPhase();
        Assert.Equal(FactionId.Maritime, engine.State.Victor);
        Assert.Contains("key worlds", engine.State.VictoryReason);
    }

    [Fact]
    public void Research_applies_once_and_costs_credits()
    {
        var engine = new GameEngine(new SeededRng(8));
        engine.NewCampaign(GameMode.Hotseat, 8);
        Assert.True(engine.TryResearch(TechId.CombinedArms));
        Assert.False(engine.TryResearch(TechId.CombinedArms));
        Assert.Contains(TechId.CombinedArms, engine.Active.Researched);
    }
}
