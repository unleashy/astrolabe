namespace Astrolabe.Core;

public readonly record struct Token(TokenKind Kind, Loc Loc);

public enum TokenKind : byte
{
    Error,
    End,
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
