using System.Collections;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace Astrolabe.Core;

/// <summary>
/// An <see cref="ImmutableArray{T}"/> that implements sequence equality.
/// </summary>
/// <typeparam name="T">The type of element stored by the array.</typeparam>
[CollectionBuilder(typeof(EquatableArray), nameof(EquatableArray.Create))]
public readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
{
    private readonly ImmutableArray<T> _array;

    internal EquatableArray(ImmutableArray<T> array)
    {
        _array = array;
    }

    public bool IsEmpty => _array.IsDefaultOrEmpty;

    public int Length => AsSpan().Length;

    public T this[int index] => _array[index];

    public ReadOnlySpan<T> AsSpan() => _array.AsSpan();
    public ReadOnlySpan<T> AsSpan(Range range) => _array.AsSpan(range);

    public ImmutableArray<T> AsImmutableArray() => _array;

    public bool Equals(EquatableArray<T> other) =>
        _array == other._array || _array.AsSpan().SequenceEqual(other._array.AsSpan());

    public override bool Equals(object? obj) =>
        obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode()
    {
        var h = new HashCode();

        if (!_array.IsDefaultOrEmpty) {
            foreach (var item in _array) {
                h.Add(item);
            }
        }

        return h.ToHashCode();
    }

    public ImmutableArray<T>.Enumerator GetEnumerator() => _array.GetEnumerator();
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => ((IEnumerable<T>)_array).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)_array).GetEnumerator();

    public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) =>
        left.Equals(right);

    public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) =>
        !left.Equals(right);

    public static implicit operator EquatableArray<T>(ImmutableArray<T> array) =>
        new(array);
}

public static class EquatableArray
{
    public static EquatableArray<T> Create<T>() => new();

    public static EquatableArray<T> Create<T>(T item) => new([item]);

    public static EquatableArray<T> Create<T>(params ReadOnlySpan<T> items) => new([..items]);

    public static EquatableArray<T> Create<T>(params T[] items) => new([..items]);
}

public static class EquatableArrayExtensions
{
    public static int CompareTo<T>(this EquatableArray<T> left, EquatableArray<T> right)
        where T : IComparable<T>?
    {
        return left.AsSpan().SequenceCompareTo(right.AsSpan());
    }
}
