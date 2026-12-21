namespace Astrolabe.Core;

public sealed class Definitions(Dictionary<string, Re> definitions, ProblemList problems)
{
    public void Define(string name, Loc loc, Re re)
    {
        if (!definitions.TryAdd(name, re)) {
            problems.Add(
                new Problem("duplicate-def", $"unexpected duplicate definition for '{name}'", loc)
            );
        }
    }

    public Re Find(string name, Loc loc)
    {
        if (definitions.TryGetValue(name, out var re)) {
            return re;
        }

        problems.Add(new Problem("undefined-name", $"cannot find a definition for '{name}'", loc));

        return Re.Zero;
    }
}
