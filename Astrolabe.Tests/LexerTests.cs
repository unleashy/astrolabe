using Astrolabe.Core;

namespace Astrolabe.Tests;

public class LexerTests
{
    [Test]
    public void Empty()
    {
        AssertLex("", tokens: [new Token(TokenKind.End, new Loc(0, 0))], problems: []);
    }

    [Test]
    public void Bom()
    {
        AssertLex("\uFEFF", tokens: [new Token(TokenKind.End, new Loc(1, 1))], problems: []);
    }

    [Test]
    public void Whitespace()
    {
        AssertLex(" \r\n\t", tokens: [new Token(TokenKind.End, new Loc(4, 4))], problems: []);
    }

    [Test]
    public void Comments()
    {
        AssertLex(
            "//\n// \r //foobar\r\n \n\t///// おはよう🐇 ////",
            tokens: [new Token(TokenKind.End, new Loc(38, 38))],
            problems: []
        );
    }

    [Test]
    public void InvalidChars()
    {
        AssertLex(
            "£ 🜁 🐇 \0",
            tokens: [
                new Token(TokenKind.Error, new Loc(0, 1)),
                new Token(TokenKind.Error, new Loc(2, 4)),
                new Token(TokenKind.Error, new Loc(5, 7)),
                new Token(TokenKind.Error, new Loc(8, 9)),
                new Token(TokenKind.End, new Loc(9, 9)),
            ],
            problems: [
                new Problem("invalid-char", "unexpected character \"£\"", new Loc(0, 1)),
                new Problem("invalid-char", "unexpected character \"🜁\"", new Loc(2, 4)),
                new Problem("invalid-char", "unexpected character \"🐇\"", new Loc(5, 7)),
                new Problem("invalid-char", "unexpected character \"\\0\"", new Loc(8, 9)),
            ]
        );
    }

    [Test]
    public void Punctuation()
    {
        AssertLex(
            ".;{}()|!*+?==>",
            tokens: [
                new Token(TokenKind.Dot, new Loc(0, 1)),
                new Token(TokenKind.Semicolon, new Loc(1, 2)),
                new Token(TokenKind.BraceOpen, new Loc(2, 3)),
                new Token(TokenKind.BraceClose, new Loc(3, 4)),
                new Token(TokenKind.ParenOpen, new Loc(4, 5)),
                new Token(TokenKind.ParenClose, new Loc(5, 6)),
                new Token(TokenKind.Pipe, new Loc(6, 7)),
                new Token(TokenKind.Bang, new Loc(7, 8)),
                new Token(TokenKind.Star, new Loc(8, 9)),
                new Token(TokenKind.Plus, new Loc(9, 10)),
                new Token(TokenKind.Question, new Loc(10, 11)),
                new Token(TokenKind.Equal, new Loc(11, 12)),
                new Token(TokenKind.Arrow, new Loc(12, 14)),
                new Token(TokenKind.End, new Loc(14, 14)),
            ],
            problems: []
        );
    }

    [Test]
    public void Names()
    {
        AssertLex(
            "a Bcd E1234_fghijkl _0jJCNJHZxcnQU56789werC_ anyempty var_",
            tokens: [
                new Token(TokenKind.Name, new Loc(0, 1)),
                new Token(TokenKind.Name, new Loc(2, 5)),
                new Token(TokenKind.Name, new Loc(6, 19)),
                new Token(TokenKind.Name, new Loc(20, 44)),
                new Token(TokenKind.Name, new Loc(45, 53)),
                new Token(TokenKind.Name, new Loc(54, 58)),
                new Token(TokenKind.End, new Loc(58, 58)),
            ],
            problems: []
        );
    }

    [Test]
    public void Keywords()
    {
        AssertLex(
            "any class empty internal lexer namespace public struct using var",
            tokens: [
                new Token(TokenKind.KwAny, new Loc(0, 3)),
                new Token(TokenKind.KwClass, new Loc(4, 9)),
                new Token(TokenKind.KwEmpty, new Loc(10, 15)),
                new Token(TokenKind.KwInternal, new Loc(16, 24)),
                new Token(TokenKind.KwLexer, new Loc(25, 30)),
                new Token(TokenKind.KwNamespace, new Loc(31, 40)),
                new Token(TokenKind.KwPublic, new Loc(41, 47)),
                new Token(TokenKind.KwStruct, new Loc(48, 54)),
                new Token(TokenKind.KwUsing, new Loc(55, 60)),
                new Token(TokenKind.KwVar, new Loc(61, 64)),
                new Token(TokenKind.End, new Loc(64, 64)),
            ],
            problems: []
        );
    }

