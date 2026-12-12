using System.Text;

namespace Astrolabe.Core;

public sealed class Lexer(Source source, ProblemList problems)
{
    private readonly Cursor _cursor = new(source);

    public Token Next()
    {
        SkipWhitespace();

        if (_cursor.IsEmpty) {
            return new Token(TokenKind.End, _cursor.Locate(_cursor.NewMark()));
        }

        return _cursor.Current switch {
            (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '_' => Name(),

            '.' => Punctuation(TokenKind.Dot),
            ';' => Punctuation(TokenKind.Semicolon),
            '{' => Punctuation(TokenKind.BraceOpen),
            '}' => Punctuation(TokenKind.BraceClose),
            '(' => Punctuation(TokenKind.ParenOpen),
            ')' => Punctuation(TokenKind.ParenClose),
            '|' => Punctuation(TokenKind.Pipe),
            '!' => Punctuation(TokenKind.Bang),
            '*' => Punctuation(TokenKind.Star),
            '+' => Punctuation(TokenKind.Plus),
            '?' => Punctuation(TokenKind.Question),
            '=' => Punctuation(TokenKind.Equal, '>', TokenKind.Arrow),

            _ => Invalid(),
        };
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

    private Token Name()
    {
        var mark = _cursor.NewMark();

        _ = _cursor.MatchWhile(c => char.IsAsciiLetterOrDigit(c) || c == '_');

        var loc = _cursor.Locate(mark);
        return new Token(KeywordOrNameKind(loc), loc);
    }

    private TokenKind KeywordOrNameKind(Loc loc)
    {
        return _cursor.Text(loc) switch {
            "any"       => TokenKind.KwAny,
            "class"     => TokenKind.KwClass,
            "empty"     => TokenKind.KwEmpty,
            "internal"  => TokenKind.KwInternal,
            "lexer"     => TokenKind.KwLexer,
            "namespace" => TokenKind.KwNamespace,
            "public"    => TokenKind.KwPublic,
            "struct"    => TokenKind.KwStruct,
            "using"     => TokenKind.KwUsing,
            "var"       => TokenKind.KwVar,
            _           => TokenKind.Name,
        };
    }

    private Token Punctuation(TokenKind kind)
    {
        var mark = _cursor.NewMark();
        _ = _cursor.Next();
        return new Token(kind, _cursor.Locate(mark));
    }

    private Token Punctuation(TokenKind kind, char follow, TokenKind followKind)
    {
        var mark = _cursor.NewMark();

        _ = _cursor.Next();
        if (_cursor.Match(follow)) {
            kind = followKind;
        }

        return new Token(kind, _cursor.Locate(mark));
    }

    private Token Invalid()
    {
        var mark = _cursor.NewMark();
        var rune = _cursor.NextRune();
        return Error("invalid-char", $"unexpected character \"{Rune.Escape(rune)}\"", mark);
    }

    private Token Error(string id, string message, Cursor.Mark mark)
    {
        var loc = _cursor.Locate(mark);
        problems.Add(new Problem(id, message, loc));
        return new Token(TokenKind.Error, loc);
    }
}

internal sealed class Cursor(Source source)
{
    public readonly record struct Mark(int Index);

    private int Index { get; set; } = 0;

    public bool IsAtStart => Index == 0;
    public bool IsEmpty => Index >= source.Length;

    public char Current => source[Index];

    [MustUseReturnValue]
    public char Next()
    {
        var c = Current;
        Index += 1;
        return c;
    }

    [MustUseReturnValue]
    public Rune NextRune()
    {
        var rune = Rune.GetRuneAt(source.Body, Index);
        Index += rune.Utf16SequenceLength;
        return rune;
    }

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
        var ok = source[Index ..].StartsWith(s);
        if (ok) Index += s.Length;
        return ok;
    }

    [MustUseReturnValue]
    public bool MatchWhile(Predicate<char> predicate)
    {
        var ok = false;

        while (!IsEmpty && predicate(Current)) {
            Index += 1;
            ok = true;
        }

        return ok;
    }

    [MustUseReturnValue]
    public bool MatchWhileAny(scoped ReadOnlySpan<char> chars)
    {
        var end = source[Index ..].IndexOfAnyExcept(chars);
        if (end >= 0) {
            Index += end;
        }
        else {
            Index = source.Length;
        }

        return end != 0;
    }

    [MustUseReturnValue]
    public bool MatchUntilAny(scoped ReadOnlySpan<char> chars)
    {
        var end = source[Index ..].IndexOfAny(chars);
        if (end >= 0) {
            Index += end;
        }
        else {
            Index = source.Length;
        }

        return end != 0;
    }

    [Pure]
    public Mark NewMark() => new(Index);

    [Pure]
    public Loc Locate(Mark mark) => new(mark.Index, Index);

    [Pure]
    public ReadOnlySpan<char> Text(Loc loc) => source[loc.Start .. loc.End];
}
