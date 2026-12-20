namespace Astrolabe.Core;

/// <summary>
/// An immutable, ordered set of disjoint <see cref="RuneRange">RuneRanges</see>.
/// </summary>
public readonly record struct RuneSet : IEnumerable<RuneRange>, IComparable<RuneSet>
{
    public static readonly RuneSet Empty = new([]);
    public static readonly RuneSet Full = new([new RuneRange(Rune.MinValue, Rune.MaxValue)]);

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
            if (l.Overlaps(r)) {
                throw new ArgumentException(
                    message: $"Ranges are not disjoint: {l} and {r} overlap",
                    paramName: nameof(ranges)
                );
            }
        }

        return new RuneSet(set);
    }

    /// <summary>
    /// Creates a <see cref="RuneSet"/> by merging all overlapping ranges. Empty ranges are dropped.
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

    public Rune? TryGetSingleton()
    {
        if (_set is [{ IsSingleton: true } _]) {
            return _set[0].Min;
        }
        else {
            return null;
        }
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
