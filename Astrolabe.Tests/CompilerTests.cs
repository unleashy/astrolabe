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
            public lexer Foo(int)
            {}
            """
        ));
    }

    [Test]
    public void Simple()
    {
        Snapshot.Matches(Compile(
            """
            public lexer Foo(int)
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
            public lexer Foo(int)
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
            public lexer Foo(int)
            {
                "a"        => 999;
                [ \t\r\n]+ => Skip();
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