    [Test]
    public void Strings()
    {
        AssertLex(
            """
            ""
            "  "
            " abcd 1234 '+_%$&@! "
            "§¤£«愛してる🐇"
            """,
            tokens: [
                new Token(TokenKind.StringLiteral, new Loc(0, 2)),
                new Token(TokenKind.StringLiteral, new Loc(3, 7)),
                new Token(TokenKind.StringLiteral, new Loc(8, 30)),
                new Token(TokenKind.StringLiteral, new Loc(31, 43)),
                new Token(TokenKind.End, new Loc(43, 43)),
            ],
            problems: []
        );
    }

    [Test]
    public void StringEscapes()
    {
        AssertLex(
            """
            "\'\"\\\0\a\b\e\f\n\r\t\v\u1234\x00E7\g\ç"
            """,
            tokens: [
                new Token(TokenKind.StringLiteral, new Loc(0, 42), TokenProps.HasEscapes),
                new Token(TokenKind.End, new Loc(42, 42)),
            ],
            problems: []
        );
    }

    [Test]
    public void StringErrors()
    {
        AssertLex(
            """
            "unterminated with newline
            "unterminated with newline escaped\
            "unterminated \escaped
            "unterminated at eof
            """,
            tokens: [
                new Token(TokenKind.StringLiteral, new Loc(0, 26), TokenProps.Unterminated),
                new Token(TokenKind.StringLiteral, new Loc(27, 62), TokenProps.Unterminated),
                new Token(TokenKind.StringLiteral, new Loc(63, 85), TokenProps.Unterminated | TokenProps.HasEscapes),
                new Token(TokenKind.StringLiteral, new Loc(86, 106), TokenProps.Unterminated),
                new Token(TokenKind.End, new Loc(106, 106)),
            ],
            problems: [
                new Problem("unterminated-string", "unterminated string literal", new Loc(0, 26)),
                new Problem("unterminated-string", "unterminated string literal", new Loc(27, 62)),
                new Problem("unterminated-string", "unterminated string literal", new Loc(63, 85)),
                new Problem("unterminated-string", "unterminated string literal", new Loc(86, 106)),
            ]
        );
    }

    [Test]
    public void RawStrings()
    {
        AssertLex(
            """
            ``
            `  `
            `§¤£«愛してる🐇`
            `foo"bar'\`
            `new
            lines`
            """,
            tokens: [
                new Token(TokenKind.StringLiteral, new Loc(0, 2)),
                new Token(TokenKind.StringLiteral, new Loc(3, 7)),
                new Token(TokenKind.StringLiteral, new Loc(8, 20)),
                new Token(TokenKind.StringLiteral, new Loc(21, 32)),
                new Token(TokenKind.StringLiteral, new Loc(33, 44)),
                new Token(TokenKind.End, new Loc(44, 44)),
            ],
            problems: []
        );
    }

    [Test]
    public void RawStringErrors()
    {
        AssertLex(
            """
            `unterminated
            string
            """,
            tokens: [
                new Token(TokenKind.StringLiteral, new Loc(0, 20), TokenProps.Unterminated),
                new Token(TokenKind.End, new Loc(20, 20)),
            ],
            problems: [
                new Problem("unterminated-string", "unterminated raw string literal", new Loc(0, 20)),
            ]
        );
    }

    [Test]
    public void CharClasses()
    {
        AssertLex(
            @"[] [abcd] [A-BC-D] [[\]]",
            tokens: [
                new Token(TokenKind.CharClass, new Loc(0, 2)),
                new Token(TokenKind.CharClass, new Loc(3, 9)),
                new Token(TokenKind.CharClass, new Loc(10, 18)),
                new Token(TokenKind.CharClass, new Loc(19, 24), TokenProps.HasEscapes),
                new Token(TokenKind.End, new Loc(24, 24)),
            ],
            problems: []
        );
    }

