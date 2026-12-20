namespace Astrolabe.Core;

public static class EnumerableExtensions
{
    public static IEnumerable<T> AggregateWhile<T>(
        this IEnumerable<T> source,
        Func<T, T, T?> aggregator
    )
        where T : struct
    {
        using var e = source.GetEnumerator();

        if (!e.MoveNext()) {
            yield break;
        }

        var last = e.Current;

        while (e.MoveNext()) {
            var current = e.Current;
            if (aggregator(last, current) is {} ok) {
                last = ok;
            }
            else {
                yield return last;
                last = current;
            }
        }

        yield return last;
    }

    public static IEnumerable<(T Left, T Right)> Pairwise<T>(this IEnumerable<T> source)
    {
        using var e = source.GetEnumerator();

        if (e.MoveNext()) {
            var left = e.Current;

            while (e.MoveNext()) {
                var right = e.Current;
                yield return (left, right);
                left = right;
            }
        }
    }
}
