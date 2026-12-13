namespace Astrolabe.Core;

public readonly record struct Token(TokenKind Kind, Loc Loc, TokenProps Props = TokenProps.None);

public enum TokenKind : byte
{
    Error,
    End,

    Name,
    StringLiteral,
    CharClass,
    CSharp,

    KwAny,
    KwClass,
    KwEmpty,
    KwInternal,
    KwLexer,
    KwNamespace,
    KwPublic,
    KwStruct,
    KwUsing,
    KwVar,

    Dot,
    Semicolon,
    BraceOpen,
    BraceClose,
    ParenOpen,
    ParenClose,
    Pipe,
    Bang,
    Star,
    Plus,
    Question,
    Equal,
    Arrow,
}

[Flags]
public enum TokenProps : byte
{
    None = 0,
    Unterminated = 1 << 0,
    HasEscapes = 1 << 1,
}
