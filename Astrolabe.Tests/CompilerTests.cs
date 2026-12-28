using Astrolabe.Core;

namespace Astrolabe.Tests;

public class CompilerTests
{
    [Test]
    public void Empty()
    {
        Snapshot.Matches(Compile(""));
    }

    [Test]
    public void EmptyDecl()
    {
        Snapshot.Matches(Compile(
            """
            using Test.Foo;
            namespace Test.Bar;
            public lexer EmptyDecl(int)
            {}
            """
        ));
    }

    [Test]
    public void Simple()
    {
        Snapshot.Matches(Compile(
            """
            public lexer Simple(int)
            {
                "0" => 0;
            }
            """
        ));
    }

    [Test]
    public void MaximalMunch()
    {
        Snapshot.Matches(Compile(
            """
            public lexer MaximalMunch(int)
            {
                "a"      => 999;
                "a"* "b" => 1;
            }
            """
        ));
    }

    [Test]
    public void Skipping()
    {
        Snapshot.Matches(Compile(
            """
            public lexer Skipping(int)
            {
                "a"        => 999;
                [ \t\r\n]+ => Skip();
            }
            """
        ));
    }

    [Test]
    public void Stringly()
    {
        Snapshot.Matches(Compile(
            """
            public lexer Stringly(string)
            {
                `"` (!["\\] | `\` ["'abfnrtv])* `"` => text[1 .. ^1].ToString();
                any => Skip();
            }
            """
        ));
    }

    private static string Compile(string input)
    {
        var problems = new ProblemList();
        var source = new Source("*", input);
        var compiler = new Compiler(source, problems);

        var result = compiler.Compile();

        return result + "\n---\n" + string.Join('\n', problems);
    }
}
