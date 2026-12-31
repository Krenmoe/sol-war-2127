namespace SolWar.Core;

/// <summary>Injectable RNG so combat and tests stay deterministic.</summary>
public interface IRng
{
    /// <summary>Returns an integer in [0, maxExclusive).</summary>
    int Next(int maxExclusive);

    /// <summary>Returns a d6 result in [1, 6].</summary>
    int RollD6();
}

public sealed class SeededRng : IRng
{
    private readonly Random _random;

    public SeededRng(int seed)
    {
        Seed = seed;
        _random = new Random(seed);
    }

    public int Seed { get; }

    public int Next(int maxExclusive) => _random.Next(maxExclusive);

    public int RollD6() => _random.Next(1, 7);
}

public sealed class SystemRng : IRng
{
    private readonly Random _random = new();

    public int Next(int maxExclusive) => _random.Next(maxExclusive);

    public int RollD6() => _random.Next(1, 7);
}

/// <summary>Test RNG that yields a fixed d6 face, or a repeating sequence of faces.</summary>
public sealed class ScriptedRng : IRng
{
    private readonly int[] _faces;
    private int _index;

    public ScriptedRng(params int[] faces)
    {
        if (faces.Length == 0)
        {
            throw new ArgumentException("At least one face is required.", nameof(faces));
        }

        _faces = faces;
    }

    public int Next(int maxExclusive)
    {
        var face = NextFace();
        return Math.Clamp(face - 1, 0, Math.Max(0, maxExclusive - 1));
    }

    public int RollD6() => NextFace();

    private int NextFace()
    {
        var face = _faces[_index % _faces.Length];
        _index++;
        return Math.Clamp(face, 1, 6);
    }
}
