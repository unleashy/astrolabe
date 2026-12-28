namespace Astrolabe.Core;

public static class EnumerableExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        public string JoinToString(string separator, string prefix = "", string suffix = "")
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

        public IEnumerable<T> TakeUntil(Predicate<T> predicate)
        {
            foreach (var item in source) {
                yield return item;
                if (predicate(item)) yield break;
            }
        }

        public IEnumerable<TResult> Choose<TResult>(Func<T, (bool, TResult)> chooser)
        {
            foreach (var item in source) {
                var (ok, value) = chooser(item);
                if (ok) {
                    yield return value;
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

        public T? TryFind(Func<T, bool> predicate)
        {
            foreach (var item in source) {
                if (predicate(item)) {
                    return item;
                }
            }

            return null;
        }
    }
}
