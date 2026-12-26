using System.Runtime.CompilerServices;

namespace Astrolabe.Core;

public static class DfaToken
{
    public readonly record struct Ok<T>(T Value, Range Range);
    public readonly record struct NoMatch(Rune Rune, Range Range);
}

[Union]
public readonly record struct DfaToken<T> : IUnion
{
    private readonly int _unmatchedChar;
    private readonly T _value;

    public Range Range { get; init; }

    public DfaToken(in DfaToken.Ok<T> value)
    {
        _unmatchedChar = -1;
        _value = value.Value;
        Range = value.Range;
    }

    public DfaToken(in DfaToken.NoMatch noMatch)
    {
        _unmatchedChar = noMatch.Rune.Value;
        _value = default!;
        Range = noMatch.Range;
    }

    public object Value =>
        _unmatchedChar == -1
            ? new DfaToken.Ok<T>(_value, Range)
            : new DfaToken.NoMatch((Rune) _unmatchedChar, Range);

    public const bool HasValue = true;

    public bool TryGetValue(out DfaToken.Ok<T> value)
    {
        value = new DfaToken.Ok<T>(_value, Range);
        return _unmatchedChar == -1;
    }

    public bool TryGetValue(out DfaToken.NoMatch noMatch)
    {
        if (_unmatchedChar != -1) {
            noMatch = new DfaToken.NoMatch((Rune) _unmatchedChar, Range);
            return true;
        }
        else {
            noMatch = default;
            return false;
        }
    }
}
