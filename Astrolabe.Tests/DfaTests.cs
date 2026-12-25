using Astrolabe.Core;
using CsCheck;

namespace Astrolabe.Tests;

public class DfaTests
{
    [Test]
    public void Empty()
    {
        var design = DfaDesign.Build<int>([]);
        var sut = design.ToDfa();

        Assert.That(sut.IsFailed, Is.True);
    }

    [Test]
    public void Simple()
    {
        var design = DfaDesign.Build<int>([
            new(Re.Literal("a"), 42),
        ]);
        var sut = design.ToDfa();

        sut.Read('a');

        Assert.That(sut.AcceptingValue, Is.EqualTo(42));
    }

    [Test]
    public void ZeroOne()
    {
        var re = Re.Concat([
            Re.Repeat(Re.Set(RuneSet.Full)),
            Re.Literal("01"),
            Re.Repeat(Re.Set(RuneSet.Full)),
        ]);
        var design = DfaDesign.Build<string>([new(re, "01")]);

        Gen.String[Gen.Char["01"]].Sample(s => {
            var sut = design.ToDfa();

            sut.Read(s);

            Assert.That(
                sut.AcceptingValue,
                Is.EqualTo(Oracle(s) ? "01" : null),
                message: $"Input: \"{s}\""
            );
        });

        static bool Oracle(string s) => s.Contains("01");
    }

    [Test]
    public void AorBAorC()
    {
        var design = DfaDesign.Build<string>([
            new(Re.Literal("a"), "a"),
            new(Re.Literal("ba"), "ba"),
            new(Re.Literal("c"), "c"),
        ]);

        using (Assert.EnterMultipleScope()) {
            foreach (var s in new[]{"a", "ba", "c", "d", "ab", "aa", "ca", "aba"}) {
                var sut = design.ToDfa();
                sut.Read(s);

                Assert.That(
                    sut.AcceptingValue,
                    Is.EqualTo(Oracle(s)),
                    message: $"Input: \"{s}\""
                );
            }
        }

        static string? Oracle(string s) =>
            s switch {
                "a"  => "a",
                "ba" => "ba",
                "c"  => "c",
                _    => null,
            };
    }
}
