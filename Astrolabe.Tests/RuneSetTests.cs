using System.Text;
using Astrolabe.Core;

namespace Astrolabe.Tests;

public class RuneSetTests
{
    [TestCase("", "")]
    [TestCase("a-z", "a-z")]
    [TestCase("a-z,0-9", "0-9,a-z")]
    [TestCase("a-c,x-y,d-f", "a-f,x-y")]
    [TestCase("5,6,7,2-3", "2-3,5-7")]
    public void CreateMerging(string input, string result)
    {
        var inputSet = RuneSet.CreateMerging(ParseRuneSetString(input));
        var resultSet = ParseRuneSetString(result);

        Assert.That(inputSet, Is.EqualTo(resultSet));
    }

    [TestCase("", "\0-\U0010FFFF")]
    [TestCase("\0-\U0010FFFF", "")]
    [TestCase("1-8,b-y", "\0-0,9-a,z-\U0010FFFF")]
    [TestCase("\0-0,9-a,z-\U0010FFFF", "1-8,b-y")]
    public void Invert(string input, string result)
    {
        var inputSet = RuneSet.CreateMerging(ParseRuneSetString(input));
        var resultSet = ParseRuneSetString(result);

        Assert.That(inputSet.Invert(), Is.EqualTo(resultSet));
    }

    [Test]
    public void Contains()
    {
        var sut = RuneSet.Create(RuneRange.Create('0', '9'), RuneRange.Create('a', 'z'));

        using (Assert.EnterMultipleScope()) {
            Assert.That(sut.Contains(new Rune('0')));
            Assert.That(sut.Contains(new Rune('5')));
            Assert.That(sut.Contains(new Rune('9')));
            Assert.That(sut.Contains(new Rune('a')));
            Assert.That(sut.Contains(new Rune('m')));
            Assert.That(sut.Contains(new Rune('z')));

            Assert.That(!sut.Contains(new Rune('`')));
            Assert.That(!sut.Contains(new Rune('Z')));
            Assert.That(!sut.Contains(new Rune('{')));
            Assert.That(!sut.Contains(new Rune('\0')));
            Assert.That(!sut.Contains(new Rune('\u1234')));
        }
    }

    [TestCase("", "", "")]
    [TestCase("a", "", "")]
    [TestCase("a", "a", "a")]
    [TestCase("a-f", "m-z", "")]
    [TestCase("a-f", "n-z", "")]
    [TestCase("a-m", "m-z", "m")]
    [TestCase("a-m", "g-z", "g-m")]
    [TestCase("a-z", "d-g", "d-g")]
    [TestCase("a-z", "b-d,f-h,x-z", "b-d,f-h,x-z")]
    [TestCase("a-e,k-m,s-u", "c-l,t-z", "c-e,k-l,t-u")]
    public void Intersect(string left, string right, string result)
    {
        var leftSet = RuneSet.Create(ParseRuneSetString(left));
        var rightSet = RuneSet.Create(ParseRuneSetString(right));
        var resultSet = ParseRuneSetString(result);

        using (Assert.EnterMultipleScope()) {
            Assert.That(leftSet.Intersect(rightSet), Is.EqualTo(resultSet));
            Assert.That(rightSet.Intersect(leftSet), Is.EqualTo(resultSet));
        }
    }

    private static RuneRange[] ParseRuneSetString(string repr)
    {
        return repr
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(range => {
                if (range.TrySingletonRune() is {} rune) {
                    return RuneRange.Create(rune);
                }
                else {
                    var minmax = range.Split('-');
                    var min = minmax[0].TrySingletonRune()!.Value;
                    var max = minmax[1].TrySingletonRune()!.Value;
                    return new RuneRange(min, max);
                }
            })
            .ToArray();
    }
}
