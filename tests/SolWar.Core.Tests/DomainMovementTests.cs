using SolWar.Core;

namespace SolWar.Core.Tests;

public class DomainMovementTests
{
    [Fact]
    public void Ground_cannot_enter_sea_or_orbit()
    {
        var engine = Ready();
        var infantry = engine.State.Units.First(u => u.RegionId == "washington" && u.Type == UnitTypeId.Infantry);
        Assert.False(engine.TryMove(infantry.Id, "north_atlantic"));
        Assert.False(engine.TryMove(infantry.Id, "leo_americas"));
        Assert.True(engine.TryMove(infantry.Id, "canada"));
    }

    [Fact]
    public void Sea_units_stay_in_sea_zones()
    {
        var engine = Ready();
        var ship = engine.State.Units.First(u => u.RegionId == "north_atlantic" && u.Type == UnitTypeId.Destroyer);
        Assert.False(engine.TryMove(ship.Id, "washington"));
        Assert.False(engine.TryMove(ship.Id, "leo_atlantic"));
        Assert.True(engine.TryMove(ship.Id, "mediterranean"));
    }

    [Fact]
    public void Air_can_cross_land_and_sea_but_not_orbit()
    {
        var engine = Ready();
        var fighter = engine.State.Units.First(u => u.RegionId == "western_us" && u.Type == UnitTypeId.Fighter);
        Assert.True(engine.TryMove(fighter.Id, "north_pacific"));
        Assert.False(engine.TryMove(fighter.Id, "leo_pacific"));
    }

    [Fact]
    public void Space_units_stay_in_orbital_zones()
    {
        var engine = Ready();
        var sat = engine.State.Units.First(u => u.RegionId == "leo_americas" && u.Type == UnitTypeId.Satellite);
        Assert.False(engine.TryMove(sat.Id, "washington"));
        Assert.True(engine.TryMove(sat.Id, "geo_west"));
    }

    [Fact]
    public void Air_move_is_limited_by_remaining_range()
    {
        var engine = Ready();
        var drone = new UnitInstance
        {
            Type = UnitTypeId.DroneSwarm,
            Owner = FactionId.Maritime,
            Controller = PlayerId.P0,
            RegionId = "washington",
            RemainingMove = 1
        };
        engine.State.Units.Add(drone);
        Assert.True(engine.TryMove(drone.Id, "canada"));
        Assert.False(engine.TryMove(drone.Id, "alaska"));
    }

    [Fact]
    public void Orbital_units_join_a_battle_in_an_adjacent_territory()
    {
        var state = CampaignSetup.CreateNew(GameMode.Hotseat, 21);
        state.Units.Clear();
        state.Phase = TurnPhase.Combat;
        state.ActiveFaction = FactionId.Maritime;
        state.Regions["india"].Owner = FactionId.Axis;
        state.Units.Add(new UnitInstance
        {
            Type = UnitTypeId.Infantry,
            Owner = FactionId.Maritime,
            Controller = PlayerId.P0,
            RegionId = "india"
        });
        state.Units.Add(new UnitInstance
        {
            Type = UnitTypeId.Armor,
            Owner = FactionId.Axis,
            Controller = PlayerId.P1,
            RegionId = "india"
        });
        var platform = new UnitInstance
        {
            Type = UnitTypeId.OrbitalPlatform,
            Owner = FactionId.Maritime,
            Controller = PlayerId.P0,
            RegionId = "leo_asia"
        };
        state.Units.Add(platform);

        Assert.True(Catalog.IsOrbitalSupport(platform, "india"));
        Assert.Contains(platform, CombatResolver.Participants(state, "india"));

        var engine = new GameEngine(state, new ScriptedRng([1]));
        engine.RefreshContested();
        Assert.Contains("india", engine.State.ContestedRegionIds);
        Assert.True(engine.BeginCombat("india"));
        engine.ResolveCombatRound();
        Assert.Contains(engine.State.ActiveBattle!.LastShots, s => s.SourceId == platform.Id);
    }

    [Fact]
    public void Sea_and_space_pieces_deploy_from_an_adjacent_factory()
    {
        var engine = new GameEngine(new SeededRng(4));
        engine.NewCampaign(GameMode.Hotseat, 4);
        Assert.True(engine.TryQueueBuild(UnitTypeId.Destroyer));
        Assert.True(engine.TryQueueBuild(UnitTypeId.Satellite));
        engine.EndPhase();
        Assert.False(engine.TryDeploy("washington", UnitTypeId.Destroyer));
        Assert.True(engine.TryDeploy("north_atlantic", UnitTypeId.Destroyer));
        Assert.False(engine.TryDeploy("washington", UnitTypeId.Satellite));
        Assert.True(engine.TryDeploy("leo_americas", UnitTypeId.Satellite));
    }

    private static GameEngine Ready()
    {
        var engine = new GameEngine(new SeededRng(4));
        engine.NewCampaign(GameMode.Hotseat, 4);
        engine.EndPhase();
        Assert.Equal(TurnPhase.DeployMove, engine.State.Phase);
        return engine;
    }
}
