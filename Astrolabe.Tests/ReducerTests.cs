using System.Collections.Immutable;
using Astrolabe.Core;

namespace Astrolabe.Tests;

public class ReducerTests
{
    private static Loc _loc = new(0, 0);

    private static (Reducer<ImmutableDictionary<string, Re>>, ProblemList) Setup(
        IEnumerable<(string, Re)>? names = null
    )
    {
        var problems = new ProblemList();
        var env = (names ?? [])
            .Select(p => KeyValuePair.Create(p.Item1, p.Item2))
            .ToImmutableDictionary();
        return (new(env, problems), problems);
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
            new Expr.Missing { Loc = _loc }
        ));
    }

    [Test]
    public void Empty()
    {
        Snapshot.Matches(Reduce(
            new Expr.Empty { Loc = _loc }
        ));
    }

    [Test]
    public void Any()
    {
        Snapshot.Matches(Reduce(
            new Expr.Any { Loc = _loc }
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
                ContentLoc = _loc,
                Loc = _loc,
            }
        ));
    }

    [Test]
    public void LiteralString()
    {
        Snapshot.Matches(Reduce(
            new Expr.LiteralString {
                Content = "bunny 🐇",
                ContentLoc = _loc,
                Loc = _loc,
            }
        ));
    }

    [Test]
    public void NameRef()
    {
        Snapshot.Matches(Reduce(
            new Expr.NameRef {
                Value = "bunny",
                Loc = _loc,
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
                Loc = _loc,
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
                    ContentLoc = _loc,
                    Loc = _loc,
                },
                Loc = _loc,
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
                    ContentLoc = _loc,
                    Loc = _loc,
                },
                Loc = _loc,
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
                    ContentLoc = _loc,
                    Loc = _loc,
                },
                Quantifier = Quantifier.ZeroOrMore,
                Loc = _loc,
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
                    ContentLoc = _loc,
                    Loc = _loc,
                },
                Quantifier = Quantifier.OneOrMore,
                Loc = _loc,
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
                    ContentLoc = _loc,
                    Loc = _loc,
                },
                Quantifier = Quantifier.ZeroOrOne,
                Loc = _loc,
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
                        ContentLoc = _loc,
                        Loc = _loc,
                    },
                    new Expr.CharClass {
                        Ranges = [RuneRange.Create('a', 'z')],
                        ContentLoc = _loc,
                        Loc = _loc,
                    },
                    new Expr.LiteralString {
                        Content = "abc",
                        ContentLoc = _loc,
                        Loc = _loc,
                    },
                ],
                Loc = _loc,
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
                        ContentLoc = _loc,
                        Loc = _loc,
                    },
                    new Expr.CharClass {
                        Ranges = [RuneRange.Create('a', 'z')],
                        ContentLoc = _loc,
                        Loc = _loc,
                    },
                    new Expr.LiteralString {
                        Content = "abc",
                        ContentLoc = _loc,
                        Loc = _loc,
                    },
                ],
                Loc = _loc,
            }
        ));
    }
}
