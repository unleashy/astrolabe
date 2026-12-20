using Astrolabe.Core;
using CsCheck;

namespace Astrolabe.Tests;

public class EquatableArrayTests
{
    [Test]
    public void EqualsOnDefault()
    {
        EquatableArray<int> a = default;
        EquatableArray<int> b = default;
        EquatableArray<int> c = [];
        EquatableArray<int> d = [0];

        using (Assert.EnterMultipleScope()) {
            Assert.That(a, Is.EqualTo(b));
            Assert.That(b, Is.EqualTo(c));
            Assert.That(a, Is.Not.EqualTo(d));
            Assert.That(c, Is.Not.EqualTo(d));
        }
    }

    [Test]
    public void EqualityIsSymmetric()
    {
        Gen.Int[0, 2].EquatableArray(4)
            .Select(Gen.Int.EquatableArray(4))
            .Sample((a, b) =>
                (a == b).Implies(b == a)
            );
    }

    [Test]
    public void EqualityIsTransitive()
    {
        Gen.Int.EquatableArray(4)
            .Select(Gen.Int.EquatableArray(4), Gen.Int.EquatableArray(4))
            .Sample((a, b, c) =>
                (a == b && b == c).Implies(a == c)
            );
    }

    [Test]
    public void EqualityIsConsistent()
    {
        Gen.Int.EquatableArray(4)
            .Select(Gen.Int.EquatableArray(4))
            .Sample((a, b) =>
                (a != b).Implies(!(a == b))
            );
    }

    [Test]
    public void HashCodeIsCorrect()
    {
        Gen.Int.EquatableArray(4)
            .Select(Gen.Int.EquatableArray(4))
            .Sample((a, b) =>
                (a == b).Implies(a.GetHashCode() == b.GetHashCode())
            );
    }
}

file static class BoolExtensions
{
    public static bool Implies(this bool a, bool b) => !a || b;
}

file static class GenExtensions
{
    extension<T>(Gen<T> self)
    {
        public Gen<EquatableArray<T>> EquatableArray(int length) =>
            self.Array[0, length].Select(Core.EquatableArray.Create);
    }
}
