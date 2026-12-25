using System.Text;
using Astrolabe.Core;

namespace Astrolabe.Tests;

public class ReTests
{
    private static readonly RuneSet Alpha = RuneSet.Create(RuneRange.Create('a', 'z'));
    private static readonly RuneSet Digits = RuneSet.Create(RuneRange.Create('0', '9'));

    #region Zero

    [Test]
    public void ZeroCannotBeEmpty()
    {
        Assert.That(Re.Zero.MayBeEmpty, Is.False);
    }

    [Test]
    public void ZeroDerivesToZero()
    {
        Assert.That(Re.Zero.Derive(new Rune()), Is.EqualTo(Re.Zero));
    }

    [Test]
    public void ZeroDerivativeClassesIsFull()
    {
        Assert.That(Re.Zero.DerivativeClasses(), Is.EqualTo(RuneClass.Full));
    }

    #endregion Zero

    #region Empty

    [Test]
    public void EmptyMayBeEmpty()
    {
        Assert.That(Re.Empty.MayBeEmpty, Is.True);
    }

    [Test]
    public void EmptyDerivesToZero()
    {
        Assert.That(Re.Empty.Derive(new Rune()), Is.EqualTo(Re.Zero));
    }

    [Test]
    public void EmptyDerivativeClassesIsFull()
    {
        Assert.That(Re.Empty.DerivativeClasses(), Is.EqualTo(RuneClass.Full));
    }

    #endregion Empty

    #region Literal

    [Test]
    public void LiteralCannotBeEmpty()
    {
        Assert.That(Re.Literal("a").MayBeEmpty, Is.False);
    }

    [Test]
    public void LiteralEmptyIsEmpty()
    {
        Assert.That(Re.Literal(""), Is.EqualTo(Re.Empty));
    }

