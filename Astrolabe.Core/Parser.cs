namespace Astrolabe.Core;

public class Parser(Lexer lexer, ProblemList problems)
{
    public Root Parse()
    {
        return new Root {
            Usings = [],
            Declarations = [],
            Loc = new Loc(0, 0),
        };
    }
}
