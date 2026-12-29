using System.Collections.Concurrent;

namespace Astrolabe.Core;

public readonly record struct Loc(int Start, int End)
{
    [Pure]
    public static Loc Join(Loc a, Loc b) => new(Math.Min(a.Start, b.Start), Math.Max(a.End, b.End));

    public int Length => End - Start;

    [Pure]
    public string Humanise(Source source)
    {
        var start = LineColumn.At(source.Body, Start);
        var end = LineColumn.At(source.Body, End);

        if (start.Line < end.Line) {
            return $"{source.Name}:{start}-{end}";
        }
        else if (start.Column < end.Column - 1) {
            return $"{source.Name}:{start}-{end.Column}";
        }
        else {
            return $"{source.Name}:{start}";
        }
    }

    public override string ToString() => $"{Start}..{End}";
}

file readonly record struct LineColumn(int Line, int Column)
{
    private static readonly ConcurrentDictionary<string, ImmutableArray<int>> LineIndicesCache = [];

    [Pure]
    public static LineColumn At(string text, int index)
    {
        var (line, startLineIndex) = LineIndices(text, index);
        var column = text[startLineIndex .. index].LengthInGraphemeClusters();

        // edge case: pointing at \n in \r\n chain. adjust column number to make the \r\n seem
        // like a single character
        if (IsLfInCrLf(text, index)) {
            column -= 1;
        }

        return new LineColumn(line + 1, column + 1);
    }

    [Pure]
    private static (int Line, int StartLineIndex) LineIndices(string text, int index)
    {
        if (!LineIndicesCache.TryGetValue(text, out var indices)) {
            indices = LineIndicesCache[text] = ComputeLineIndices(text);
        }

        var line = indices.BinarySearch(index);
        if (line < 0) line = ~line - 1;

        return (line, indices[line]);
    }

    [Pure]
    private static ImmutableArray<int> ComputeLineIndices(string text)
    {
        var indices = ImmutableArray.CreateBuilder<int>(initialCapacity: 1);

        indices.Add(0);

        for (var i = 0; i < text.Length; ++i) {
            if (IsCrLf(text, i)) {
                indices.Add(i + 2);
                i += 1; // skip \n
            }
            else if (text[i] == '\n') {
                indices.Add(i + 1);
            }
        }

        return indices.DrainToImmutable();
    }

    [Pure]
    private static bool IsCrLf(string text, int index) =>
        index + 1 < text.Length && text[index] == '\r' && text[index + 1] == '\n';

    [Pure]
    private static bool IsLfInCrLf(string text, int index) =>
        0 < index &&
        index < text.Length &&
        text[index] == '\n' &&
        text[index - 1] == '\r';

    public override string ToString() => $"{Line}:{Column}";
}
