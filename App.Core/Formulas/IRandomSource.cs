namespace App.Core.Formulas;

/// <summary>
/// Abstraction over dice randomness. Production code uses
/// <see cref="SystemRandomSource"/>; tests substitute a fixed/scripted source
/// so dice-based formulas can be asserted on deterministically.
/// </summary>
public interface IRandomSource
{
    /// <summary>Returns a value from 1 to <paramref name="sides"/>, inclusive.</summary>
    int Roll(int sides);
}

/// <summary>Real dice rolls, backed by <see cref="Random"/>.</summary>
public sealed class SystemRandomSource : IRandomSource
{
    private readonly Random _random;

    public SystemRandomSource(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public int Roll(int sides)
    {
        if (sides < 1)
            throw new ArgumentOutOfRangeException(nameof(sides), "A die must have at least 1 side.");
        return _random.Next(1, sides + 1);
    }
}
