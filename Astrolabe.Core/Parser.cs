using System.Collections.Immutable;

namespace Astrolabe.Core;

public class Parser(Lexer lexer, ProblemList problems)
{
    private readonly Cursor _cursor = new(lexer, problems);

    public Root Parse()
    {
        var usings = ParseUsings();
        var @namespace = ParseNamespace();
        var end = _cursor.Expect(TokenKind.End);

        return new Root {
            Usings = usings,
            Namespace = @namespace,
            Declarations = [],
            Loc = Loc.Join(new Loc(0, 0), end.Loc),
        };
    }

    private ImmutableArray<UsingDirective> ParseUsings()
    {
        var array = new AstArrayBuilder<UsingDirective>();

        while (_cursor.Match(TokenKind.KwUsing) is {} kwUsing) {
            var name = ParseQualifiedName();
            var semicolon = _cursor.Expect(TokenKind.Semicolon);

            array.Add(new UsingDirective {
                QualifiedNameLoc = name,
                Loc = Loc.Join(kwUsing.Loc, semicolon.Loc),
            });
        }

        return array.Finish();
    }

    private NamespaceDirective? ParseNamespace()
    {
        if (_cursor.Match(TokenKind.KwNamespace) is not {} kwNamespace) {
            return null;
        }

        var name = ParseQualifiedName();
        var semicolon = _cursor.Expect(TokenKind.Semicolon);

        return new NamespaceDirective {
            QualifiedNameLoc = name,
            Loc = Loc.Join(kwNamespace.Loc, semicolon.Loc),
        };
    }

    private Loc ParseQualifiedName()
    {
        var firstLoc = _cursor.Expect(TokenKind.Name).Loc;
        var lastLoc = firstLoc;

        while (_cursor.Match(TokenKind.Dot) is not null) {
            lastLoc = _cursor.Expect(TokenKind.Name).Loc;
        }

        return Loc.Join(firstLoc, lastLoc);
    }

    private sealed class Cursor(Lexer lexer, ProblemList problems)
    {
        public Token Current { get; private set; } = lexer.Next();

        [MustUseReturnValue]
        public Token Next()
        {
            var token = Current;
            Current = lexer.Next();
            return token;
        }

        [MustUseReturnValue]
        public Token? Match(TokenKind kind)
        {
            if (Current.Kind == kind) {
                return Next();
            }
            else {
                return null;
            }
        }

        [MustUseReturnValue]
        public Token Expect(TokenKind kind)
        {
            if (Match(kind) is {} token) {
                return token;
            }
            else {
                problems.Add(
                    new Problem(
                        "unexpected-token",
                        $"expected a {kind} but found a {Current.Kind}",
                        Current.Loc
                    )
                );
                return new Token(TokenKind.Error, Current.Loc);
            }
        }
    }

    private sealed class AstArrayBuilder<T>
        where T : Ast
    {
        private readonly ImmutableArray<T>.Builder _array = ImmutableArray.CreateBuilder<T>();
        private Loc _loc = default;

        public void Add(in T value)
        {
            _array.Add(value);
            _loc = Loc.Join(_loc, value.Loc);
        }

        public ImmutableArray<T> Finish()
        {
            return _array.DrainToImmutable();
        }
    }
}
