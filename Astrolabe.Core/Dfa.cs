using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Astrolabe.Core;

public readonly record struct State(int Id)
{
    public static readonly State Error   = new(0);
    public static readonly State Initial = new(1);

    public static implicit operator int(State state) => state.Id;
}

public readonly record struct Label(int Id)
{
    public static implicit operator int(Label label) => label.Id;
}

public readonly record struct Rule<T>(Re Re, T Value);

public record struct Dfa<T>(DfaDesign<T> Design, State CurrentState)
{
    public readonly (bool Ok, T Value) AcceptingValue => Design.AcceptingValue(CurrentState);

    public void Read(char c)
    {
        Read(new Rune(c));
    }

    public void Read(Rune rune)
    {
        CurrentState = Design.Follow(CurrentState, rune);
    }

    public void Read(string s)
    {
        foreach (var rune in s.EnumerateRunes()) {
            Read(rune);
        }
    }
}

public readonly record struct DfaDesign<T>(
    State InitialState,
    ImmutableDictionary<State, T> AcceptanceMap,
    State[,] Transitions,
    DfaRuneLabelling Labelling
)
{
    [Pure]
    public (bool Ok, T Value) AcceptingValue(State state) =>
        (AcceptanceMap.TryGetValue(state, out var value), value!);

    [Pure]
    public State Follow(State state, Rune rune)
    {
        return Transitions[state, Labelling[rune]];
    }

    [Pure]
    public IEnumerable<Label> ValidLabelsFor(State state)
    {
        var labels = Labelling.Count;
        for (var i = 0; i < labels; ++i) {
            if (Transitions[state, i] != State.Error) {
                yield return new Label(i);
            }
        }
    }

    [Pure]
    public Dfa<T> ToDfa() => new(this, InitialState);
}

public static class DfaDesign
{
    [Pure]
    public static DfaDesign<T> Build<T>(ImmutableArray<Rule<T>> rules)
    {
        if (rules.IsDefaultOrEmpty) {
            throw new ArgumentException("At least one rule is required", nameof(rules));
        }
        else if (rules.All(r => r.Re == Re.Zero)) {
            throw new ArgumentException("At least one rule must be matchable", nameof(rules));
        }

        return new Builder<T>(rules).Build();
    }

    private sealed class Builder<T>(ImmutableArray<Rule<T>> rules)
    {
        private readonly List<ImmutableArray<Rule<T>>> _states = [];
        private readonly Dictionary<EquatableArray<Rule<T>>, State> _stateMap = [];
        private readonly Dictionary<(State, RuneSet), State> _transitions = [];
        private readonly Dictionary<State, RuneClass> _derivativeClasses = [];
        private RuneClass _globalDerivativeClass = RuneClass.Full;

        public DfaDesign<T> Build()
        {
            var (errorState, _) = AddState([.. rules.Select(r => r with { Re = Re.Zero })]);
            Debug.Assert(errorState == State.Error);

            var (initialState, _) = AddState(rules);
            Debug.Assert(initialState == State.Initial);

            Explore(initialState);

            var labelling = DfaRuneLabelling.Create(_globalDerivativeClass);

            return new DfaDesign<T>(
                initialState,
                AcceptanceMap(),
                TransitionTable(labelling),
                labelling
            );
        }

        private void Explore(State state)
        {
            var worklist = new Stack<State>();
            worklist.Push(state);

            while (worklist.TryPop(out var thisState)) {
                var dcs = DerivativeClasses(thisState);

                foreach (var set in dcs) {
                    var rune = set.First().Min;
                    var (nextState, isNew) = AddState(Derive(thisState, rune));
                    AddTransition(thisState, set, nextState);
                    if (isNew) {
                        worklist.Push(nextState);
                    }
                }
            }
        }

        private State[,] TransitionTable(DfaRuneLabelling labelling)
        {
            var table = new State[_states.Count, labelling.Count];

            foreach (var ((from, set), to) in _transitions) {
                foreach (var (label, representative) in labelling) {
                    if (set.Contains(representative)) {
                        table[from, label] = to;
                    }
                }
            }

            return table;
        }

