using Astrolabe.Core;

namespace Astrolabe.Tests;

public class ParserTests
{
    [Test]
    public void Empty()
    {
        Snapshot.Matches(Parse(""));
    }

    private static string Parse(string body)
    {
        var source = new Source("*", body);
        var problems = new ProblemList();
        var lexer = new Lexer(source, problems);
        var sut = new Parser(lexer, problems);

        var ast = sut.Parse();

        return ast.ToDebugString();
    }
}
