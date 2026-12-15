using System.Collections.Immutable;

namespace Astrolabe.Core;

public abstract record Ast
{
    public required Loc Loc { get; init; }
}

public sealed record Name : Ast
{
    public required string Value { get; init; }
}

public sealed record Root : Ast
{
    public required ImmutableArray<UsingDirective> Usings { get; init; }
    public NamespaceDirective? Namespace { get; init; }
    public required ImmutableArray<Declaration> Declarations { get; init; }
}

public sealed record UsingDirective : Ast
{
    public required string QualifiedName { get; init; }
}

public sealed record NamespaceDirective : Ast
{
    public required string QualifiedName { get; init; }
}

public sealed record Declaration : Ast
{
    public Accessibility? Accessibility { get; init; }
    public DeclarationKind? Kind { get; init; }
    public required Name Name { get; init; }
    public required string DeclType { get; init; }
    public required ImmutableArray<Member> Members { get; init; }
}

public enum Accessibility
{
    Public,
    Internal,
}

public enum DeclarationKind
{
    Class,
    Struct,
}

public closed record Member : Ast
{
    public sealed record Definition : Member
    {
        public required Name Name { get; init; }
        public required Expr Expr { get; init; }
    }

    public sealed record Rule : Member
    {
        public required Expr Expr { get; init; }
        public required RuleAction Action { get; init; }
    }
}

public sealed record RuleAction : Ast
{
    public required bool IsExpression { get; init; }
    public required string ActionCode { get; init; }
}

public closed record Expr : Ast
{
    public sealed record OneOf : Expr
    {
        public required ImmutableArray<Expr> Exprs { get; init; }
    }

    public sealed record Concat : Expr
    {
        public required ImmutableArray<Expr> Exprs { get; init; }
    }

    public sealed record Quantified : Expr
    {
        public required Expr Expr { get; init; }
        public required Quantifier Quantifier { get; init; }
    }

    public sealed record Except : Expr
    {
        public required Expr Expr { get; init; }
    }

    public sealed record Group : Expr
    {
        public required Expr Expr { get; init; }
    }

    public sealed record NameRef : Expr
    {
        public required string Value { get; init; }
    }

    public sealed record LiteralString : Expr
    {
        public required Loc ContentLoc { get; init; }
        public required string Content { get; init; }
    }

    public sealed record CharClass : Expr
    {
        public required Loc ContentLoc { get; init; }
        public required ImmutableArray<RuneRange> Ranges { get; init; }
    }

    public sealed record Empty : Expr;

    public sealed record Any : Expr;

    public sealed record Missing : Expr;
}

public enum Quantifier
{
    ZeroOrMore,
    ZeroOrOne,
    OneOrMore,
}
