namespace Astrolabe.Core;

/// <summary>
/// An immutable, ordered set of disjoint <see cref="RuneRange">RuneRanges</see>.
/// </summary>
public readonly record struct RuneSet : IEnumerable<RuneRange>, IComparable<RuneSet>
{
    public static readonly RuneSet Empty = new([]);
    public static readonly RuneSet Full = new([new RuneRange(Rune.MinValue, Rune.MaxValue)]);

    /// <summary>
    /// Creates a singleton <see cref="RuneSet"/>. If the range is empty, returns an empty set.
    /// </summary>
    public static RuneSet Create(RuneRange range)
    {
        return range.IsEmpty ? Empty : new RuneSet([range]);
    }

    /// <summary>
    /// Creates a <see cref="RuneSet"/> from the given disjoint ranges. Empty ranges are dropped.
    /// </summary>
    /// <exception cref="ArgumentException">The ranges are not disjoint.</exception>
    public static RuneSet Create(params IEnumerable<RuneRange> ranges)
    {
        var set = ranges
            .Where(range => !range.IsEmpty)
            .Order()
            .ToImmutableArray();

        foreach (var (l, r) in set.Pairwise()) {
            if (l.IsContiguousWith(r)) {
                throw new ArgumentException(
                    message: $"Ranges are not disjoint: {l} and {r} are contiguous",
                    paramName: nameof(ranges)
                );
            }
        }

        return new RuneSet(set);
    }

    /// <summary>
    /// Creates a <see cref="RuneSet"/> by merging all contiguous ranges. Empty ranges are dropped.
    /// </summary>
    public static RuneSet CreateMerging(params IEnumerable<RuneRange> ranges) =>
        new(
            ranges
                .Where(range => !range.IsEmpty)
                .Order()
                .AggregateWhile((a, b) => a.Merge(b))
                .ToImmutableArray()
        );

    private readonly EquatableArray<RuneRange> _set;

    private RuneSet(EquatableArray<RuneRange> set)
    {
        _set = set;
    }

    public bool IsEmpty => _set.IsEmpty;

    public int Length => _set.Length;

    [Pure]
    public bool Contains(Rune rune)
    {
        if (IsEmpty) return false;

        var span = _set.AsSpan();

        var i = 0;
        var len = _set.Length;

        while (len > 1) {
            var half = len / 2;
            var mid = i + half;
            if (span[mid].Min <= rune) i = mid;
            len -= half;
        }

        return span[i].Contains(rune);
    }

    [Pure]
    public RuneSet Union(RuneSet other) => RuneSet.CreateMerging([..this, ..other]);

    [Pure]
    public RuneSet Intersect(RuneSet other)
    {
        if (this == other) return this;
        if (IsEmpty || other.IsEmpty || !DomainOverlaps(other)) return Empty;

        var ixns = ImmutableArray.CreateBuilder<RuneRange>(
            initialCapacity: Math.Min(Length, other.Length)
        );

        for (int i = 0, j = 0; i < Length && j < other.Length;) {
            var range = _set[i];
            var otherRange = other._set[j];

            if (range.Intersect(otherRange) is {} ixn) {
                ixns.Add(ixn);
            }

            if (range.Max < otherRange.Max) {
                ++i;
            }
            else {
                ++j;
            }
        }

        return new RuneSet(ixns.DrainToImmutable());
    }

    private bool DomainOverlaps(RuneSet other)
    {
        var min = _set[0].Min;
        var max = _set[^1].Max;
        var otherMin = other._set[0].Min;
        var otherMax = other._set[^1].Max;

        return min <= otherMax && otherMin <= max;
    }

    /// <summary>
    /// Creates a <see cref="RuneSet"/> containing all runes not in the current set.
    /// </summary>
    [Pure]
    public RuneSet Invert()
    {
        if (IsEmpty) return Full;

        // initial capacity is 2 because of the MinValue and MaxValue "outer" bounds, plus
        // the set's length, each range of which is inverted
        // in certain cases this allocates more memory than needed but it's okay
        var inverted = ImmutableArray.CreateBuilder<RuneRange>(initialCapacity: 2 + _set.Length);

        var min = _set[0].Min;
        if (Rune.MinValue < min) {
            inverted.Add(new RuneRange(Rune.MinValue, min.Predecessor()));
        }

        var max = _set[0].Max;
        foreach (var range in _set.AsSpan(1 ..)) {
            var invMin = max.Successor();
            var invMax = range.Min.Predecessor();
            if (invMin <= invMax) {
                inverted.Add(new RuneRange(invMin, invMax));
            }

            max = range.Max;
        }

        if (max < Rune.MaxValue) {
            inverted.Add(new RuneRange(max.Successor(), Rune.MaxValue));
        }

        return new RuneSet(inverted.DrainToImmutable());
    }

    [Pure]
    public Rune? TryGetSingleton()
    {
        if (_set is [{ IsSingleton: true }]) {
            return _set[0].Min;
        }
        else {
            return null;
        }
    }

    public override string ToString() =>
        _set.JoinToString(separator: "", prefix: "[", suffix: "]");

    public ImmutableArray<RuneRange>.Enumerator GetEnumerator() =>
        _set.GetEnumerator();
    IEnumerator<RuneRange> IEnumerable<RuneRange>.GetEnumerator() =>
        ((IEnumerable<RuneRange>)_set).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() =>
        ((IEnumerable)_set).GetEnumerator();

    public int CompareTo(RuneSet other) => _set.CompareTo(other._set);

    public static bool operator <(RuneSet left, RuneSet right) => left.CompareTo(right) < 0;
    public static bool operator >(RuneSet left, RuneSet right) => left.CompareTo(right) > 0;
    public static bool operator <=(RuneSet left, RuneSet right) => left.CompareTo(right) <= 0;
    public static bool operator >=(RuneSet left, RuneSet right) => left.CompareTo(right) >= 0;
}
