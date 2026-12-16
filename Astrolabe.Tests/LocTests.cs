using Astrolabe.Core;

namespace Astrolabe.Tests;

public class LocTests
{
    [TestCaseSource(nameof(HumanisationCases))]
    public string Humanisation(Source source, Loc loc)
    {
        return loc.Humanise(source);
    }

    public static readonly List<TestCaseData> HumanisationCases = [
        new TestCaseData(new Source("empty", ""), new Loc(0, 0)).Returns("empty:1:1"),

        new TestCaseData(new Source("line", "a\nbc"), new Loc(1, 1)).Returns("line:1:2"),
        new TestCaseData(new Source("line", "a\nbc"), new Loc(2, 2)).Returns("line:2:1"),
        new TestCaseData(new Source("line", "a\nbc"), new Loc(3, 3)).Returns("line:2:2"),
        new TestCaseData(new Source("line", "a\nbc"), new Loc(4, 4)).Returns("line:2:3"),

        new TestCaseData(new Source("crlf", "a\nbc\r\ndef"), new Loc(4, 4)).Returns("crlf:2:3"),
        new TestCaseData(new Source("crlf", "a\nbc\r\ndef"), new Loc(5, 5)).Returns("crlf:2:3"),
        new TestCaseData(new Source("crlf", "a\nbc\r\ndef"), new Loc(6, 6)).Returns("crlf:3:1"),
        new TestCaseData(new Source("crlf", "a\nbc\r\ndef"), new Loc(9, 9)).Returns("crlf:3:4"),

        new TestCaseData(new Source("unicode", "🌈1\n2🧠"), new Loc(2, 2)).Returns("unicode:1:2"),
        new TestCaseData(new Source("unicode", "🌈1\n2🧠"), new Loc(7, 7)).Returns("unicode:2:3"),

        new TestCaseData(new Source("combining", "jo\u0302\u0325-"), new Loc(4, 4)).Returns("combining:1:3"),

        new TestCaseData(new Source("wide", "abc\n🐇def"), new Loc(0, 3)).Returns("wide:1:1-4"),
        new TestCaseData(new Source("wide", "abc\n🐇def"), new Loc(0, 9)).Returns("wide:1:1-2:5"),
        new TestCaseData(new Source("wide", "abc\n🐇def"), new Loc(4, 7)).Returns("wide:2:1-3"),
    ];
}
