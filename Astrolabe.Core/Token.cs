namespace Astrolabe.Core;

public readonly record struct Token(TokenKind Kind, Loc Loc);

public enum TokenKind : byte
{
    Error,
    End,

    Name,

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
