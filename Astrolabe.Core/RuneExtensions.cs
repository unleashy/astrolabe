using System.Globalization;
using System.Text;

namespace Astrolabe.Core;

public static class RuneExtensions
{
    extension (Rune self)
    {
        [Pure]
        public static bool IsGraphical(Rune rune) =>
            Rune.GetUnicodeCategory(rune) switch {
                UnicodeCategory.Control or
                    UnicodeCategory.Format or
                    UnicodeCategory.PrivateUse or
                    UnicodeCategory.Surrogate or
                    UnicodeCategory.OtherNotAssigned or
                    UnicodeCategory.LineSeparator or
                    UnicodeCategory.ParagraphSeparator => false,

                _ => true,
            };

        public bool IsLatin1 => self.Value <= 0xFF;

        [Pure]
        public static string Escape(Rune rune) =>
            rune.Value switch {
                ' '                           => " ",
                '\\'                          => @"\\",
                '\0'                          => @"\0",
                '\a'                          => @"\a",
                '\b'                          => @"\b",
                '\e'                          => @"\e",
                '\f'                          => @"\f",
                '\n'                          => @"\n",
                '\r'                          => @"\r",
                '\t'                          => @"\t",
                '\v'                          => @"\v",
                _ when Rune.IsGraphical(rune) => rune.ToString(),
                _ when rune.IsLatin1          => $@"\x{rune.Value:X2}",
                _ when rune.IsBmp             => $@"\u{rune.Value:X4}",
                _                             => $@"\U{rune.Value:X8}",
            };
    }
}
