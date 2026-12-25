using System.Globalization;

namespace Astrolabe.Core;

public static class StringExtensions
{
    extension(string self)
    {
        [Pure]
        public string Escape() =>
            self
                .EnumerateRunes()
                .Select(rune => rune == new Rune('"') ? "\\\"" : Rune.Escape(rune))
                .JoinToString(separator: "", prefix: "\"", suffix: "\"");

        [Pure]
        public int LengthInGraphemeClusters()
        {
            var si = new StringInfo(self);
            return si.LengthInTextElements;
        }

        [Pure]
        public Rune? TrySingletonRune()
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

        [Pure]
        public Rune FirstRune()
        {
            return Rune.GetRuneAt(self, 0);
        }
    }
}
