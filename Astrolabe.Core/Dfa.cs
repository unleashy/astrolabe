using System.Diagnostics;
using CommunityToolkit.HighPerformance;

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

public readonly record struct Dfa<T>(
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
    public bool HasValidEdges(State state)
    {
        return Transitions.GetRowSpan(state).ContainsAnyExcept(State.Error);
    }

    [Pure]
    public IEnumerable<(Label Label, State Follow)> ValidEdges(State state)
    {
        var labels = Labelling.Count;
        for (var i = 0; i < labels; ++i) {
            var label = new Label(i);
            var follow = Transitions[state, label];
            if (follow != State.Error) {
                yield return (label, follow);
            }
        }
    }
}

public static class Dfa
{
    [Pure]
    public static Dfa<T> Build<T>(ImmutableArray<Rule<T>> rules)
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
        private readonly List<(State From, RuneSet Set, State To)> _transitions = [];
        private readonly Dictionary<State, RuneClass> _derivativeClasses = [];
        private RuneClass _globalDerivativeClass = RuneClass.Full;

        public Dfa<T> Build()
        {
            var (errorState, _) = AddState([.. rules.Select(r => r with { Re = Re.Zero })]);
            Debug.Assert(errorState == State.Error);

            var (initialState, _) = AddState(rules);
            Debug.Assert(initialState == State.Initial);

            Explore(initialState);

            var labelling = new DfaRuneLabelling(_globalDerivativeClass);

            return new Dfa<T>(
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

            foreach (var (source, set, target) in _transitions) {
                foreach (var label in labelling.LabelsIn(set)) {
                    table[source, label] = target;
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
            // If we can find (from, set') -> to where set' is any other RuneSet, then merge
            var i = _transitions.FindIndex(triple => triple.From == from && triple.To == to);
            if (i >= 0) {
                var fromSet = _transitions[i].Set;
                _transitions[i] = (from, set.Union(fromSet), to);
            }
            else {
                _transitions.Add((from, set, to));
            }
        }
    }
}

public readonly struct DfaRuneLabelling
{
    private readonly ImmutableArray<(RuneRange Range, Label Label)> _all;
    public ImmutableDictionary<Label, RuneSet> Index { get; }
    public int Count { get; }

    public DfaRuneLabelling(RuneClass runeClass)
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
