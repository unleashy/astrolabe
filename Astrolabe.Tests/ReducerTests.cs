using Astrolabe.Core;

namespace Astrolabe.Tests;

public class ReducerTests
{
    private static readonly Loc Loc = new(0, 0);

    private static (Reducer, ProblemList) Setup(IEnumerable<(string, Re)>? names = null)
    {
        var problems = new ProblemList();
        var definitions = new Definitions(
            (names ?? []).Select(p => KeyValuePair.Create(p.Item1, p.Item2)).ToDictionary(),
            problems
        );

        return (new Reducer(definitions), problems);
    }

    private static string Reduce(Expr expr, IEnumerable<(string, Re)>? names = null)
    {
        var (sut, problems) = Setup(names);
        var re = sut.Reduce(expr);
        return re + "\n---\n" + string.Join('\n', problems);
    }

    [Test]
    public void Missing()
    {
        Snapshot.Matches(Reduce(
            new Expr.Missing { Loc = Loc }
        ));
    }

    [Test]
    public void Empty()
    {
        Snapshot.Matches(Reduce(
            new Expr.Empty { Loc = Loc }
        ));
    }

    [Test]
    public void Any()
    {
        Snapshot.Matches(Reduce(
            new Expr.Any { Loc = Loc }
        ));
    }

    [Test]
    public void CharClass()
    {
        Snapshot.Matches(Reduce(
            new Expr.CharClass {
                Ranges = [
                    RuneRange.Create('a', 'z'),
                    RuneRange.Create('0', '9'),
                    RuneRange.Create('_'),
                ],
                ContentLoc = Loc,
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void LiteralString()
    {
        Snapshot.Matches(Reduce(
            new Expr.LiteralString {
                Content = "bunny 🐇",
                ContentLoc = Loc,
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void NameRef()
    {
        Snapshot.Matches(Reduce(
            new Expr.NameRef {
                Value = "bunny",
                Loc = Loc,
            },
            names: [
                ("bunny", Re.Literal("🐇")),
            ]
        ));
    }

    [Test]
    public void NameRefUndefined()
    {
        Snapshot.Matches(Reduce(
            new Expr.NameRef {
                Value = "bxnny",
                Loc = Loc,
            },
            names: [
                ("bunny", Re.Literal("🐇")),
            ]
        ));
    }

    [Test]
    public void Group()
    {
        Snapshot.Matches(Reduce(
            new Expr.Group {
                Expr = new Expr.LiteralString {
                    Content = "x",
                    ContentLoc = Loc,
                    Loc = Loc,
                },
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void Except()
    {
        Snapshot.Matches(Reduce(
            new Expr.Except {
                Expr = new Expr.LiteralString {
                    Content = "abc",
                    ContentLoc = Loc,
                    Loc = Loc,
                },
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void ZeroOrMore()
    {
        Snapshot.Matches(Reduce(
            new Expr.Quantified {
                Expr = new Expr.LiteralString {
                    Content = "abc",
                    ContentLoc = Loc,
                    Loc = Loc,
                },
                Quantifier = Quantifier.ZeroOrMore,
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void OneOrMore()
    {
        Snapshot.Matches(Reduce(
            new Expr.Quantified {
                Expr = new Expr.LiteralString {
                    Content = "abc",
                    ContentLoc = Loc,
                    Loc = Loc,
                },
                Quantifier = Quantifier.OneOrMore,
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void ZeroOrOne()
    {
        Snapshot.Matches(Reduce(
            new Expr.Quantified {
                Expr = new Expr.LiteralString {
                    Content = "abc",
                    ContentLoc = Loc,
                    Loc = Loc,
                },
                Quantifier = Quantifier.ZeroOrOne,
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void Concat()
    {
        Snapshot.Matches(Reduce(
            new Expr.Concat {
                Exprs = [
                    new Expr.LiteralString {
                        Content = "xyz",
                        ContentLoc = Loc,
                        Loc = Loc,
                    },
                    new Expr.CharClass {
                        Ranges = [RuneRange.Create('a', 'z')],
                        ContentLoc = Loc,
                        Loc = Loc,
                    },
                    new Expr.LiteralString {
                        Content = "abc",
                        ContentLoc = Loc,
                        Loc = Loc,
                    },
                ],
                Loc = Loc,
            }
        ));
    }

    [Test]
    public void OneOf()
    {
        Snapshot.Matches(Reduce(
            new Expr.OneOf {
                Exprs = [
                    new Expr.LiteralString {
                        Content = "xyz",
                        ContentLoc = Loc,
                        Loc = Loc,
                    },
                    new Expr.CharClass {
                        Ranges = [RuneRange.Create('a', 'z')],
                        ContentLoc = Loc,
                        Loc = Loc,
                    },
                    new Expr.LiteralString {
                        Content = "abc",
                        ContentLoc = Loc,
                        Loc = Loc,
                    },
                ],
                Loc = Loc,
            }
        ));
    }
}
