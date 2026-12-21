namespace Astrolabe.Core;

public sealed class Reducer(Definitions definitions)
{
    public Re Reduce(Expr expr)
    {
        return expr switch {
            Expr.Missing          => Re.Zero,
            Expr.Empty            => Re.Empty,
            Expr.Any              => Re.Set(RuneSet.Full),
            Expr.CharClass it     => Re.Set(RuneSet.CreateMerging(it.Ranges)),
            Expr.LiteralString it => Re.Literal(it.Content),
            Expr.NameRef it       => definitions.Find(it.Value, it.Loc),
            Expr.Group it         => Reduce(it.Expr),
            Expr.Except it        => Re.Negate(Reduce(it.Expr)),
            Expr.Quantified it    => Quantified(Reduce(it.Expr), it.Quantifier),
            Expr.Concat it        => Re.Concat(it.Exprs.Select(Reduce)),
            Expr.OneOf it         => Re.OneOf(it.Exprs.Select(Reduce)),
        };

        static Re Quantified(Re re, Quantifier quantifier) =>
            quantifier switch {
                Quantifier.ZeroOrMore => Re.Repeat(re),
                Quantifier.OneOrMore  => Re.Concat([re, Re.Repeat(re)]),
                Quantifier.ZeroOrOne  => Re.OneOf([re, Re.Empty]),
            };
    }
}
