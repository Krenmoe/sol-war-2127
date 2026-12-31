using SolWar.Core;

namespace SolWar.Core.Tests;

public class CatalogTests
{
    [Fact]
    public void Map_has_between_20_and_30_regions()
    {
        Assert.InRange(Catalog.Regions.Count, 20, 30);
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
    [InlineData(UnitTypeId.NeedleSwarm, 3, 1, 2, 1)]
    [InlineData(UnitTypeId.IronLegion, 4, 2, 3, 1)]
    [InlineData(UnitTypeId.SiegeWalker, 6, 3, 3, 1)]
    [InlineData(UnitTypeId.CipherLance, 5, 1, 1, 1)]
    [InlineData(UnitTypeId.RailFrigate, 8, 3, 3, 2)]
    [InlineData(UnitTypeId.GhostCorvette, 6, 3, 2, 3)]
    [InlineData(UnitTypeId.ArkCarrier, 12, 1, 3, 2)]
    [InlineData(UnitTypeId.AegisDreadnought, 16, 4, 4, 2)]
    [InlineData(UnitTypeId.HeliosLance, 10, 3, 4, 0)]
    [InlineData(UnitTypeId.AegisLattice, 5, 1, 3, 0)]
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
        Assert.False(Catalog.CanOccupy(UnitTypeId.IronLegion, RegionKind.Station));
        Assert.False(Catalog.CanOccupy(UnitTypeId.NeedleSwarm, RegionKind.Lane));
        Assert.True(Catalog.CanOccupy(UnitTypeId.RailFrigate, RegionKind.Lane));
        Assert.True(Catalog.CanOccupy(UnitTypeId.HeliosLance, RegionKind.World));
    }

    [Fact]
    public void Capitals_and_key_worlds_are_defined()
    {
        Assert.Equal(9, Catalog.KeyWorldIds.Count);
        Assert.Contains("earth", Catalog.KeyWorldIds);
        Assert.Contains("titan", Catalog.KeyWorldIds);
        Assert.True(Catalog.RegionById["earth"].IsFactory);
        Assert.True(Catalog.RegionById["titan"].IsFactory);
    }
}
