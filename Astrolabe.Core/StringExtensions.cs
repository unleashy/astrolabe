using System.Globalization;
using System.Text;

namespace Astrolabe.Core;

public static class StringExtensions
{
    [Pure]
    public static string JoinToString<T>(
        this IEnumerable<T> self,
        string separator,
        string prefix,
        string suffix
    )
    {
        var s = new StringBuilder(prefix.Length + suffix.Length);

        s
            .Append(prefix)
            .AppendJoin(separator, self)
            .Append(suffix);

        return s.ToString();
    }

    [Pure]
    public static string Escape(this string self) =>
        self
            .EnumerateRunes()
            .Select(rune => rune == new Rune('"') ? "\\\"" : Rune.Escape(rune))
            .JoinToString(separator: "", prefix: "\"", suffix: "\"");

    [Pure]
    public static int LengthInGraphemeClusters(this string self) {
        var si = new StringInfo(self);
        return si.LengthInTextElements;
    }
}
