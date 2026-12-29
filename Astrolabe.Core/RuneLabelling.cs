using System.Diagnostics;

namespace Astrolabe.Core;

public readonly record struct Label(int Id)
{
    public static implicit operator int(Label label) => label.Id;
}

public readonly struct RuneLabelling
{
    private readonly ImmutableArray<(RuneRange Range, Label Label)> _all;
    public ImmutableDictionary<Label, RuneSet> Index { get; }
    public int Count { get; }

    public RuneLabelling(RuneClass runeClass)
    {
        Index =
            runeClass
                .Select((set, i) => KeyValuePair.Create(new Label(i), set))
                .ToImmutableDictionary();

        _all = Index
            .SelectMany(kv => kv.Value.Select(range => (Range: range, Label: kv.Key)))
            .OrderBy(it => it.Range)
            .ToImmutableArray();

        if (_all.IsEmpty) {
            throw new ArgumentException("Cannot create a labelling from an empty RuneClass");
        }
        else if (_all[^1].Range.Max.Value != 0x10FFFF) {
            throw new ArgumentException(
                "Cannot create a labelling from a RuneClass that does not cover the full Unicode range"
            );
        }

        Count = runeClass.Count;
    }

    public Label this[Rune rune] => Find(rune);

    private Label Find(Rune rune)
    {
        var span = _all.AsSpan();

        var i = 0;
        var len = _all.Length;
        Debug.Assert(len > 0);

        while (len > 1) {
            var half = len / 2;
            var mid = i + half;
            if (span[mid].Range.Min <= rune) i = mid;
            len -= half;
        }

        Debug.Assert(span[i].Range.Contains(rune));
        return span[i].Label;
    }

    public IEnumerable<Label> LabelsIn(RuneSet set)
    {
        foreach (var (range, label) in _all) {
            if (set.Contains(range.Min)) {
                yield return label;
            }
        }
    }
}
