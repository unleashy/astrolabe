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
