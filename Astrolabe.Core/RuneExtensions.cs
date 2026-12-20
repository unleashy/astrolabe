using System.Globalization;
using System.Text;

namespace Astrolabe.Core;

public static class RuneExtensions
{
    extension (Rune self)
    {
        public static Rune MinValue => new(0);
        public static Rune MaxValue => new(0x10FFFF);

        [Pure]
        public Rune Successor() =>
            self.Value == 0xD7FF ? new Rune(0xE000) : new Rune(self.Value + 1);

        [Pure]
        public Rune Predecessor() =>
            self.Value == 0xE000 ? new Rune(0xD7FF) : new Rune(self.Value - 1);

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
