using System.Diagnostics;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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
            var c when IsNameStart(c) => Name(),
            '"' => StringLiteral(),
            '`' => RawStringLiteral(),
            '[' => CharClass(),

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

    public Token? NextCSharpType()
    {
        var depth = 1;
        var mark = _cursor.NewMark();

        foreach (var token in SyntaxFactory.ParseTokens(source.Body[mark.Index ..])) {
            if (token.IsKind(SyntaxKind.OpenParenToken)) {
                ++depth;
            }
            else if (token.IsKind(SyntaxKind.CloseParenToken) && --depth <= 0) {
                var loc = new Loc(mark.Index, mark.Index + token.SpanStart);
                _cursor.AdvanceTo(loc.End);
                return new Token(TokenKind.CSharp, loc);
            }
        }

        return null;
    }

    public Token? NextCSharpBlock()
    {
        var depth = 1;
        var mark = _cursor.NewMark();

        foreach (var token in SyntaxFactory.ParseTokens(source.Body[mark.Index ..])) {
            if (token.IsKind(SyntaxKind.OpenBraceToken)) {
                ++depth;
            }
            else if (token.IsKind(SyntaxKind.CloseBraceToken) && --depth <= 0) {
                var loc = new Loc(mark.Index, mark.Index + token.SpanStart);
                _cursor.AdvanceTo(loc.End);
                return new Token(TokenKind.CSharp, loc);
            }
        }

        return null;
    }

    public Token? NextCSharpExpr()
    {
        var depth = 0;
        var mark = _cursor.NewMark();

        foreach (var token in SyntaxFactory.ParseTokens(source.Body[mark.Index ..])) {
            if (token.IsKind(SyntaxKind.OpenBraceToken)) {
                ++depth;
            }
            else if (token.IsKind(SyntaxKind.CloseBraceToken)) {
                --depth;
            }
            else if (token.IsKind(SyntaxKind.SemicolonToken) && depth <= 0) {
                var loc = new Loc(mark.Index, mark.Index + token.SpanStart);
                _cursor.AdvanceTo(loc.End);
                return new Token(TokenKind.CSharp, loc);
            }
        }

        return null;
    }

    private void SkipWhitespace()
    {
        if (_cursor.IsAtStart) {
            _ = _cursor.Match('\uFEFF');
        }

        while (true) {
            _cursor.MatchWhileAny(" \t\r\n");

            if (_cursor.Match("//")) {
                _cursor.MatchUntilAny("\r\n");
            }
            else {
                break;
            }
        }
    }

    private Token Name()
    {
        var mark = _cursor.NewMark();

        _cursor.MatchWhile(IsNameContinue);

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

    private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';
    private static bool IsNameContinue(char c) => char.IsAsciiLetterOrDigit(c) || c == '_';

    private Token StringLiteral()
    {
        var mark = _cursor.NewMark();
        var props = TokenProps.None;

        var open = _cursor.Next();
        Debug.Assert(open == '"');

        while (true) {
            _cursor.MatchUntilAny("\"\\\r\n");

            if (_cursor.Match('"')) {
                break;
            }
            else if (_cursor.Match('\\') && !_cursor.HasAny("\r\n")) {
                props |= TokenProps.HasEscapes;
                if (!_cursor.IsEmpty) _ = _cursor.Next();
            }
            else {
                props |= TokenProps.Unterminated;
                problems.Add(
                    new Problem(
                        "unterminated-string",
                        "unterminated string literal",
                        _cursor.Locate(mark)
                    )
                );

                break;
            }
        }

        return new Token(TokenKind.StringLiteral, _cursor.Locate(mark), props);
    }

    private Token RawStringLiteral()
    {
        var mark = _cursor.NewMark();
        var props = TokenProps.None;

        var open = _cursor.Next();
        Debug.Assert(open == '`');

        if (_cursor.MatchUntil('`')) {
            var close = _cursor.Next();
            Debug.Assert(close == '`');
        }
        else {
            props |= TokenProps.Unterminated;
            problems.Add(
                new Problem(
                    "unterminated-string",
                    "unterminated raw string literal",
                    _cursor.Locate(mark)
                )
            );
        }

        return new Token(TokenKind.StringLiteral, _cursor.Locate(mark), props);
    }

    private Token CharClass()
    {
        var mark = _cursor.NewMark();
        var props = TokenProps.None;

        var open = _cursor.Next();
        Debug.Assert(open == '[');

        while (true) {
            _cursor.MatchUntilAny("]\\\r\n");

            if (_cursor.Match(']')) {
                break;
            }
            else if (_cursor.Match('\\') && !_cursor.HasAny("\r\n")) {
                props |= TokenProps.HasEscapes;
                if (!_cursor.IsEmpty) _ = _cursor.Next();
            }
            else {
                props |= TokenProps.Unterminated;
                problems.Add(
                    new Problem(
                        "unterminated-char-class",
                        "unterminated character class",
                        _cursor.Locate(mark)
                    )
                );

                break;
            }
        }

        return new Token(TokenKind.CharClass, _cursor.Locate(mark), props);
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

    private sealed class Cursor(Source source)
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

        [Pure]
        public bool HasAny(scoped ReadOnlySpan<char> chars)
        {
            return !IsEmpty && chars.Contains(source[Index]);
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

        public void MatchWhile(Predicate<char> predicate)
        {
            while (!IsEmpty && predicate(Current)) {
                Index += 1;
            }
        }

        public void MatchWhileAny(scoped ReadOnlySpan<char> chars)
        {
            var end = source[Index ..].IndexOfAnyExcept(chars);
            if (end >= 0) {
                Index += end;
            }
            else {
                Index = source.Length;
            }
        }

        [MustUseReturnValue]
        public bool MatchUntil(char c)
        {
            var end = source[Index ..].IndexOf(c);
            if (end >= 0) {
                Index += end;
            }
            else {
                Index = source.Length;
            }

            return end != -1;
        }

        public void MatchUntilAny(scoped ReadOnlySpan<char> chars)
        {
            var end = source[Index ..].IndexOfAny(chars);
            if (end >= 0) {
                Index += end;
            }
            else {
                Index = source.Length;
            }
        }

        [Pure]
        public Mark NewMark() => new(Index);

        [Pure]
        public Loc Locate(Mark mark) => new(mark.Index, Index);

        [Pure]
        public ReadOnlySpan<char> Text(Loc loc) => source[loc.Start .. loc.End];

        public void AdvanceTo(int index)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(index, Index);
            Index = index;
        }
    }
}
