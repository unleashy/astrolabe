namespace Astrolabe.Core;

public sealed class Re : IEquatable<Re>, IComparable<Re>
{
    private enum Kind : byte
    {
        Zero,
        Empty,
        Literal,
        Set,
        Repeat,
        Negate,
        Concat,
        OneOf,
    }

    private readonly Kind _kind;
    private readonly string _literal = string.Empty;
    private readonly RuneSet _set = default;
    private readonly EquatableArray<Re> _terms = default;
    private readonly int _hashCode;

    private Re(Kind kind, bool mayBeEmpty)
    {
        _kind = kind;
        MayBeEmpty = mayBeEmpty;
        _hashCode = ComputeHashCode();
    }

    private Re(string literal)
    {
        _kind = Kind.Literal;
        _literal = literal;
        MayBeEmpty = false;
        _hashCode = ComputeHashCode();
    }

    private Re(RuneSet set)
    {
        _kind = Kind.Set;
        _set = set;
        MayBeEmpty = false;
        _hashCode = ComputeHashCode();
    }

    private Re(Kind kind, Re term, bool mayBeEmpty)
    {
        _kind = kind;
        _terms = [term];
        MayBeEmpty = mayBeEmpty;
        _hashCode = ComputeHashCode();
    }

    private Re(Kind kind, EquatableArray<Re> terms, bool mayBeEmpty)
    {
        _kind = kind;
        _terms = terms;
        MayBeEmpty = mayBeEmpty;
        _hashCode = ComputeHashCode();
    }

    public static readonly Re Zero = new(Kind.Zero, mayBeEmpty: false);

    public static readonly Re Empty = new(Kind.Empty, mayBeEmpty: true);

    public static Re Literal(string literal) => literal.Length == 0 ? Empty : new Re(literal);

    public static Re Set(RuneSet set)
    {
        if (set.IsEmpty) {
            return Zero;
        }
        else if (set.TryGetSingleton() is {} rune) {
            return Literal(rune.ToString());
        }
        else {
            return new Re(set);
        }
    }

    public static Re Repeat(Re term) =>
        term._kind switch {
            Kind.Zero   => Empty,
            Kind.Empty  => Empty,
            Kind.Repeat => term,
            _           => new Re(Kind.Repeat, term, mayBeEmpty: true),
        };

    public static Re Negate(Re term) =>
        term._kind switch {
            Kind.Literal when term._literal.TrySingletonRune() is {} rune =>
                Set(RuneSet.Create(RuneRange.Create(rune)).Invert()),
            Kind.Set    => Set(term._set.Invert()),
            Kind.Negate => term._terms[0],
            _           => new Re(Kind.Negate, term, mayBeEmpty: !term.MayBeEmpty),
        };

    public static Re Concat(IEnumerable<Re> terms)
    {
        _ = terms.TryGetNonEnumeratedCount(out var initialCapacity);
        var array = ImmutableArray.CreateBuilder<Re>(initialCapacity);

        foreach (var term in terms) {
            switch (term._kind) {
                case Kind.Zero: {
                    // Zero never matches, ergo having one in a Concat will never match.
                    return Zero;
                }

                case Kind.Empty: {
                    // Empty matches the empty string, ergo having them in a
                    // Concat is redundant.
                    break;
                }

                case Kind.Concat: {
                    array.AddRange(term._terms);
                    break;
                }

                case Kind.Literal:
                case Kind.Set:
                case Kind.Repeat:
                case Kind.Negate:
                case Kind.OneOf: {
                    array.Add(term);
                    break;
                }
            }
        }

        // Merging pass
        for (var i = 0; i < array.Count; i++) {
            var term = array[i];
            switch (term._kind) {
                case Kind.Literal: {
                    // Concatenate adjacent literals.
                    StringBuilder? sb = null;

                    int j;
                    for (j = i + 1; j < array.Count; ++j) {
                        if (array[j]._kind == Kind.Literal) {
                            sb ??= new StringBuilder(term._literal);
                            sb.Append(array[j]._literal);
                        }
                        else {
                            break;
                        }
                    }

                    if (sb is not null) {
                        array.RemoveRange(i, j - i);
                        array.Insert(i, Literal(sb.ToString()));
                    }

                    break;
                }

                case Kind.Set: {
                    // Merge adjacent sets.
                    List<RuneRange>? ranges = null;

                    int j;
                    for (j = i + 1; j < array.Count; ++j) {
                        if (array[j]._kind == Kind.Set) {
                            ranges ??= [..term._set];
                            ranges.AddRange(array[j]._set);
                        }
                        else {
                            break;
                        }
                    }

                    if (ranges is not null) {
                        array.RemoveRange(i, j - i);
                        array.Insert(i, Set(RuneSet.CreateMerging(ranges)));
                    }

                    break;
                }

                case Kind.Zero:
                case Kind.Empty:
                case Kind.Repeat:
                case Kind.Negate:
                case Kind.Concat:
                case Kind.OneOf:
                    break;
            }
        }

        var result = array.DrainToImmutable();

        return result.Length switch {
            0 => Empty,
            1 => result[0],
            _ => new Re(Kind.Concat, result, mayBeEmpty: result.All(t => t.MayBeEmpty)),
        };
    }

