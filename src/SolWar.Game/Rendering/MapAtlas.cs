using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SolWar.Core;

namespace SolWar.Game.Rendering;

/// <summary>
/// High-resolution equirectangular board baked from Natural Earth 50m country outlines.
/// Natural Earth data is public domain.
/// </summary>
public sealed class MapAtlas : IDisposable
{
    public const int TexW = 4096;
    public const int TexH = 2048;

    private readonly short[] _region;
    private readonly Color[] _terrain;
    private Texture2D? _texture;
    private string _ownerKey = "";

    public Texture2D Texture => _texture ?? throw new InvalidOperationException("Map atlas is not loaded.");

    private MapAtlas(short[] region, Color[] terrain)
    {
        _region = region;
        _terrain = terrain;
    }

    public static MapAtlas Load(GraphicsDevice gd)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Content", "Map", "countries.geojson");
        var atlas = Rasterize(path);
        atlas._texture = new Texture2D(gd, TexW, TexH);
        atlas._texture.SetData(atlas._terrain);
        return atlas;
    }

    public void RefreshOwners(GraphicsDevice gd, GameState state)
    {
        var key = string.Join(",", Catalog.Regions.Select(r => (int)state.Regions[r.Id].Owner));
        if (key == _ownerKey && _texture is not null)
        {
            return;
        }

        _ownerKey = key;
        var pixels = new Color[_terrain.Length];
        Array.Copy(_terrain, pixels, pixels.Length);
        for (var i = 0; i < _region.Length; i++)
        {
            var idx = _region[i];
            if (idx < 0)
            {
                continue;
            }

            var def = Catalog.Regions[idx];
            var owner = state.Regions[def.Id].Owner;
            pixels[i] = def.Kind is RegionKind.Sea or RegionKind.Strait
                ? SeaTint(pixels[i], owner)
                : Tint(pixels[i], owner, idx);
        }

        _texture ??= new Texture2D(gd, TexW, TexH);
        _texture.SetData(pixels);
    }

    public string? RegionAtWorld(Vector2 world)
    {
        var u = (world.X - WorldMap.Left) / WorldMap.Width;
        var v = (world.Y - WorldMap.Top) / WorldMap.Height;
        if (u < 0 || v < 0 || u >= 1 || v >= 1)
        {
            return null;
        }

        var x = Math.Clamp((int)(u * TexW), 0, TexW - 1);
        var y = Math.Clamp((int)(v * TexH), 0, TexH - 1);
        var idx = _region[y * TexW + x];
        return idx >= 0 ? Catalog.Regions[idx].Id : null;
    }

    public void Dispose() => _texture?.Dispose();

    private static MapAtlas Rasterize(string path)
    {
        var region = new short[TexW * TexH];
        Array.Fill(region, (short)-1);
        var terrain = new Color[TexW * TexH];
        for (var y = 0; y < TexH; y++)
        {
            var lat = 90f - (y + 0.5f) / TexH * 180f;
            var shade = 0.92f + 0.08f * MathF.Sin(lat * 0.04f);
            var ocean = new Color((int)(46 * shade), (int)(78 * shade), (int)(96 * shade));
            for (var x = 0; x < TexW; x++)
            {
                terrain[y * TexW + x] = ocean;
            }
        }

        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var indexOf = Catalog.Regions
            .Select((r, i) => (r.Id, i))
            .ToDictionary(t => t.Id, t => t.i, StringComparer.Ordinal);

        foreach (var feature in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var adm = feature.GetProperty("properties").GetProperty("ADM0_A3").GetString() ?? "";
            foreach (var polygon in Polygons(feature.GetProperty("geometry")))
            {
                FillPolygon(polygon, adm, region, terrain, indexOf);
            }
        }

        PaintSeaZones(region, terrain, indexOf);
        DrawBorders(region, terrain);
        return new MapAtlas(region, terrain);
    }

    private static void PaintSeaZones(short[] region, Color[] terrain, Dictionary<string, int> indexOf)
    {
        var seas = Catalog.Regions
            .Where(r => r.Kind is RegionKind.Sea or RegionKind.Strait)
            .Select(r => (r.Id, Index: indexOf[r.Id], r.Lat, r.Lon))
            .ToArray();

        for (var y = 0; y < TexH; y++)
        {
            var lat = 90f - (y + 0.5f) / TexH * 180f;
            for (var x = 0; x < TexW; x++)
            {
                var i = y * TexW + x;
                if (region[i] != -1)
                {
                    continue;
                }

                var lon = (x + 0.5f) / TexW * 360f - 180f;
                var id = SeaFor(lat, lon, seas);
                var idx = indexOf[id];
                region[i] = (short)idx;
                terrain[i] = SeaColor(idx, lat);
            }
        }
    }

    private static string SeaFor(float lat, float lon, (string Id, int Index, float Lat, float Lon)[] seas)
    {
        if (lat is >= 50f and <= 62f && lon is >= -5f and <= 13f)
        {
            return "north_sea";
        }

        if (lat is >= 30f and <= 46f && lon is >= -6f and <= 36f)
        {
            return "mediterranean";
        }

        var best = seas[0].Id;
        var bestD = float.MaxValue;
        foreach (var sea in seas)
        {
            if (sea.Id is "north_sea" or "mediterranean")
            {
                continue;
            }

            var dLon = MathF.Abs(lon - sea.Lon);
            dLon = MathF.Min(dLon, 360f - dLon);
            var dLat = lat - sea.Lat;
            var d = dLat * dLat + dLon * dLon;
            if (d < bestD)
            {
                bestD = d;
                best = sea.Id;
            }
        }

        return best;
    }

    private static Color SeaColor(int idx, float lat)
    {
        var shade = 0.94f + 0.06f * MathF.Cos(lat * 0.03f);
        var lift = (idx * 5) % 12;
        return new Color(
            (int)((38 + lift) * shade),
            (int)((86 + lift) * shade),
            (int)((112 + lift / 2) * shade));
    }

    private static void FillPolygon(List<Vector2[]> rings, string adm, short[] region, Color[] terrain, Dictionary<string, int> indexOf)
    {
        var minX = TexW - 1;
        var minY = TexH - 1;
        var maxX = 0;
        var maxY = 0;
        foreach (var ring in rings)
        {
            foreach (var p in ring)
            {
                minX = Math.Min(minX, (int)MathF.Floor(p.X));
                minY = Math.Min(minY, (int)MathF.Floor(p.Y));
                maxX = Math.Max(maxX, (int)MathF.Ceiling(p.X));
                maxY = Math.Max(maxY, (int)MathF.Ceiling(p.Y));
            }
        }

        minX = Math.Clamp(minX, 0, TexW - 1);
        maxX = Math.Clamp(maxX, 0, TexW - 1);
        minY = Math.Clamp(minY, 0, TexH - 1);
        maxY = Math.Clamp(maxY, 0, TexH - 1);

        var hits = new List<float>(32);
        for (var y = minY; y <= maxY; y++)
        {
            var scan = y + 0.5f;
            hits.Clear();
            foreach (var ring in rings)
            {
                for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                {
                    var a = ring[i];
                    var b = ring[j];
                    if ((a.Y > scan) == (b.Y > scan))
                    {
                        continue;
                    }

                    var xHit = a.X + (scan - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                    hits.Add(xHit);
                }
            }

            if (hits.Count < 2)
            {
                continue;
            }

            hits.Sort();
            var lat = 90f - scan / TexH * 180f;
            for (var h = 0; h + 1 < hits.Count; h += 2)
            {
                var x0 = Math.Clamp((int)MathF.Ceiling(hits[h]), minX, maxX);
                var x1 = Math.Clamp((int)MathF.Floor(hits[h + 1]), minX, maxX);
                for (var x = x0; x <= x1; x++)
                {
                    var lon = (x + 0.5f) / TexW * 360f - 180f;
                    var id = RegionFor(adm, lat, lon);
                    var i = y * TexW + x;
                    if (id is not null && indexOf.TryGetValue(id, out var idx))
                    {
                        region[i] = (short)idx;
                        terrain[i] = LandColor(lat, lon, idx);
                    }
                    else
                    {
                        region[i] = -2;
                        terrain[i] = new Color(168, 158, 132);
                    }
                }
            }
        }
    }

    private static void DrawBorders(short[] region, Color[] terrain)
    {
        var border = new Color(62, 52, 40);
        for (var y = 1; y < TexH - 1; y++)
        {
            for (var x = 1; x < TexW - 1; x++)
            {
                var i = y * TexW + x;
                var id = region[i];
                if (id == -1)
                {
                    continue;
                }

                if (region[i - 1] != id || region[i + 1] != id || region[i - TexW] != id || region[i + TexW] != id)
                {
                    terrain[i] = border;
                }
            }
        }
    }

    private static Color LandColor(float lat, float lon, int idx)
    {
        var n = MathF.Sin(lat * 0.17f + lon * 0.11f) * 6f + MathF.Sin(lon * 0.31f) * 4f;
        var baseC = 168 + (idx * 7) % 10;
        return new Color(
            Math.Clamp((int)(baseC + n), 140, 196),
            Math.Clamp((int)(baseC - 8 + n * 0.6f), 132, 186),
            Math.Clamp((int)(baseC - 28 + n * 0.3f), 108, 160));
    }

    private static Color Tint(Color land, FactionId owner, int idx) => owner switch
    {
        FactionId.Maritime => new Color(62, 98, 128),
        FactionId.Axis => new Color(148, 62, 52),
        _ => NeutralColor(idx)
    };

    private static Color SeaTint(Color sea, FactionId owner) => owner switch
    {
        FactionId.Maritime => new Color((sea.R + 40) / 2, (sea.G + 78) / 2, (sea.B + 110) / 2),
        FactionId.Axis => new Color((sea.R + 110) / 2, (sea.G + 52) / 2, (sea.B + 48) / 2),
        _ => sea
    };

    private static Color NeutralColor(int idx)
    {
        Color[] palette =
        [
            new(176, 154, 104),
            new(150, 142, 96),
            new(164, 132, 88),
            new(138, 146, 112),
            new(170, 148, 120),
            new(146, 128, 108)
        ];
        return palette[Math.Abs(idx) % palette.Length];
    }

    private static IEnumerable<List<Vector2[]>> Polygons(JsonElement geometry)
    {
        var type = geometry.GetProperty("type").GetString();
        var coords = geometry.GetProperty("coordinates");
        if (type == "Polygon")
        {
            yield return ReadPolygon(coords);
        }
        else if (type == "MultiPolygon")
        {
            foreach (var poly in coords.EnumerateArray())
            {
                yield return ReadPolygon(poly);
            }
        }
    }

    private static List<Vector2[]> ReadPolygon(JsonElement polygon)
    {
        var rings = new List<Vector2[]>();
        foreach (var ring in polygon.EnumerateArray())
        {
            var pts = new List<Vector2>();
            foreach (var pt in ring.EnumerateArray())
            {
                var lon = pt[0].GetSingle();
                var lat = pt[1].GetSingle();
                var x = (lon + 180f) / 360f * TexW;
                var y = (90f - lat) / 180f * TexH;
                pts.Add(new Vector2(x, y));
            }

            if (pts.Count >= 3)
            {
                rings.Add(pts.ToArray());
            }
        }

        return rings;
    }

    internal static string? RegionFor(string adm, float lat, float lon)
    {
        if (adm is "ATA" or "ATF" or "HMD" or "SGS")
        {
            return null;
        }

        return adm switch
        {
            "USA" => lat >= 51f && (lon <= -129f || lon >= 170f) ? "alaska" : lon < -100f ? "western_us" : "washington",
            "CAN" => "canada",
            "MEX" => "mexico",
            "RUS" => lon < 90f ? "russia_west" : "russia_east",
            "CHN" => ChinaRegion(lat, lon),
            "HKG" or "MAC" => "south_china",
            "TWN" => "taiwan",
            "PRK" => "north_korea",
            "KOR" => "south_korea",
            "JPN" => "japan",
            "PHL" => "philippines",
            "AUS" or "NZL" or "PNG" => "australia",
            "IND" or "LKA" or "NPL" or "BTN" or "BGD" => "india",
            "PAK" or "AFG" => "pakistan",
            "IRN" => "iran",
            "BLR" => "belarus",
            "GBR" or "IRL" or "IMN" or "JEY" or "GGY" => "united_kingdom",
            _ => NamedRegion(adm, lon)
        };
    }

    private static string ChinaRegion(float lat, float lon)
    {
        if (lat >= 41f && lon >= 118f)
        {
            return "manchuria";
        }

        if (lat >= 35.5f && lon >= 108f)
        {
            return "beijing";
        }

        return lat < 28.5f ? "south_china" : "china_interior";
    }

    private static string? NamedRegion(string adm, float lon)
    {
        if (LatinAmerica.Contains(adm))
        {
            return "latin_america";
        }

        if (Scandinavia.Contains(adm))
        {
            return "scandinavia";
        }

        if (WesternEurope.Contains(adm))
        {
            return "western_europe";
        }

        if (EasternNato.Contains(adm))
        {
            return "eastern_nato";
        }

        if (CentralAsia.Contains(adm))
        {
            return "central_asia";
        }

        if (MiddleEast.Contains(adm))
        {
            return "middle_east";
        }

        if (SoutheastAsia.Contains(adm))
        {
            return "southeast_asia";
        }

        if (WestAfrica.Contains(adm) || (Africa.Contains(adm) && lon < 20f))
        {
            return "west_africa";
        }

        if (Africa.Contains(adm))
        {
            return "east_africa";
        }

        return null;
    }

    private static readonly HashSet<string> LatinAmerica =
    [
        "GTM", "BLZ", "SLV", "HND", "NIC", "CRI", "PAN", "CUB", "JAM", "HTI", "DOM", "PRI", "BHS",
        "COL", "VEN", "GUY", "SUR", "ECU", "PER", "BRA", "BOL", "PRY", "CHL", "ARG", "URY", "TTO",
        "BRB", "GRD", "LCA", "VCT", "ATG", "DMA", "KNA", "ABW", "CUW", "SXM", "CYM", "TCA", "VIR",
        "VGB", "AIA", "MSR", "BLM", "MAF", "GLP", "MTQ", "FLK"
    ];

    private static readonly HashSet<string> Scandinavia = ["NOR", "SWE", "FIN", "DNK", "ISL", "FRO", "ALD"];

    private static readonly HashSet<string> WesternEurope =
    [
        "FRA", "DEU", "BEL", "NLD", "LUX", "CHE", "AUT", "ITA", "ESP", "PRT", "AND", "MCO", "SMR",
        "VAT", "LIE", "MLT", "GRC", "CYP", "CYN"
    ];

    private static readonly HashSet<string> EasternNato =
    [
        "POL", "CZE", "SVK", "HUN", "ROU", "BGR", "EST", "LVA", "LTU", "SVN", "HRV", "BIH", "SRB",
        "MNE", "MKD", "ALB", "KOS", "UKR", "MDA"
    ];

    private static readonly HashSet<string> CentralAsia = ["KAZ", "UZB", "TKM", "KGZ", "TJK", "MNG"];

    private static readonly HashSet<string> MiddleEast =
    [
        "TUR", "SYR", "LBN", "ISR", "PSX", "JOR", "IRQ", "KWT", "SAU", "BHR", "QAT", "ARE", "OMN",
        "YEM", "GEO", "ARM", "AZE"
    ];

    private static readonly HashSet<string> SoutheastAsia =
    [
        "MMR", "THA", "LAO", "KHM", "VNM", "MYS", "SGP", "IDN", "BRN", "TLS"
    ];

    private static readonly HashSet<string> WestAfrica =
    [
        "MAR", "DZA", "TUN", "LBY", "MRT", "MLI", "NER", "SEN", "GMB", "GNB", "GIN", "SLE", "LBR",
        "CIV", "GHA", "TGO", "BEN", "NGA", "CMR", "TCD", "CAF", "COG", "GAB", "GNQ", "STP", "CPV",
        "SAH", "BFA"
    ];

    private static readonly HashSet<string> Africa =
    [
        "EGY", "SDN", "SDS", "ERI", "DJI", "ETH", "SOM", "SOL", "KEN", "UGA", "RWA", "BDI", "TZA",
        "COD", "AGO", "ZMB", "MWI", "MOZ", "ZWE", "BWA", "NAM", "ZAF", "LSO", "SWZ", "MDG", "COM",
        "MUS", "SYC", "ESH"
    ];
}
