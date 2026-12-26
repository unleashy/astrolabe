using System.Buffers;
using System.Runtime.InteropServices;

namespace Astrolabe.Core;

public static class DfaLexer
{
    public static DfaLexer<T> Create<T>(DfaDesign<T> design)
    {
        return new DfaLexer<T>(design);
    }

    public static DfaLexer<T> Create<T>(params ImmutableArray<Rule<T>> rules)
    {
        return Create(DfaDesign.Build(rules));
    }

    public static DfaToken<T>[] ToArray<T>(this DfaLexer<T>.Tokeniser tokeniser)
    {
        var result = ImmutableArray.CreateBuilder<DfaToken<T>>();

        foreach (var token in tokeniser) {
            result.Add(token);
        }

        var a = result.DrainToImmutable();
        return ImmutableCollectionsMarshal.AsArray(a) ?? [];
    }
}

public readonly struct DfaLexer<T>(DfaDesign<T> design)
{
    public DfaToken<T>? Read(ReadOnlySpan<char> input, out int charsConsumed)
    {
        var state = design.InitialState;
        var longestMatch = design.AcceptingValue(state);
        charsConsumed = 0;

        if (input.IsEmpty) {
            return null;
        }

        var view = input;
        while (state != State.Error) {
            var status = Rune.DecodeFromUtf16(view, out var rune, out var len);
            view = view[len ..];

            if (status != OperationStatus.Done) break;

            state = design.Follow(state, rune);

            if (design.AcceptingValue(state) is (true, var nextToken)) {
                longestMatch = (true, nextToken);
                charsConsumed = input.Length - view.Length;
            }
        }

        if (longestMatch is (true, var token)) {
            return new DfaToken.Ok<T>(token, 0 .. charsConsumed);
        }
        else {
            _ = Rune.DecodeFromUtf16(input, out var rune, out charsConsumed);
            return new DfaToken.NoMatch(rune, 0 .. charsConsumed);
        }
    }

    public Tokeniser Tokenise(ReadOnlySpan<char> input)
    {
        return new Tokeniser(this, input);
    }

    public ref struct Tokeniser(DfaLexer<T> lexer, ReadOnlySpan<char> input)
        : IEnumerator<DfaToken<T>>
    {
        private readonly ReadOnlySpan<char> _input = input;
        private int _index = 0;

        public DfaToken<T> Current { get; private set; }

        public bool MoveNext()
        {
            if (lexer.Read(_input[_index ..], out var len) is {} token) {
                Current = token with { Range = _index .. (_index + len) };
                _index += len;
                return true;
            }
            else {
                return false;
            }
        }

        public readonly Tokeniser GetEnumerator() => this;

        readonly object IEnumerator.Current => Current;
        readonly void IEnumerator.Reset() => throw new NotSupportedException();
        readonly void IDisposable.Dispose() {}
    }
}
