namespace Astrolabe.Core;

public sealed class Lexer(Source source, ProblemList problems)
{
    private readonly Cursor _cursor = new(source);

    public Token Next()
    {
        SkipWhitespace();

        if (_cursor.IsEmpty) {
            var mark = _cursor.NewMark();
            return new Token(TokenKind.End, _cursor.Locate(mark));
        }

        throw new NotImplementedException();
    }

    private void SkipWhitespace()
    {
        if (_cursor.IsAtStart) {
            _ = _cursor.Match('\uFEFF');
        }

        while (true) {
            _ = _cursor.MatchWhileAny(" \t\r\n");

            if (_cursor.Match("//")) {
                _ = _cursor.MatchUntilAny("\r\n");
            }
            else {
                break;
            }
        }
    }
}

internal sealed class Cursor(Source source)
{
    public readonly record struct Mark(int Index);

    private int Index { get; set; } = 0;

    public bool IsAtStart => Index == 0;
    public bool IsEmpty => Index >= source.Body.Length;

    public char Current => source.Body[Index];

    [MustUseReturnValue]
    public bool Match(char c)
    {
        var ok = !IsEmpty && Current == c;
        if (ok) Index += 1;
        return ok;
    }

    [MustUseReturnValue]
    public bool Match(scoped ReadOnlySpan<char> s)
    {
        var ok = source.Body.AsSpan(Index ..).StartsWith(s);
        if (ok) Index += s.Length;
        return ok;
    }

    [MustUseReturnValue]
    public bool MatchWhileAny(scoped ReadOnlySpan<char> chars)
    {
        var end = source.Body.AsSpan(Index ..).IndexOfAnyExcept(chars);
        if (end >= 0) {
            Index += end;
        }
        else {
            Index = source.Body.Length;
        }

        return end != 0;
    }

    [MustUseReturnValue]
    public bool MatchUntilAny(scoped ReadOnlySpan<char> chars)
    {
        var end = source.Body.AsSpan(Index ..).IndexOfAnyExcept(chars);
        if (end >= 0) {
            Index += end;
        }
        else {
            Index = source.Body.Length;
        }

        return end != 0;
    }

    [Pure]
    public Mark NewMark() => new(Index);

    [Pure]
    public Loc Locate(Mark mark) => new(mark.Index, Index);
}
