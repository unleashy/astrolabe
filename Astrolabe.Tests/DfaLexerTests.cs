using System.Text;
using Astrolabe.Core;

namespace Astrolabe.Tests;

public class DfaLexerTests
{
    [Test]
    public void MaximalMunch()
    {
        var lexer = DfaLexer.Create(
            new Rule<int>(Re.Literal("a"), 1),
            new Rule<int>(Re.Concat([Re.Repeat(Re.Literal("a")), Re.Literal("b")]), 99)
        );

        using (Assert.EnterMultipleScope()) {
            var examples = new (string, DfaToken<int>[])[] {
                ("aaab", [
                    new DfaToken.Ok<int>(99, 0 .. 4),
                ]),
                ("aaa", [
                    new DfaToken.Ok<int>(1, 0 .. 1),
                    new DfaToken.Ok<int>(1, 1 .. 2),
                    new DfaToken.Ok<int>(1, 2 .. 3),
                ]),
                ("aaba", [
                    new DfaToken.Ok<int>(99, 0 .. 3),
                    new DfaToken.Ok<int>(1, 3 .. 4),
                ]),
            };

            foreach (var (input, expectedTokens) in examples) {
                var tokens = lexer.Tokenise(input).ToArray();
                Assert.That(tokens, Is.EqualTo(expectedTokens));
            }
        }
    }

    [Test]
    public void Error()
    {
        var sut = DfaLexer.Create(new Rule<int>(Re.Literal("a"), 1));

        var tokens = sut.Tokenise("aba").ToArray();

        Assert.That(tokens, Is.EqualTo((DfaToken<int>[])[
            new DfaToken.Ok<int>(1, 0 .. 1),
            new DfaToken.NoMatch(new Rune('b'), 1 .. 2),
            new DfaToken.Ok<int>(1, 2 .. 3),
        ]));
    }

    [Test]
    public void Incomplete()
    {
        var sut = DfaLexer.Create(
            new Rule<int>(Re.Concat([Re.Literal("{a}")]), 1)
        );

        var tokens = sut.Tokenise("{a").ToArray();

        Assert.That(tokens, Is.EqualTo((DfaToken<int>[])[
            new DfaToken.NoMatch(new Rune('{'), 0 .. 1),
            new DfaToken.NoMatch(new Rune('a'), 1 .. 2),
        ]));
    }
}
