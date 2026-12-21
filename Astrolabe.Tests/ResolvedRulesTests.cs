using Astrolabe.Core;

namespace Astrolabe.Tests;

public class ResolvedRulesTests
{
    private static readonly Loc Loc = new(0, 0);

    [Test]
    public void Empty()
    {
        var problems = new ProblemList();
        var sut = ResolvedRule.FromMembers([], problems);
        Assert.That(sut, Is.Empty);
    }

    [Test]
    public void SingleRule()
    {
        var problems = new ProblemList();
        var action = new RuleAction { ActionCode = "1", IsExpression = true, Loc = Loc };

        var sut = ResolvedRule.FromMembers(
            [
                new Member.Rule {
                    Expr = new Expr.Any { Loc = Loc },
                    Action = action,
                    Loc = Loc,
                },
            ],
            problems
        );

        Assert.That(sut, Is.EqualTo([
            new ResolvedRule(Re.Set(RuneSet.Full), action),
        ]));
    }

    [Test]
    public void RuleAndDef()
    {
        var problems = new ProblemList();
        var action = new RuleAction { ActionCode = "return 0;", IsExpression = false, Loc = Loc };

        var sut = ResolvedRule.FromMembers(
            [
                new Member.Definition {
                    Name = new Name { Value = "bunny", Loc = Loc },
                    Expr = new Expr.Any { Loc = Loc },
                    Loc = Loc,
                },
                new Member.Rule {
                    Expr = new Expr.NameRef { Value = "bunny", Loc = Loc },
                    Action = action,
                    Loc = Loc,
                },
            ],
            problems
        );

        Assert.That(sut, Is.EqualTo([
            new ResolvedRule(Re.Set(RuneSet.Full), action),
        ]));
    }

    [Test]
    public void UndefinedName()
    {
        var problems = new ProblemList();
        var action = new RuleAction { ActionCode = "'a'", IsExpression = true, Loc = Loc };

        var sut = ResolvedRule.FromMembers(
            [
                new Member.Rule {
                    Expr = new Expr.NameRef { Value = "bunny", Loc = Loc },
                    Action = action,
                    Loc = Loc,
                },
                new Member.Definition {
                    Name = new Name { Value = "bunny", Loc = Loc },
                    Expr = new Expr.Any { Loc = Loc },
                    Loc = Loc,
                },
            ],
            problems
        );

        using (Assert.EnterMultipleScope()) {
            Assert.That(sut, Is.EqualTo([
                new ResolvedRule(Re.Zero, action),
            ]));

            Assert.That(problems, Is.EqualTo([
                new Problem("undefined-name", "cannot find a definition for 'bunny'", Loc),
            ]));
        }
    }

    [Test]
    public void DuplicatedDef()
    {
        var problems = new ProblemList();
        var action = new RuleAction { ActionCode = "'a'", IsExpression = true, Loc = Loc };

        var sut = ResolvedRule.FromMembers(
            [
                new Member.Definition {
                    Name = new Name { Value = "bunny", Loc = Loc },
                    Expr = new Expr.Any { Loc = Loc },
                    Loc = Loc,
                },
                new Member.Definition {
                    Name = new Name { Value = "bunny", Loc = new Loc(1, 1) },
                    Expr = new Expr.Any { Loc = Loc },
                    Loc = Loc,
                },
                new Member.Rule {
                    Expr = new Expr.NameRef { Value = "bunny", Loc = Loc },
                    Action = action,
                    Loc = Loc,
                }
            ],
            problems
        );

        using (Assert.EnterMultipleScope()) {
            Assert.That(sut, Is.EqualTo([
                new ResolvedRule(Re.Set(RuneSet.Full), action),
            ]));

            Assert.That(problems, Is.EqualTo([
                new Problem(
                    "duplicate-def",
                    "unexpected duplicate definition for 'bunny'",
                    new Loc(1, 1)
                ),
            ]));
        }
    }

    [Test]
    public void EmptyRule()
    {
        var problems = new ProblemList();
        var action = new RuleAction { ActionCode = "'a'", IsExpression = true, Loc = Loc };

        var sut = ResolvedRule.FromMembers(
            [
                new Member.Rule {
                    Expr = new Expr.Empty { Loc = Loc },
                    Action = action,
                    Loc = Loc,
                },
            ],
            problems
        );

        using (Assert.EnterMultipleScope()) {
            Assert.That(sut, Is.EqualTo([
                new ResolvedRule(Re.Empty, action),
            ]));

            Assert.That(problems, Is.EqualTo([
                new Problem(
                    "empty-rule",
                    "unexpected rule that may match the empty string; a rule that " +
                        "may be empty will always match and get the lexer stuck",
                    Loc
                ),
            ]));
        }
    }
}
