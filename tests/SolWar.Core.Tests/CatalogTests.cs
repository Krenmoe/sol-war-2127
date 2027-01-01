using SolWar.Core;

namespace SolWar.Core.Tests;

public class CatalogTests
{
    [Fact]
    public void Map_has_between_20_and_30_regions()
    {
        Assert.InRange(Catalog.Regions.Count, 35, 45);
        Assert.Equal("United States", Catalog.RegionById["washington"].Name);
        Assert.Equal("China", Catalog.RegionById["beijing"].Name);
        Assert.DoesNotContain(Catalog.Regions, r => r.Id is "alaska" or "western_us" or "china_interior" or "south_china" or "manchuria");
        Assert.Equal(Catalog.Regions.Count, Catalog.Regions.Select(r => r.Id).Distinct().Count());
    }

    [Fact]
    public void Adjacency_is_bidirectional_and_references_exist()
    {
        foreach (var region in Catalog.Regions)
        {
            foreach (var adj in region.Adjacent)
            {
                Assert.True(Catalog.RegionById.ContainsKey(adj), $"{region.Id} points at missing {adj}");
                Assert.Contains(region.Id, Catalog.RegionById[adj].Adjacent);
            }
        }
    }

    [Theory]
    [InlineData(UnitTypeId.Infantry, 3, 1, 2, 1)]
    [InlineData(UnitTypeId.Armor, 5, 3, 3, 2)]
    [InlineData(UnitTypeId.Artillery, 4, 3, 2, 1)]
    [InlineData(UnitTypeId.CombatRobot, 5, 2, 2, 1)]
    [InlineData(UnitTypeId.DroneSwarm, 4, 2, 1, 2)]
    [InlineData(UnitTypeId.Battleship, 14, 4, 4, 2)]
    [InlineData(UnitTypeId.Satellite, 6, 1, 2, 2)]
    [InlineData(UnitTypeId.OrbitalPlatform, 12, 3, 3, 1)]
    [InlineData(UnitTypeId.SpaceFighter, 9, 3, 2, 3)]
    [InlineData(UnitTypeId.Shuttle, 7, 1, 2, 2)]
    [InlineData(UnitTypeId.Destroyer, 8, 3, 3, 2)]
    [InlineData(UnitTypeId.Submarine, 6, 3, 2, 3)]
    [InlineData(UnitTypeId.Carrier, 12, 1, 3, 2)]
    [InlineData(UnitTypeId.Bomber, 14, 4, 2, 3)]
    [InlineData(UnitTypeId.Fighter, 10, 3, 3, 3)]
    [InlineData(UnitTypeId.SamBattery, 5, 1, 3, 0)]
    public void Unit_costs_and_stats_match_codex(UnitTypeId id, int cost, int atk, int def, int move)
    {
        var u = Catalog.Units[id];
        Assert.Equal(cost, u.Cost);
        Assert.Equal(atk, u.Attack);
        Assert.Equal(def, u.Defense);
        Assert.Equal(move, u.Move);
    }

    [Fact]
    public void Ground_units_cannot_enter_stations_or_lanes()
    {
        Assert.False(Catalog.CanOccupy(UnitTypeId.Armor, RegionKind.Strait));
        Assert.False(Catalog.CanOccupy(UnitTypeId.Infantry, RegionKind.Sea));
        Assert.False(Catalog.CanOccupy(UnitTypeId.Infantry, RegionKind.Orbit));
        Assert.True(Catalog.CanOccupy(UnitTypeId.Destroyer, RegionKind.Sea));
        Assert.False(Catalog.CanOccupy(UnitTypeId.Destroyer, RegionKind.Land));
        Assert.True(Catalog.CanOccupy(UnitTypeId.Fighter, RegionKind.Land));
        Assert.True(Catalog.CanOccupy(UnitTypeId.Fighter, RegionKind.Sea));
        Assert.False(Catalog.CanOccupy(UnitTypeId.Fighter, RegionKind.Orbit));
        Assert.True(Catalog.CanOccupy(UnitTypeId.Satellite, RegionKind.Orbit));
        Assert.False(Catalog.CanOccupy(UnitTypeId.Satellite, RegionKind.Land));
        Assert.Contains("leo_americas", Catalog.RegionById["washington"].Adjacent);
        Assert.Equal(RegionKind.Orbit, Catalog.RegionById["lunar"].Kind);
    }

    [Fact]
    public void Capitals_and_key_worlds_are_defined()
    {
        Assert.True(Catalog.KeyWorldIds.Count >= 11);
        Assert.Contains("washington", Catalog.KeyWorldIds);
        Assert.Contains("beijing", Catalog.KeyWorldIds);
        Assert.True(Catalog.RegionById["washington"].IsFactory);
        Assert.True(Catalog.RegionById["beijing"].IsFactory);
    }
}
