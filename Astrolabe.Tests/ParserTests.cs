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

    [Test]
    public void SimpleDecl()
    {
        Snapshot.Matches(Parse(
            """
            lexer Bunny(Pyon)
            {
                var x = y;
                empty { return null; }
                any => new Pyon();
            }
            """
        ));
    }

    [Test]
    public void Strings()
    {
        Snapshot.Matches(ParseExprs([
            """ "" """,
            """ " abcd 1234 '+_%$&@! " """,
            """ "§¤£«愛してる🐇" """,
            """ "\'\"\\\0\a\b\e\f\n\r\t\v" """,
            """ "\x9\x41\x041\x0041\x9Bad\xAg \xCD CD\xD" """,
            """ "\u0009\u0041\u005Cn\uDFFFF\uD800" """,
            """ "\U00000041\U0000FFFF\U00010000\U0001F600\U0000D800" """,
        ]));
    }

    [Test]
    public void StringsInvalid()
    {
        Snapshot.Matches(ParseExprs([
            """ "\q\xG\uA\U0011FFFF\Uxyz" """,
            """ "foo\ bar \""",
        ]));
    }

    [Test]
    public void CharClasses()
    {
        Snapshot.Matches(ParseExprs([
            "[]",
            "[abcdef]",
            "[a-z0-9_]",
            "[-@-z-]",
            """[\'\"\\\0\a\b\e\f\n\r\t\v \c-\q\g\-\z]""",
            """[\x9\x41-\x041\x0041\x9Bad\xAg]""",
            """[\u0009\u0041\u005C-n]""",
            """[\U00000041\U0000FFFF\U00010000\U0001F600]""",
        ]));
    }

    [Test]
    public void CharClassesInvalid()
    {
        Snapshot.Matches(ParseExprs([
            """[\q\xG\uA\U0011FFFF\Uxyz]""",
            """[foo\ bar \""",
            """[\uD800\uDFFF]""",
        ]));
    }

    [Test]
    public void ExprExcept()
    {
        Snapshot.Matches(ParseExpr("!x"));
    }

    [Test]
    public void ExprQuantified()
    {
        Snapshot.Matches(ParseExprs([
            "any*",
            "any+",
            "any?",
        ]));
    }

    [Test]
    public void ExprConcat()
    {
        Snapshot.Matches(ParseExprs([
            "x y",
            "a b c",
        ]));
    }

    [Test]
    public void ExprOneOf()
    {
        Snapshot.Matches(ParseExprs([
            "x | y",
            "a | b | c",
        ]));
    }

    [Test]
    public void ExprPrecedences()
    {
        Snapshot.Matches(ParseExpr(
            "x+ !(a? | b) | !y*"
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

    private static string ParseExpr(string body)
    {
        var source = new Source("*", body);
        var problems = new ProblemList();
        var lexer = new Lexer(source, problems);
        var sut = new Parser(source, lexer, problems);

        var ast = sut.ParseExpr();

        return ast.ToDebugString() + "\n---\n" + string.Join('\n', problems);
    }

    private static string ParseExprs(ReadOnlySpan<string> cases)
    {
        var asts = new List<string>();
        var problems = new ProblemList();

        foreach (var body in cases) {
            var source = new Source("*", body);
            var lexer = new Lexer(source, problems);
            var sut = new Parser(source, lexer, problems);

            var ast = sut.ParseExpr();
            asts.Add(ast.ToDebugString());
        }

        return string.Join("\n---\n", asts) + "\n---\n" + string.Join('\n', problems);
    }
}