        private ImmutableDictionary<State, T> AcceptanceMap()
        {
            return _states
                .Choose(state => {
                    if (state.TryFind(static rule => rule.Re.MayBeEmpty) is {} rule) {
                        return (true, KeyValuePair.Create(_stateMap[state], rule.Value));
                    }
                    else {
                        return (false, default);
                    }
                })
                .ToImmutableDictionary();
        }

        private RuneClass DerivativeClasses(State state)
        {
            if (!_derivativeClasses.TryGetValue(state, out var dcs)) {
                dcs = RuneClass.MeetAll(_states[state].Select(r => r.Re.DerivativeClasses()));
                _derivativeClasses.Add(state, dcs);
                _globalDerivativeClass = _globalDerivativeClass.Meet(dcs);
            }

            return dcs;
        }

        private ImmutableArray<Rule<T>> Derive(State state, Rune rune)
        {
            return _states[state]
                .Select(r => r with { Re = r.Re.Derive(rune) })
                .ToImmutableArray();
        }

        private (State, bool IsNew) AddState(ImmutableArray<Rule<T>> vector)
        {
            var isNew = !_stateMap.TryGetValue(vector, out var state);

            if (isNew) {
                state = new State(_states.Count);
                _stateMap.Add(vector, state);
                _states.Add(vector);
            }

            return (state, isNew);
        }

        private void AddTransition(State from, RuneSet set, State to)
        {
            // If we can find (from, set') -> to where set' is any other RuneSet, then merge them
            var x = _transitions.TryFind(kv => {
                var ((f, _), t) = kv;
                return from == f && to == t;
            });

            if (x is var ((from2, fromSet), to2)) {
                _transitions.Remove((from2, fromSet));
                _transitions.Add((from2, fromSet.Union(set)), to2);
            }
            else {
                _transitions.Add((from, set), to);
            }
        }
    }
}

public readonly record struct DfaRuneLabelling
{
    private readonly ImmutableArray<(RuneRange Range, Label Label)> _all;
    private readonly ImmutableArray<(RuneRange Range, Label Label)?> _ascii;

    private DfaRuneLabelling(
        ImmutableArray<(RuneRange Range, Label Label)> all,
        ImmutableArray<(RuneRange Range, Label Label)?> ascii,
        int count
    )
    {
        _all = all;
        _ascii = ascii;
        Count = count;
    }

    public static DfaRuneLabelling Create(RuneClass runeClass)
    {
        var all = runeClass
            .SelectMany((set, i) => set.Select(range => (Range: range, Label: new Label(i))))
            .OrderBy(it => it.Range)
            .ToImmutableArray();

        if (all.IsEmpty) {
            throw new ArgumentException("Cannot create a labelling from an empty RuneClass");
        }
        else if (all[^1].Range.Max.Value != 0x10FFFF) {
            throw new ArgumentException(
                "Cannot create a labelling from a RuneClass that does not cover the full Unicode range"
            );
        }

        var asciiRange = RuneRange.Create(0, 0x7F);
        var ascii = new (RuneRange, Label)?[asciiRange.Max.Value + 1];
        foreach (var (range, label) in all) {
            if (range.Min > asciiRange.Max) break;
            if (range.Intersect(asciiRange) is {} ixn) {
                ascii.AsSpan(ixn.Min.Value .. (ixn.Max.Value + 1)).Fill((ixn, label));
            }
        }

        return new DfaRuneLabelling(
            all,
            ImmutableCollectionsMarshal.AsImmutableArray(ascii),
            runeClass.Count
        );
    }

    public int Count { get; }

    public Label this[Rune rune] => FindAscii(rune) ?? Find(rune);

    private Label? FindAscii(Rune rune)
    {
        return rune.IsAscii ? _ascii[rune.Value]?.Label : null;
    }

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

    public ImmutableArray<(RuneRange Range, Label Label)> All => _all;

    public IEnumerator<(Label Label, Rune Representative)> GetEnumerator()
    {
        foreach (var (range, label) in _all) {
            var representative = range.Min;
            yield return (label, representative);
        }
    }
}
