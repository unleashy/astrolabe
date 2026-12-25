namespace Astrolabe.Core;

/// <summary>
/// A range of <see cref="Rune"/>s. Both <see cref="Min"/> and <see cref="Max"/> are inclusive.
/// </summary>
/// <param name="Min">The lower bound of the range.</param>
/// <param name="Max">The upper bound of the range.</param>
public readonly record struct RuneRange(Rune Min, Rune Max) : IComparable<RuneRange>
{
    public static RuneRange Create(int singleton) => Create(new Rune(singleton));
    public static RuneRange Create(Rune singleton) => new(singleton, singleton);
    public static RuneRange Create(int min, int max) => new(new Rune(min), new Rune(max));

    /// <summary>
    /// Returns true if <see cref="Min"/> is greater than <see cref="Max"/>.
    /// </summary>
    public bool IsEmpty => Min > Max;

    /// <summary>
    /// Returns true if this range contains a single rune.
    /// </summary>
    public bool IsSingleton => Min == Max;

    [Pure]
    public bool Contains(Rune rune) => Min <= rune && rune <= Max;

    /// <summary>
    /// Returns true if the ranges share any runes, and false otherwise. Empty ranges never overlap.
    /// </summary>
    [Pure]
    public bool Overlaps(RuneRange other) =>
        !(IsEmpty || other.IsEmpty) &&
        Min <= other.Max && other.Min <= Max;

    /// <summary>
    /// Returs true if the ranges overlap or have no gap between them, and false otherwise.
    /// Empty ranges are always contiguous.
    /// </summary>
    [Pure]
    public bool IsContiguousWith(RuneRange other) =>
        IsEmpty || other.IsEmpty ||
        Min.Value <= other.Max.Value + 1 && other.Min.Value <= Max.Value + 1;

    /// <summary>
    /// Merges the ranges into a single range containing all runes in both ranges. Returns null
    /// if the ranges are not <see cref="IsContiguousWith">contiguous</see>. If a range is empty,
    /// returns the non-empty range, or this range if both are empty.
    /// </summary>
    [Pure]
    public RuneRange? Merge(RuneRange other)
    {
        if (other.IsEmpty) return this;
        if (IsEmpty) return other;
        if (!IsContiguousWith(other)) return null;

        return new RuneRange {
            Min = (Rune)Math.Min(Min.Value, other.Min.Value),
            Max = (Rune)Math.Max(Max.Value, other.Max.Value),
        };
    }

    [Pure]
    public RuneRange? Intersect(RuneRange other)
    {
        if (!Overlaps(other)) return null;

        return new RuneRange {
            Min = (Rune)Math.Max(Min.Value, other.Min.Value),
            Max = (Rune)Math.Min(Max.Value, other.Max.Value),
        };
    }

    public override string ToString()
    {
        return Min == Max ? Rune.Escape(Min) : $"{Rune.Escape(Min)}-{Rune.Escape(Max)}";
    }

    public int CompareTo(RuneRange other)
    {
        var minComparison = Min.CompareTo(other.Min);
        return minComparison != 0 ? minComparison : Max.CompareTo(other.Max);
    }

    public static bool operator <(RuneRange left, RuneRange right) => left.CompareTo(right) < 0;
    public static bool operator >(RuneRange left, RuneRange right) => left.CompareTo(right) > 0;
    public static bool operator <=(RuneRange left, RuneRange right) => left.CompareTo(right) <= 0;
    public static bool operator >=(RuneRange left, RuneRange right) => left.CompareTo(right) >= 0;
}
