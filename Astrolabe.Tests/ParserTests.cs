using Astrolabe.Core;

namespace Astrolabe.Tests;

public class ParserTests
{
    [Test]
    public void Empty()
    {
        Snapshot.Matches(Parse(""));
    }

    [Test]
    public void UsingsAndNamespace()
    {
        Snapshot.Matches(Parse(
            """
            using System;
            using System.Collections.Generic;
            namespace Foo.Bar.Bux;
            """
        ));
    }

    [Test]
    public void EmptyDeclarations()
    {
        Snapshot.Matches(Parse(
            """
            lexer Foo(int) {}
            public lexer Bar(T) {}
            internal lexer Bux(List<int>) {}
            lexer struct Bunny(Pyon) {}
            lexer class Fool(Wah.Cho.Ki) {}
            public lexer class Xyz(Abc) {}
            internal lexer struct ___(___) {}
            """
        ));
    }

    private static string Parse(string body)
    {
        var source = new Source("*", body);
        var problems = new ProblemList();
        var lexer = new Lexer(source, problems);
        var sut = new Parser(source, lexer, problems);

        var ast = sut.Parse();

        return ast.ToDebugString() + "\n---\n" + string.Join('\n', problems);
    }
}
