using Astrolabe.Core;

namespace Astrolabe.Tests;

public class RuneRangeTests
{
    [TestCaseSource(nameof(OverlapsCases))]
    public void Overlaps(RuneRange a, RuneRange b, bool result)
    {
        Assert.That(a.Overlaps(b), Is.EqualTo(result));
    }

    public static readonly List<TestCaseData> OverlapsCases = [
        new(RuneRange.Create('a', 'z'), RuneRange.Create('0', '9'), false),
        new(RuneRange.Create('A', 'Z'), RuneRange.Create('J', 'R'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('a', 'b'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('b', 'i'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('e', 'e'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('c', 'f'), true),
        new(RuneRange.Create('x', 'z'), RuneRange.Create('w', 'w'), false),
        new(RuneRange.Create('9', '0'), RuneRange.Create('0', '9'), false),
        new(RuneRange.Create('9', '0'), RuneRange.Create('6', '2'), false),
    ];

    [TestCaseSource(nameof(IsContiguousWithCases))]
    public void IsContiguousWith(RuneRange a, RuneRange b, bool result)
    {
        Assert.That(a.IsContiguousWith(b), Is.EqualTo(result));
    }

    public static readonly List<TestCaseData> IsContiguousWithCases = [
        new(RuneRange.Create('a', 'z'), RuneRange.Create('0', '9'), false),
        new(RuneRange.Create('A', 'Z'), RuneRange.Create('J', 'R'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('a', 'b'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('b', 'i'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('e', 'e'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('f', 'h'), true),
        new(RuneRange.Create('b', 'e'), RuneRange.Create('g', 'h'), false),
        new(RuneRange.Create('z', 'z'), RuneRange.Create('w', 'w'), false),
        new(RuneRange.Create('5', '4'), RuneRange.Create('6', '7'), true),
        new(RuneRange.Create('5', '4'), RuneRange.Create('2', '4'), true),
    ];

    [TestCaseSource(nameof(MergeCases))]
    public void Merge(RuneRange a, RuneRange b, RuneRange? result)
    {
        Assert.That(a.Merge(b), Is.EqualTo(result));
    }

    public static readonly List<TestCaseData> MergeCases = [
        new(RuneRange.Create('0', '1'), RuneRange.Create('1', '9'), RuneRange.Create('0', '9')),
        new(RuneRange.Create('n', 'z'), RuneRange.Create('a', 'n'), RuneRange.Create('a', 'z')),
        new(RuneRange.Create('f', 'i'), RuneRange.Create('a', 'q'), RuneRange.Create('a', 'q')),
        new(RuneRange.Create('4', '5'), RuneRange.Create('6', '7'), RuneRange.Create('4', '7')),
        new(RuneRange.Create('i', 'i'), RuneRange.Create('0', '0'), null),
        new(RuneRange.Create('a', 'z'), RuneRange.Create('0', '9'), null),
        new(RuneRange.Create('3', '1'), RuneRange.Create('0', '9'), RuneRange.Create('0', '9')),
        new(RuneRange.Create('0', '9'), RuneRange.Create('3', '1'), RuneRange.Create('0', '9')),
        new(RuneRange.Create('9', '8'), RuneRange.Create('2', '1'), RuneRange.Create('9', '8')),
    ];
}
