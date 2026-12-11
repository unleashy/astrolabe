namespace Astrolabe.Core;

public readonly record struct Problem(string Id, string Message, Loc Loc);
