namespace Astrolabe.Core;

public sealed class Lexer(Source source, ProblemList problems)
{
    private readonly Cursor _cursor = new(source);

    public Token Next()
    {
        if (_cursor.IsAtStart) {
            _ = _cursor.Match('\uFEFF');
        }

        if (_cursor.IsEmpty) {
            var mark = _cursor.NewMark();
            return new Token(TokenKind.End, _cursor.Locate(mark));
        }

        return default;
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

    [Pure]
    public Mark NewMark() => new(Index);

    [Pure]
    public Loc Locate(Mark mark) => new(mark.Index, Index);
}
