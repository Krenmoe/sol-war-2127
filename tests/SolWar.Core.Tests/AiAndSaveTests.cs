using SolWar.Core;

namespace SolWar.Core.Tests;

public class AiAndSaveTests
{
    [Fact]
    public void Ai_turn_only_issues_legal_state_changes()
    {
        var engine = new GameEngine(new SeededRng(99));
        engine.NewCampaign(GameMode.SinglePlayer, 99);
        // Human Concord skips to Combine AI.
        engine.EndPhase();
        engine.EndPhase();
        engine.EndPhase();
        engine.EndPhase();
        Assert.Equal(FactionId.Axis, engine.State.ActiveFaction);
        Assert.False(engine.State.Players[1].IsHuman);

        var creditsBefore = engine.Active.Credits;
        var ai = new AiOpponent(engine);
        ai.PlayTurn();

        Assert.Equal(FactionId.Maritime, engine.State.ActiveFaction);
        Assert.True(engine.State.TurnNumber >= 2);
        Assert.All(engine.State.Units, u =>
        {
            Assert.True(Catalog.RegionById.ContainsKey(u.RegionId));
            Assert.True(Catalog.CanOccupy(u.Type, Catalog.RegionById[u.RegionId].Kind));
        });
        Assert.True(engine.State.Players[1].Credits >= 0);
        Assert.True(creditsBefore >= 0);
        Assert.All(engine.State.Players, p => Assert.True(p.Credits >= 0));
    }

    [Fact]
    public void Ai_does_not_spend_more_than_available_credits_on_research_and_build()
    {
        var engine = new GameEngine(new SeededRng(21));
        engine.NewCampaign(GameMode.SinglePlayer, 21);
        engine.State.ActiveFaction = FactionId.Axis;
        engine.State.Phase = TurnPhase.ResearchBuild;
        engine.State.ActivePlayer = PlayerId.P1;
        engine.State.Players[1].IsHuman = false;
        CampaignSetup.ResetMoves(engine.State, PlayerId.P1);
        var start = engine.Active.Credits + engine.IncomeOf(PlayerId.P1);
        new AiOpponent(engine).PlayTurn();
        Assert.True(engine.State.Players[1].Credits <= start + 5);
        Assert.True(engine.State.Players[1].Credits >= 0);
    }

    [Fact]
    public void Save_load_round_trip_preserves_campaign()
    {
        var engine = new GameEngine(new SeededRng(12));
        engine.NewCampaign(GameMode.Hotseat, 12);
        engine.TryResearch(TechId.AerialRefueling);
        engine.TryQueueBuild(UnitTypeId.Submarine);
        engine.EndPhase();
        engine.TryDeploy("north_atlantic", UnitTypeId.Submarine);

        var dir = Path.Combine(Path.GetTempPath(), "solwar-tests-" + Guid.NewGuid().ToString("N"));
        var path = CampaignStore.Save(engine.State, dir, "roundtrip.json");
        var loaded = CampaignStore.Load(path);
        var jsonA = CampaignStore.Serialize(engine.State);
        var jsonB = CampaignStore.Serialize(loaded);
        Assert.Equal(jsonA, jsonB);
        Assert.Equal(engine.State.Units.Count, loaded.Units.Count);
        Assert.Contains(TechId.AerialRefueling, loaded.Players[0].Researched);
        Assert.Equal(engine.State.Regions["washington"].Owner, loaded.Regions["washington"].Owner);
        Directory.Delete(dir, true);
    }

    [Fact]
    public void Default_save_directory_ends_with_solwar_folder()
    {
        var dir = CampaignStore.DefaultDirectory();
        Assert.EndsWith("SolWar2127", dir);
    }
}
