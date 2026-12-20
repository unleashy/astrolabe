using System.Text;
using Astrolabe.Core;
using CsCheck;

namespace Astrolabe.Tests;

public class RuneSetTests
{
    [TestCaseSource(nameof(CreateMergingCases))]
    public void CreateMerging(RuneRange[] input, RuneRange[] result)
    {
        Assert.That(RuneSet.CreateMerging(input), Is.EqualTo(result));
    }

    public static readonly List<TestCaseData> CreateMergingCases = [
        new(Array.Empty<RuneRange>(), Array.Empty<RuneRange>()),

        new(
            new[]{ RuneRange.Create('a', 'z') },
            new[]{ RuneRange.Create('a', 'z') }
        ),

        new(
            new[]{ RuneRange.Create('a', 'z'), RuneRange.Create('0', '9') },
            new[]{ RuneRange.Create('0', '9'), RuneRange.Create('a', 'z') }
        ),

        new(
            new[]{ RuneRange.Create('a', 'c'), RuneRange.Create('x', 'y'), RuneRange.Create('d', 'f') },
            new[]{ RuneRange.Create('a', 'f'), RuneRange.Create('x', 'y') }
        ),

        new(
            new[] {
                RuneRange.Create('5', '5'),
                RuneRange.Create('6', '6'),
                RuneRange.Create('7', '7'),
                RuneRange.Create('2', '3'),
            },
            new[]{ RuneRange.Create('2', '3'), RuneRange.Create('5', '7') }
        ),
    ];

    [TestCaseSource(nameof(InvertCases))]
    public void Invert(RuneSet set, RuneSet result)
    {
        Assert.That(set.Invert(), Is.EqualTo(result));
    }

    public static readonly List<TestCaseData> InvertCases = [
        new(RuneSet.Empty, RuneSet.Full),
        new(RuneSet.Full, RuneSet.Empty),

        new(
            RuneSet.Create(RuneRange.Create('1', '8'), RuneRange.Create('b', 'y')),
            RuneSet.Create(
                RuneRange.Create('\0', '0'),
                RuneRange.Create('9', 'a'),
                RuneRange.Create('z', 0x10FFFF)
            )
        ),
        new(
            RuneSet.Create(
                RuneRange.Create('\0', '0'),
                RuneRange.Create('9', 'a'),
                RuneRange.Create('z', 0x10FFFF)
            ),
            RuneSet.Create(RuneRange.Create('1', '8'), RuneRange.Create('b', 'y'))
        ),
    ];
}
