using System.Runtime.InteropServices;

namespace Astrolabe.Core;

public readonly struct TransitionTable
{
    private readonly ImmutableArray<int> _groupStart;
    private readonly ImmutableArray<int> _labelStart;
    private readonly ImmutableArray<State> _targets;
    private readonly ImmutableArray<Label> _labels;

    public TransitionTable(
        List<(State From, State To, RuneSet Set)> triples,
        RuneLabelling labelling,
        int stateCount
    )
    {
        var edges = new SortedSet<(int From, int To, int Label)>();

        foreach (var (from, to, set) in triples) {
            foreach (var label in labelling.LabelsIn(set)) {
                edges.Add((from, to, label));
            }
        }

        var groupStart = new int[1 + stateCount];
        var labels = new Label[edges.Count];
        var targets = ImmutableArray.CreateBuilder<State>();
        var labelStart = ImmutableArray.CreateBuilder<int>();

        (int From, int To, int Label)? previous = null;
        foreach (var (i, edge) in edges.Index()) {
            var (from, to, label) = edge;
            labels[i] = new Label(label);

            if (!(previous is {} p && from == p.From && to == p.To)) {
                targets.Add(new State(to));
                labelStart.Add(i);
                groupStart[from + 1]++;
            }

            previous = edge;
        }

        labelStart.Add(edges.Count);

        for (var i = 0; i < stateCount; ++i) {
            groupStart[i + 1] += groupStart[i];
        }

        _groupStart = ImmutableCollectionsMarshal.AsImmutableArray(groupStart);
        _labelStart = labelStart.DrainToImmutable();
        _labels = ImmutableCollectionsMarshal.AsImmutableArray(labels);
        _targets = targets.DrainToImmutable();
    }

    public int StateCount => _groupStart.Length - 1;

    [Pure]
    public State Follow(State state, Label label)
    {
        for (var i = _groupStart[state]; i < _groupStart[state + 1]; ++i) {
            if (_labels.AsSpan(_labelStart[i] .. _labelStart[i + 1]).Contains(label)) {
                return _targets[i];
            }
        }

        return State.Error;
    }

    [Pure]
    public bool HasValidEdges(State state)
    {
        var range = _groupStart[state] .. _groupStart[state + 1];
        return _targets[range].AsSpan().ContainsAnyExcept(State.Error);
    }

    [Pure]
    public EdgeGroupEnumerator EdgeGroups(State state)
    {
        return new EdgeGroupEnumerator(this, state);
    }

    public readonly ref struct EdgeGroup(State State, ReadOnlySpan<Label> Labels)
    {
        public State State { get; } = State;
        public ReadOnlySpan<Label> Labels { get; } = Labels;

        public void Deconstruct(out State state, out ReadOnlySpan<Label> labels)
        {
            state = State;
            labels = Labels;
        }
    }

    public ref struct EdgeGroupEnumerator : IEnumerator<EdgeGroup>
    {
        private readonly TransitionTable _table;
        private readonly int _end;
        private int _group;

        internal EdgeGroupEnumerator(TransitionTable table, State state)
        {
            _table = table;
            _group = table._groupStart[state];
            _end = table._groupStart[state + 1];
        }

        public EdgeGroup Current { get; private set; }

        public bool MoveNext()
        {
            while (_group < _end) {
                var target = _table._targets[_group];
                var labels = _table._labels.AsSpan(
                    _table._labelStart[_group] .. _table._labelStart[_group + 1]
                );
                ++_group;

                if (target != State.Error) {
                    Current = new EdgeGroup(target, labels);
                    return true;
                }
            }

            return false;
        }

        public EdgeGroupEnumerator GetEnumerator() => this;

        readonly void IEnumerator.Reset() => throw new NotSupportedException();
        readonly object IEnumerator.Current => throw new NotSupportedException();
        readonly void IDisposable.Dispose() {}
    }
}
