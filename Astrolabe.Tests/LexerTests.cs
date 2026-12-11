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

    private static void AssertLex(string body, Token[] tokens, ProblemList problems)
    {
        var actualProblems = new ProblemList();
        var source = new Source("*", body);
        var sut = new Lexer(source, actualProblems);

        var actualTokens = ToTokenList(sut);

        using (Assert.EnterMultipleScope()) {
            Assert.That(actualTokens, Is.EqualTo(tokens));
            Assert.That(actualProblems, Is.EqualTo(problems));
        }
    }

    private static List<Token> ToTokenList(Lexer lexer)
    {
        var tokens = new List<Token>();

        while (true) {
            var token = lexer.Next();
            tokens.Add(token);
            if (token.Kind == TokenKind.End) break;
        }

        return tokens;
    }
}
