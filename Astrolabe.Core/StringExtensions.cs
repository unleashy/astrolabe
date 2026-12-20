using System.Globalization;

namespace Astrolabe.Core;

public static class StringExtensions
{
    [Pure]
    public static string Escape(this string self) =>
        self
            .EnumerateRunes()
            .Select(rune => rune == new Rune('"') ? "\\\"" : Rune.Escape(rune))
            .JoinToString(separator: "", prefix: "\"", suffix: "\"");

    [Pure]
    public static int LengthInGraphemeClusters(this string self)
    {
        var si = new StringInfo(self);
        return si.LengthInTextElements;
    }

    [Pure]
    public static Rune? TrySingletonRune(this string self)
    {
        switch (self.Length) {
            case 1: {
                return Rune.GetRuneAt(self, 0);
            }

            case 2: {
                var rune = Rune.GetRuneAt(self, 0);
                return rune.Utf16SequenceLength == 2 ? rune : null;
            }

            default: {
                return null;
            }
        }
    }
}
