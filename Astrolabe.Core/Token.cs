namespace Astrolabe.Core;

public readonly record struct Token(TokenKind Kind, Loc Loc);

public enum TokenKind : byte
{
    Error,
    End,
}
