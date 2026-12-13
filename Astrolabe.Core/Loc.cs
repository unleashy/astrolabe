namespace Astrolabe.Core;

public readonly record struct Loc(int Start, int End)
{
    public override string ToString() => $"{Start}..{End}";
}
