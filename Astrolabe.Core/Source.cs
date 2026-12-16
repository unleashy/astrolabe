namespace Astrolabe.Core;

public sealed record Source(string Name, string Body)
{
    public char this[int index] => Body[index];
    public char this[Index index] => Body[index];
    public ReadOnlySpan<char> this[Range range] => Body.AsSpan(range);

    public int Length => Body.Length;

    public override string ToString() => $"Source({Name.Escape()}, {Body.Escape()})";
}
