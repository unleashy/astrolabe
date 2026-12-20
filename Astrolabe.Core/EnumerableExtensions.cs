namespace Astrolabe.Core;

public static class EnumerableExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        public string JoinToString(string separator, string prefix, string suffix)
        {
            var s = new StringBuilder(prefix.Length + suffix.Length);

            s
                .Append(prefix)
                .AppendJoin(separator, source)
                .Append(suffix);

            return s.ToString();
        }

        public IEnumerable<(T Left, T Right)> Pairwise()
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

    extension<T>(IEnumerable<T> source) where T : struct
    {
        public IEnumerable<T> AggregateWhile(Func<T, T, T?> aggregator)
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
    }
}
