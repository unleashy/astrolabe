using System.Text;

namespace Astrolabe.Core;

/// <summary>
/// A range of <see cref="Rune"/>s. Both <see cref="Min"/> and <see cref="Max"/> are inclusive.
/// </summary>
/// <param name="Min"></param>
/// <param name="Max"></param>
public readonly record struct RuneRange(Rune Min, Rune Max)
{
    public override string ToString()
    {
        return Min == Max ? Rune.Escape(Min) : $"{Rune.Escape(Min)}-{Rune.Escape(Max)}";
    }
}