    public static Re OneOf(IEnumerable<Re> terms)
    {
        // ToImmutableSortedSet removes duplicates and puts the OneOf in canonical order.
        var set = new SortedSet<Re>(terms);

        // The negation of zero always matches, ergo having one in an OneOf will always match.
        if (set.TryGetValue(Negate(Zero), out var negZero)) {
            return negZero;
        }

        // Flatten any nested OneOf. There is no need to flatten recursively,
        // because all OneOfs must be created through this very method.
        var subtermSet = new List<Re>();
        set.RemoveWhere(term => {
            if (term._kind == Kind.OneOf) {
                subtermSet.AddRange(term._terms);
                return true;
            }
            else {
                return false;
            }
        });
        set.UnionWith(subtermSet);

        // Merge all Sets together.
        // Also remove Zero: it never matches, ergo having one in a OneOf will never match.
        var ranges = new List<RuneRange>();
        set.RemoveWhere(term => {
            switch (term._kind) {
                case Kind.Zero: {
                    return true;
                }

                case Kind.Set: {
                    ranges.AddRange(term._set);
                    return true;
                }

                case Kind.Literal when term._literal.TrySingletonRune() is {} rune: {
                    ranges.AddRange(RuneRange.Create(rune));
                    return true;
                }

                default: {
                    return false;
                }
            }
        });

        if (ranges.Count > 0) {
            set.Add(Set(RuneSet.CreateMerging(ranges)));
        }

        var result = set.ToImmutableArray();

        return result.Length switch {
            0 => Zero,
            1 => result[0],
            _ => new Re(Kind.OneOf, result, mayBeEmpty: result.Any(t => t.MayBeEmpty)),
        };
    }

    public bool MayBeEmpty { get; }

    [Pure]
    public Re Derive(Rune rune)
    {
        return _kind switch {
            Kind.Zero    => Zero,
            Kind.Empty   => Zero,
            Kind.Literal =>
                _literal.StartsWith(rune)
                    ? Literal(_literal[rune.Utf16SequenceLength ..])
                    : Zero,
            Kind.Set     => _set.Contains(rune) ? Empty : Zero,
            Kind.Repeat  => Concat([_terms[0].Derive(rune), this]),
            Kind.Negate  => Negate(_terms[0].Derive(rune)),
            Kind.Concat  => DeriveConcat(_terms, rune),
            Kind.OneOf   => OneOf(_terms.Select(term => term.Derive(rune))),
        };

        static Re DeriveConcat(EquatableArray<Re> terms, Rune rune)
        {
            var parts = new List<Re>();

            for (var i = 0; i < terms.Length; i++) {
                var re = terms[i];
                var tail = terms.AsSpan((i + 1) ..);

                parts.Add(Concat([re.Derive(rune), ..tail]));

                if (!re.MayBeEmpty) break;
            }

            return OneOf(parts);
        }
    }

