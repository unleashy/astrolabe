namespace Astrolabe.Core;

public readonly record struct RuneClass(ImmutableSortedSet<RuneSet> Sets) : IEnumerable<RuneSet>
{
    public static readonly RuneClass Full = new([RuneSet.Full]);

    [Pure]
    public static RuneClass MeetAll(IEnumerable<RuneClass> classes)
    {
        return classes.DefaultIfEmpty(RuneClass.Full).Aggregate((a, b) => a.Meet(b));
    }

    public int Count => Sets.Count;

    [Pure]
    public RuneClass Meet(RuneClass other)
    {
        var result = Sets
            .SelectMany(vectorSet =>
                other.Sets.Choose(it => (it.Intersect(vectorSet) is {} ixn && !ixn.IsEmpty, ixn))
            )
            .ToImmutableSortedSet();

        return new RuneClass(result);
    }

    public bool Equals(RuneClass other) => Sets.SetEquals(other.Sets);

    public override int GetHashCode()
    {
        var h = new HashCode();

        foreach (var item in Sets) {
            h.Add(item);
        }

        return h.ToHashCode();
    }

    public override string ToString() => Sets.JoinToString(", ", prefix: "{", suffix: "}");

    public ImmutableSortedSet<RuneSet>.Enumerator GetEnumerator() => Sets.GetEnumerator();
    IEnumerator<RuneSet> IEnumerable<RuneSet>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
