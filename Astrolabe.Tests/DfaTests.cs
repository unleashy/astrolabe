using System.Text;
using Astrolabe.Core;
using CsCheck;

namespace Astrolabe.Tests;

public class DfaTests
{
    [Test]
    public void Empty()
    {
        Assert.That(() => Dfa.Build<int>([]), Throws.ArgumentException);
    }

    [Test]
    public void Simple()
    {
        var dfa = Dfa.Build<int>([
            new(Re.Literal("a"), 42),
        ]);
        var sut = new DfaRunner<int>(dfa);

        sut.Read('a');

        Assert.That(sut.AcceptingValue, Is.EqualTo((true, 42)));
    }

    [Test]
    public void ZeroOne()
    {
        var re = Re.Concat([
            Re.Repeat(Re.Set(RuneSet.Full)),
            Re.Literal("01"),
            Re.Repeat(Re.Set(RuneSet.Full)),
        ]);
        var design = Dfa.Build<string>([new(re, "01")]);

        Gen.String[Gen.Char["01"]].Sample(s => {
            var sut = new DfaRunner<string>(design);

            sut.Read(s);

            Assert.That(
                sut.AcceptingValue,
                Is.EqualTo(Oracle(s) ? (true, "01") : (false, null)),
                message: $"Input: \"{s}\""
            );
        });

        static bool Oracle(string s) => s.Contains("01");
    }

    [Test]
    public void AorBAorC()
    {
        var design = Dfa.Build<string>([
            new(Re.Literal("a"), "a"),
            new(Re.Literal("ba"), "ba"),
            new(Re.Literal("c"), "c"),
        ]);

        using (Assert.EnterMultipleScope()) {
            foreach (var s in new[]{"a", "ba", "c", "d", "ab", "aa", "ca", "aba"}) {
                var sut = new DfaRunner<string>(design);
                sut.Read(s);

                Assert.That(
                    sut.AcceptingValue,
                    Is.EqualTo(Oracle(s)),
                    message: $"Input: \"{s}\""
                );
            }
        }

        static (bool, string?) Oracle(string s) =>
            s switch {
                "a"  => (true, "a"),
                "ba" => (true, "ba"),
                "c"  => (true, "c"),
                _    => (false, null),
            };
    }
}

internal record struct DfaRunner<T>(Dfa<T> Dfa)
{
    public State CurrentState { get; private set; } = Dfa.InitialState;

    public readonly (bool Ok, T Value) AcceptingValue => Dfa.AcceptingValue(CurrentState);

    public void Read(char c)
    {
        Read(new Rune(c));
    }

    public void Read(Rune rune)
    {
        CurrentState = Dfa.Follow(CurrentState, rune);
    }

    public void Read(string s)
    {
        foreach (var rune in s.EnumerateRunes()) {
            Read(rune);
        }
    }
}