    [Pure]
    public RuneClass DerivativeClasses()
    {
        return _kind switch {
            Kind.Zero    => RuneClass.Full,
            Kind.Empty   => RuneClass.Full,
            Kind.Literal => ForLiteral(_literal),
            Kind.Set     => new RuneClass([_set, _set.Invert()]),
            Kind.Repeat  => _terms[0].DerivativeClasses(),
            Kind.Negate  => _terms[0].DerivativeClasses(),
            Kind.Concat  => RuneClass.MeetAll(
                _terms.TakeUntil(re => !re.MayBeEmpty).Select(re => re.DerivativeClasses())
            ),
            Kind.OneOf => RuneClass.MeetAll(_terms.Select(re => re.DerivativeClasses())),
        };

        static RuneClass ForLiteral(string literal) {
            var set = RuneSet.Create(RuneRange.Create(literal.FirstRune()));
            return new RuneClass([set, set.Invert()]);
        }
    }

    public override string ToString() =>
        _kind switch {
            Kind.Zero    => "∅",
            Kind.Empty   => "ε",
            Kind.Literal => _literal.Escape(),
            Kind.Set     => _set.ToString(),

            Kind.Repeat =>
                _terms[0]._kind is Kind.Concat or Kind.OneOf
                    ? $"({_terms[0]})*"
                    : $"{_terms[0]}*",

            Kind.Negate =>
                _terms[0]._kind is Kind.Repeat or Kind.Concat or Kind.OneOf
                    ? $"!({_terms[0]})"
                    : $"!{_terms[0]}",

            Kind.Concat =>
                string.Join(
                    ' ',
                    _terms.Select(t => t._kind is Kind.OneOf ? $"({t})" : t.ToString())
                ),

            Kind.OneOf => string.Join(" | ", _terms),
        };

    public bool Equals(Re? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null) return false;

        return (_kind, other._kind) switch {
            (Kind.Zero, Kind.Zero)       => true,
            (Kind.Empty, Kind.Empty)     => true,
            (Kind.Literal, Kind.Literal) => _literal == other._literal,
            (Kind.Set, Kind.Set)         => _set == other._set,
            var (k1, k2) when k1 == k2   => _terms == other._terms,
            _ => false,
        };
    }

    public override bool Equals(object? obj) => obj is Re other && Equals(other);

    public override int GetHashCode() => _hashCode;

    private int ComputeHashCode()
    {
        var h = new HashCode();

        h.Add(_kind);

        switch (_kind) {
            case Kind.Zero:
            case Kind.Empty: {
                break;
            }

            case Kind.Literal: {
                h.Add(_literal);
                break;
            }

            case Kind.Set: {
                h.Add(_set);
                break;
            }

            case Kind.Repeat:
            case Kind.Negate:
            case Kind.Concat:
            case Kind.OneOf: {
                foreach (var term in _terms) {
                    h.Add(term);
                }

                break;
            }
        }

        return h.ToHashCode();
    }

    public int CompareTo(Re? other)
    {
        if (other is null) return +1;

        return (_kind, other._kind) switch {
            (Kind.Zero, Kind.Zero)       => 0,
            (Kind.Empty, Kind.Empty)     => 0,
            (Kind.Literal, Kind.Literal) => string.CompareOrdinal(_literal, other._literal),
            (Kind.Set, Kind.Set)         => _set.CompareTo(other._set),
            var (k1, k2) when k1 == k2   => _terms.CompareTo(other._terms),
            _                            => _kind.CompareTo(other._kind),
        };
    }

    public static bool operator ==(Re? left, Re? right) =>
        Equals(left, right);

    public static bool operator !=(Re? left, Re? right) =>
        !Equals(left, right);

    public static bool operator <(Re? left, Re? right) =>
        Comparer<Re>.Default.Compare(left, right) < 0;

    public static bool operator >(Re? left, Re? right) =>
        Comparer<Re>.Default.Compare(left, right) > 0;

    public static bool operator <=(Re? left, Re? right) =>
        Comparer<Re>.Default.Compare(left, right) <= 0;

    public static bool operator >=(Re? left, Re? right) =>
        Comparer<Re>.Default.Compare(left, right) >= 0;
}