    [Test]
    public void CharClassErrors()
    {
        AssertLex(
            """
            [unterminated
            [\unterminated with escapes
            [unterminated at eof
            """,
            tokens: [
                new Token(TokenKind.CharClass, new Loc(0, 13), TokenProps.Unterminated),
                new Token(TokenKind.CharClass, new Loc(14, 41), TokenProps.Unterminated | TokenProps.HasEscapes),
                new Token(TokenKind.CharClass, new Loc(42, 62), TokenProps.Unterminated),
                new Token(TokenKind.End, new Loc(62, 62)),
            ],
            problems: [
                new Problem("unterminated-char-class", "unterminated character class", new Loc(0, 13)),
                new Problem("unterminated-char-class", "unterminated character class", new Loc(14, 41)),
                new Problem("unterminated-char-class", "unterminated character class", new Loc(42, 62)),
            ]
        );
    }

    [Test]
    public void CSharpType()
    {
        var problems = new ProblemList();
        var source = new Source("*", "(System.Immutable.ImmutableArray<(Func<float, float>, float[,])>)");
        var sut = new Lexer(source, problems);

        var open = sut.Next();
        var token = sut.NextCSharpType();
        var close = sut.Next();

        using (Assert.EnterMultipleScope()) {
            Assert.That(open, Is.EqualTo(new Token(TokenKind.ParenOpen, new Loc(0, 1))));
            Assert.That(token, Is.EqualTo(new Token(TokenKind.CSharp, new Loc(1, 64))));
            Assert.That(close, Is.EqualTo(new Token(TokenKind.ParenClose, new Loc(64, 65))));
            Assert.That(problems, Is.Empty);
        }
    }

    [Test]
    public void CSharpBlock()
    {
        var problems = new ProblemList();
        var source = new Source(
            "*",
            """"
            {
                foreach (var foo in bar) {
                    foo.Bar("}{");
                }
                /* { */
                var evil =
                    """
                    mw{ahaha}ha // }
                    """;
            }
            """"
        );
        var sut = new Lexer(source, problems);

        var open = sut.Next();
        var token = sut.NextCSharpBlock();
        var close = sut.Next();

        using (Assert.EnterMultipleScope()) {
            Assert.That(open, Is.EqualTo(new Token(TokenKind.BraceOpen, new Loc(0, 1))));
            Assert.That(token, Is.EqualTo(new Token(TokenKind.CSharp, new Loc(1, 139))));
            Assert.That(close, Is.EqualTo(new Token(TokenKind.BraceClose, new Loc(139, 140))));
            Assert.That(problems, Is.Empty);
        }
    }

    [Test]
    public void CSharpExpr()
    {
        var problems = new ProblemList();
        var source = new Source(
            "*",
            """"
            Foobar<int[,,]>(() => {
                foreach (var foo in bar) {
                    foo.Bar("}{");
                }
                /* { */
                var evil =
                    """
                    mw{ahaha}ha // }
                    """;
            }, 1234);
            """"
        );
        var sut = new Lexer(source, problems);

        var token = sut.NextCSharpExpr();
        var semi = sut.Next();

        using (Assert.EnterMultipleScope()) {
            Assert.That(token, Is.EqualTo(new Token(TokenKind.CSharp, new Loc(0, 169))));
            Assert.That(semi, Is.EqualTo(new Token(TokenKind.Semicolon, new Loc(169, 170))));
            Assert.That(problems, Is.Empty);
        }
    }

    private static void AssertLex(string body, Token[] tokens, ProblemList problems)
    {
        var actualProblems = new ProblemList();
        var source = new Source("*", body);
        var sut = new Lexer(source, actualProblems);

        var actualTokens = EnumerateTokens(sut).ToArray();

        using (Assert.EnterMultipleScope()) {
            Assert.That(actualTokens, Is.EqualTo(tokens));
            Assert.That(actualProblems, Is.EqualTo(problems));
        }
    }

    private static IEnumerable<Token> EnumerateTokens(Lexer lexer)
    {
        while (true) {
            var token = lexer.Next();
            yield return token;
            if (token.Kind == TokenKind.End) break;
        }
    }
}
