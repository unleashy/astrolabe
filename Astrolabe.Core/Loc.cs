namespace Astrolabe.Core;

public readonly record struct Loc(int Start, int End)
{
    [Pure]
    public static Loc Join(Loc a, Loc b) => new(Math.Min(a.Start, b.Start), Math.Max(a.End, b.End));

    public override string ToString() => $"{Start}..{End}";
}
