using Astrolabe.Core;

namespace Astrolabe.Tests;

public class AstPrinterTests
{
    [Test]
    public void Test()
    {
        var loc = new Loc(0, 0);
        var sut = new Root {
            Usings = [
                new UsingDirective { QualifiedNameLoc = loc, Loc = loc },
                new UsingDirective { QualifiedNameLoc = loc, Loc = loc },
                new UsingDirective { QualifiedNameLoc = loc, Loc = loc },
            ],
            Declarations = [
                new Declaration {
                    Accessibility = Accessibility.Public,
                    Name = new Name { Value = "foobar", Loc = loc },
                    TypeLoc = loc,
                    Members = [
                        new Member.Definition {
                            Name = new Name { Value = "bunny", Loc = loc },
                            Expr = new Expr.Any { Loc = loc },
                            Loc = loc,
                        },
                        new Member.Rule {
                            Expr = new Expr.OneOf {
                                Exprs = [
                                    new Expr.NameRef { Value = "bunny", Loc = loc },
                                    new Expr.LiteralString {
                                        Content = "foobar",
                                        ContentLoc = loc,
                                        Loc = loc,
                                    },
                                ],
                                Loc = loc,
                            },
                            Action = new RuleAction {
                                IsExpression = false,
                                ActionLoc = loc,
                                Loc = loc,
                            },
                            Loc = loc,
                        },
                    ],
                    Loc = loc,
                },
            ],
            Loc = loc,
        };

        Snapshot.Matches(sut.ToDebugString());
    }
}
