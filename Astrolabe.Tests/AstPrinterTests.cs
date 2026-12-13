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
                    Name = new Name { Id = 0, Loc = loc },
                    TypeLoc = loc,
                    Members = [
                        new Member.Definition {
                            Name = new Name { Id = 1, Loc = loc },
                            Expr = new Expr.Any { Loc = loc },
                            Loc = loc,
                        },
                        new Member.Rule {
                            Expr = new Expr.OneOf {
                                Exprs = [
                                    new Expr.NameRef { Id = 1, Loc = loc },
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

        const string expected =
            """
            @ Root (location: 0..0)
            ├── Declarations: (count: 1)
            │   └── @ Declaration (location: 0..0)
            │       ├── Accessibility: Public
            │       ├── Kind: ∅
            │       ├── Members: (count: 2)
            │       │   ├── @ Definition (location: 0..0)
            │       │   │   ├── Expr:
            │       │   │   │   @ Any (location: 0..0)
            │       │   │   └── Name:
            │       │   │       @ Name (location: 0..0)
            │       │   │       └── Id: 1
            │       │   └── @ Rule (location: 0..0)
            │       │       ├── Action:
            │       │       │   @ RuleAction (location: 0..0)
            │       │       │   ├── ActionLoc: 0..0
            │       │       │   └── IsExpression: False
            │       │       └── Expr:
            │       │           @ OneOf (location: 0..0)
            │       │           └── Exprs: (count: 2)
            │       │               ├── @ NameRef (location: 0..0)
            │       │               │   └── Id: 1
            │       │               └── @ LiteralString (location: 0..0)
            │       │                   ├── Content: "foobar"
            │       │                   └── ContentLoc: 0..0
            │       ├── Name:
            │       │   @ Name (location: 0..0)
            │       │   └── Id: 0
            │       └── TypeLoc: 0..0
            ├── Namespace: ∅
            └── Usings: (count: 3)
                ├── @ UsingDirective (location: 0..0)
                │   └── QualifiedNameLoc: 0..0
                ├── @ UsingDirective (location: 0..0)
                │   └── QualifiedNameLoc: 0..0
                └── @ UsingDirective (location: 0..0)
                    └── QualifiedNameLoc: 0..0
            """;

        Assert.That(sut.ToDebugString(), Is.EqualTo(expected));
    }
}