    [Test]
    public void LiteralDerivesOnFirstRune()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(Re.Literal("abc").Derive(new Rune('b')), Is.EqualTo(Re.Zero));
            Assert.That(Re.Literal("abc").Derive(new Rune('a')), Is.EqualTo(Re.Literal("bc")));
        }
    }

    [Test]
    public void LiteralDerivativeClassesIsFirstRune()
    {
        Assert.That(
            Re.Literal("foo").DerivativeClasses(),
            Is.EqualTo(new RuneClass([
                RuneSet.Create(RuneRange.Create('f')),
                RuneSet.Create(RuneRange.Create('f')).Invert(),
            ]))
        );
    }

    #endregion Literal

    #region Set

    [Test]
    public void SetCannotBeEmpty()
    {
        Assert.That(Re.Set(Alpha).MayBeEmpty, Is.False);
    }

    [Test]
    public void SetEmptyIsZero()
    {
        Assert.That(Re.Set(RuneSet.Empty), Is.EqualTo(Re.Zero));
    }

    [Test]
    public void SetSingletonIsLiteral()
    {
        Assert.That(
            Re.Set(RuneSet.Create(RuneRange.Create(0x1F407))),
            Is.EqualTo(Re.Literal("🐇"))
        );
    }

    [Test]
    public void SetDerivesOnRune()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(Re.Set(Alpha).Derive(new Rune('0')), Is.EqualTo(Re.Zero));
            Assert.That(Re.Set(Alpha).Derive(new Rune('a')), Is.EqualTo(Re.Empty));
        }
    }

    [Test]
    public void SetDerivativeClassesIsSet()
    {
        Assert.That(
            Re.Set(Alpha).DerivativeClasses(),
            Is.EqualTo(new RuneClass([Alpha, Alpha.Invert()]))
        );
    }

    #endregion Set

    #region Repeat

    [Test]
    public void RepeatMayBeEmpty()
    {
        Assert.That(Re.Repeat(Re.Set(Digits)).MayBeEmpty, Is.True);
    }

    [Test]
    public void RepeatZeroIsEmpty()
    {
        Assert.That(Re.Repeat(Re.Zero), Is.EqualTo(Re.Empty));
    }

    [Test]
    public void RepeatEmptyIsEmpty()
    {
        Assert.That(Re.Repeat(Re.Empty), Is.EqualTo(Re.Empty));
    }

    [Test]
    public void RepeatIsFlattened()
    {
        Assert.That(
            Re.Repeat(Re.Repeat(Re.Set(Alpha))),
            Is.EqualTo(Re.Repeat(Re.Set(Alpha)))
        );
    }

    [Test]
    public void RepeatDerivesToConcat()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(
                Re.Repeat(Re.Literal("foo")).Derive(new Rune('f')),
                Is.EqualTo(Re.Concat([Re.Literal("oo"), Re.Repeat(Re.Literal("foo"))]))
            );

            Assert.That(
                Re.Repeat(Re.Literal("foo")).Derive(new Rune('x')),
                Is.EqualTo(Re.Zero)
            );
        }
    }

    [Test]
    public void RepeatDerivativeClassesIsTerm()
    {
        Assert.That(
            Re.Repeat(Re.Literal("foo")).DerivativeClasses(),
            Is.EqualTo(Re.Literal("foo").DerivativeClasses())
        );
    }

    #endregion Repeat

    #region Negate

    [Test]
    public void NegateInvertsMayBeEmpty()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(Re.Negate(Re.Empty).MayBeEmpty, Is.False);
            Assert.That(Re.Negate(Re.Zero).MayBeEmpty, Is.True);
        }
    }

    [Test]
    public void NegateSetIsInversion()
    {
        Assert.That(Re.Negate(Re.Set(RuneSet.Full)), Is.EqualTo(Re.Set(RuneSet.Empty)));
    }

    [Test]
    public void NegateSingletonLiteralIsInversion()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(
                Re.Negate(Re.Literal("a")),
                Is.EqualTo(
                    Re.Set(
                        RuneSet.Create(
                            RuneRange.Create('\0', 'a' - 1),
                            RuneRange.Create('a' + 1, 0x10FFFF)
                        )
                    )
                )
            );
            Assert.That(
                Re.Negate(Re.Literal("\U0001F407")),
                Is.EqualTo(
                    Re.Set(
                        RuneSet.Create(
                            RuneRange.Create('\0', 0x0001F407 - 1),
                            RuneRange.Create(0x0001F407 + 1, 0x10FFFF)
                        )
                    )
                )
            );
        }
    }

    [Test]
    public void NegateNegateCancelsOut()
    {
        Assert.That(Re.Negate(Re.Negate(Re.Empty)), Is.EqualTo(Re.Empty));
    }

    [Test]
    public void NegateDerivesToItself()
    {
        Assert.That(Re.Negate(Re.Empty).Derive(new Rune()), Is.EqualTo(Re.Negate(Re.Zero)));
    }

    [Test]
    public void NegateDerivativeClassesIsTerm()
    {
        Assert.That(
            Re.Negate(Re.Literal("foo")).DerivativeClasses(),
            Is.EqualTo(Re.Literal("foo").DerivativeClasses())
        );
    }

    #endregion Negate

    #region Concat

    [Test]
    public void ConcatMayBeEmptyWhenAllMayBeEmpty()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(
                Re.Concat([
                    Re.Repeat(Re.Set(Alpha)),
                    Re.Repeat(Re.Literal("bunny")),
                ]).MayBeEmpty,
                Is.True
            );

            Assert.That(
                Re.Concat([
                    Re.Repeat(Re.Set(Alpha)),
                    Re.Repeat(Re.Literal("bunny")),
                    Re.Literal("bunny"),
                ]).MayBeEmpty,
                Is.False
            );
        }
    }

    [Test]
    public void ConcatNothingIsEmpty()
    {
        Assert.That(Re.Concat([]), Is.EqualTo(Re.Empty));
    }

    [Test]
    public void ConcatSingleSimplifies()
    {
        Assert.That(Re.Concat([Re.Set(RuneSet.Full)]), Is.EqualTo(Re.Set(RuneSet.Full)));
    }

    [Test]
    public void ConcatZeroAbsorbs()
    {
        Assert.That(Re.Concat([Re.Zero, Re.Set(RuneSet.Full)]), Is.EqualTo(Re.Zero));
    }

    [Test]
    public void ConcatRemovesEmpty()
    {
        Assert.That(
            Re.Concat([Re.Empty, Re.Set(Alpha), Re.Set(RuneSet.Full)]),
            Is.EqualTo(Re.Concat([Re.Set(Alpha), Re.Set(RuneSet.Full)]))
        );
    }

    [Test]
    public void ConcatIsFlattened()
    {
        Assert.That(
            Re.Concat([
                Re.Literal("bunny"),
                Re.Concat([Re.Set(RuneSet.Full), Re.Literal("bread")]),
                Re.Set(Alpha),
            ]),
            Is.EqualTo(
                Re.Concat([
                    Re.Literal("bunny"),
                    Re.Set(RuneSet.Full),
                    Re.Literal("bread"),
                    Re.Set(Alpha),
                ])
            )
        );
    }

    [Test]
    public void ConcatCombinesLiteralsAndSets()
    {
        Assert.That(
            Re.Concat([
                Re.Literal("a"),
                Re.Concat([Re.Literal("bc"), Re.Set(Alpha)]),
                Re.Set(Digits),
                Re.Literal("123"),
                Re.Literal("456"),
            ]),
            Is.EqualTo(
                Re.Concat([
                    Re.Literal("abc"),
                    Re.Set(Alpha),
                    Re.Set(Digits),
                    Re.Literal("123456"),
                ])
            )
        );
    }

    [Test]
    public void ConcatDerivesToOneOf()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(
                Re.Concat([Re.Literal("abc"), Re.Empty]).Derive(new Rune('a')),
                Is.EqualTo(Re.Literal("bc"))
            );

            Assert.That(
                Re.Concat([Re.Literal("abc"), Re.Empty]).Derive(new Rune('x')),
                Is.EqualTo(Re.Zero)
            );

            Assert.That(
                Re.Concat([
                    Re.Repeat(Re.Literal("abc")),
                    Re.Set(Alpha),
                ]).Derive(new Rune('a')),
                Is.EqualTo(
                    Re.OneOf([
                        Re.Empty,
                        Re.Concat([Re.Literal("bc"), Re.Repeat(Re.Literal("abc")), Re.Set(Alpha)]),
                    ])
                )
            );
        }
    }

    [Test]
    public void ConcatDerivativeClassesIsMeet()
    {
        Assert.That(
            Re.Concat([
                Re.Repeat(Re.Set(Alpha)),
                Re.Literal("foo"),
                Re.Literal("bar"),
            ]).DerivativeClasses(),
            Is.EqualTo(
                new RuneClass([
                    RuneSet.Create(RuneRange.Create('f')),
                    RuneSet.Create(RuneRange.Create('a', 'e'), RuneRange.Create('g', 'z')),
                    RuneSet.Create(Alpha).Invert(),
                ])
            )
        );
    }

    #endregion Concat

    #region OneOf

    [Test]
    public void OneOfNothingIsZero()
    {
        Assert.That(Re.OneOf([]), Is.EqualTo(Re.Zero));
    }

    [Test]
    public void OneOfMayBeEmptyWhenAnyMayBeEmpty()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(
                Re.OneOf([Re.Empty, Re.Set(Alpha)]).MayBeEmpty,
                Is.True
            );

            Assert.That(
                Re.OneOf([Re.Set(Alpha), Re.Set(Digits)]).MayBeEmpty,
                Is.False
            );
        }
    }

    [Test]
    public void OneOfSingleSimplifies()
    {
        Assert.That(Re.OneOf([Re.Set(Alpha)]), Is.EqualTo(Re.Set(Alpha)));
    }

    [Test]
    public void OneOfNegZeroAbsorbs()
    {
        Assert.That(
            Re.OneOf([Re.Negate(Re.Zero), Re.Empty]),
            Is.EqualTo(Re.Negate(Re.Zero))
        );
    }

    [Test]
    public void OneOfRemovesZero()
    {
        Assert.That(
            Re.OneOf([Re.Zero, Re.Empty, Re.Set(Alpha)]),
            Is.EqualTo(Re.OneOf([Re.Empty, Re.Set(Alpha)]))
        );
    }

    [Test]
    public void OneOfMergesSets()
    {
        Assert.That(
            Re.OneOf([
                Re.Empty,
                Re.Set(Alpha),
                Re.Set(Digits),
            ]),
            Is.EqualTo(
                Re.OneOf([
                    Re.Empty,
                    Re.Set(RuneSet.Create([..Digits, ..Alpha])),
                ])
            )
        );
    }

    [Test]
    public void OneOfMergesSingletonLiterals()
    {
        Assert.That(
            Re.OneOf([
                Re.Empty,
                Re.Set(Alpha),
                Re.Literal("1"),
                Re.Literal("🐇"),
                Re.Literal("1🐇"),
            ]),
            Is.EqualTo(
                Re.OneOf([
                    Re.Empty,
                    Re.Literal("1🐇"),
                    Re.Set(
                        RuneSet.Create([
                            RuneRange.Create('1'),
                            RuneRange.Create(Rune.GetRuneAt("🐇", 0)),
                            ..Alpha,
                        ])
                    ),
                ])
            )
        );
    }

    [Test]
    public void OneOfIsFlattened()
    {
        Assert.That(
            Re.OneOf([
                Re.Empty,
                Re.OneOf([
                    Re.Set(Alpha),
                    Re.Concat([Re.Set(Digits), Re.Set(Digits)]),
                ]),
            ]),
            Is.EqualTo(
                Re.OneOf([
                    Re.Empty,
                    Re.Set(Alpha),
                    Re.Concat([Re.Set(Digits), Re.Set(Digits)]),
                ])
            )
        );
    }

    [Test]
    public void OneOfReorders()
    {
        Assert.That(
            Re.OneOf([
                Re.Concat([Re.Set(Digits), Re.Set(Digits)]),
                Re.Negate(Re.Empty),
                Re.Repeat(Re.Set(Alpha)),
                Re.Set(Digits),
                Re.Literal("abc"),
                Re.Empty,
            ]),
            Is.EqualTo(
                Re.OneOf([
                    Re.Empty,
                    Re.Literal("abc"),
                    Re.Set(Digits),
                    Re.Negate(Re.Empty),
                    Re.Repeat(Re.Set(Alpha)),
                    Re.Concat([Re.Set(Digits), Re.Set(Digits)]),
                ])
            )
        );
    }

    [Test]
    public void OneOfDedupes()
    {
        Assert.That(
            Re.OneOf([
                Re.Empty,
                Re.Empty,
                Re.Literal("🐇"),
                Re.Literal("🐇"),
                Re.Set(Alpha),
                Re.Set(Alpha),
            ]),
            Is.EqualTo(
                Re.OneOf([
                    Re.Empty,
                    Re.Literal("🐇"),
                    Re.Set(Alpha),
                ])
            )
        );
    }

    [Test]
    public void OneOfDerivesToOneOf()
    {
        using (Assert.EnterMultipleScope()) {
            Assert.That(
                Re.OneOf([Re.Empty, Re.Literal("foo"), Re.Literal("f()")]).Derive(new Rune('f')),
                Is.EqualTo(Re.OneOf([
                    Re.Literal("oo"),
                    Re.Literal("()"),
                ]))
            );

            Assert.That(
                Re.OneOf([Re.Literal("foo"), Re.Literal("f()")]).Derive(new Rune('x')),
                Is.EqualTo(Re.Zero)
            );
        }
    }

    [Test]
    public void OneOfDerivativeClassesIsMeet()
    {
        Assert.That(
            Re.OneOf([
                Re.Repeat(Re.Set(Alpha)),
                Re.Literal("foo"),
                Re.Literal("bar"),
            ]).DerivativeClasses(),
            Is.EqualTo(
                new RuneClass([
                    RuneSet.Create(RuneRange.Create('b')),
                    RuneSet.Create(RuneRange.Create('f')),
                    RuneSet.Create(Alpha).Invert(),
                    RuneSet.Create(
                        RuneRange.Create('a'),
                        RuneRange.Create('c', 'e'),
                        RuneRange.Create('g', 'z')
                    ),
                ])
            )
        );
    }

    #endregion OneOf
}
