using System.Collections.Immutable;
using System.Text;
using CommunityToolkit.HighPerformance.Buffers;

namespace Astrolabe.Core;

public sealed class Parser(Source source, Lexer lexer, ProblemList problems)
{
    private readonly Cursor _cursor = new(source, lexer, problems);

    public Root Parse()
    {
        var usings = ParseUsings();
        var @namespace = ParseNamespace();
        var declarations = ParseDeclarations();
        var end = _cursor.Expect(TokenKind.End);

        return new Root {
            Usings = usings,
            Namespace = @namespace,
            Declarations = declarations,
            Loc = Loc.Join(new Loc(0, 0), end.Loc),
        };
    }

    private ImmutableArray<UsingDirective> ParseUsings()
    {
        var array = new AstArrayBuilder<UsingDirective>();

        while (_cursor.Has(TokenKind.KwUsing)) {
            array.Add(ParseUsing());
        }

        return array.Finish();
    }

    private UsingDirective ParseUsing()
    {
        var kwUsing = _cursor.Expect(TokenKind.KwUsing);
        var name = ParseQualifiedName();
        var semicolon = _cursor.Expect(TokenKind.Semicolon);

        return new UsingDirective {
            QualifiedName = name,
            Loc = Loc.Join(kwUsing.Loc, semicolon.Loc),
        };
    }

    private NamespaceDirective? ParseNamespace()
    {
        if (_cursor.Match(TokenKind.KwNamespace) is not {} kwNamespace) {
            return null;
        }

        var name = ParseQualifiedName();
        var semicolon = _cursor.Expect(TokenKind.Semicolon);

        return new NamespaceDirective {
            QualifiedName = name,
            Loc = Loc.Join(kwNamespace.Loc, semicolon.Loc),
        };
    }

    private string ParseQualifiedName()
    {
        var first = _cursor.Expect(TokenKind.Name);
        var name = _cursor.Text(first.Loc);

        var sb = new StringBuilder(name.Length);
        sb.Append(name);

        while (_cursor.Match(TokenKind.Dot) is not null) {
            var token = _cursor.Expect(TokenKind.Name);
            sb.Append('.').Append(_cursor.Text(token.Loc));
        }

        return sb.ToString();
    }

    private ImmutableArray<Declaration> ParseDeclarations()
    {
        var array = new AstArrayBuilder<Declaration>();

        while (_cursor.HasAny(TokenKind.KwLexer, TokenKind.KwPublic, TokenKind.KwInternal)) {
            array.Add(ParseDeclaration());
        }

        return array.Finish();
    }

    private Declaration ParseDeclaration()
    {
        var accessibility = ParseAccessibility();
        var kwLexer = _cursor.Expect(TokenKind.KwLexer);
        var kind = ParseDeclarationKind();
        var name = ParseName();
        var type = ParseDeclarationType();
        var (members, membersLoc) = ParseMembers();

        return new Declaration {
            Accessibility = accessibility?.Item1,
            Kind = kind,
            Name = name,
            DeclType = type,
            Members = members,
            Loc = Loc.Join(accessibility?.Item2 ?? kwLexer.Loc, membersLoc),
        };
    }

    private (Accessibility, Loc)? ParseAccessibility()
    {
        if (_cursor.MatchAny(TokenKind.KwPublic, TokenKind.KwInternal) is not {} token) {
            return null;
        }

        return token.Kind switch {
            TokenKind.KwPublic   => (Accessibility.Public, token.Loc),
            TokenKind.KwInternal => (Accessibility.Internal, token.Loc),
            _ => null,
        };
    }

    private DeclarationKind? ParseDeclarationKind()
    {
        if (_cursor.MatchAny(TokenKind.KwClass, TokenKind.KwStruct) is not {} token) {
            return null;
        }

        return token.Kind switch {
            TokenKind.KwClass  => DeclarationKind.Class,
            TokenKind.KwStruct => DeclarationKind.Struct,
            _ => null,
        };
    }

    private Name ParseName()
    {
        var name = _cursor.Expect(TokenKind.Name);
        return new Name {
            Value = StringPool.Shared.GetOrAdd(_cursor.Text(name.Loc)),
            Loc = name.Loc,
        };
    }

    private string ParseDeclarationType()
    {
        var open = _cursor.Expect(TokenKind.ParenOpen);
        var content = _cursor.NextCSharpType();
        var close = _cursor.Expect(TokenKind.ParenClose);

        if (string.IsNullOrEmpty(content?.Trim())) {
            problems.Add(
                new Problem(
                    "missing-declaration-type",
                    "expected a declaration type",
                    Loc.Join(open.Loc, close.Loc)
                )
            );

            return "";
        }

        return content;
    }

    private (ImmutableArray<Member>, Loc) ParseMembers()
    {
        var open = _cursor.Expect(TokenKind.BraceOpen);
        var array = new AstArrayBuilder<Member>();

        var close = _cursor.Expect(TokenKind.BraceClose);

        return (array.Finish(), Loc.Join(open.Loc, close.Loc));
    }

    private sealed class Cursor(Source source, Lexer lexer, ProblemList problems)
    {
        private Token? _peek = null;

        public Token Current => _peek ??= lexer.Next();

        [MustUseReturnValue]
        public Token Next()
        {
            if (_peek is {} token) {
                _peek = null;
                return token;
            }
            else {
                return lexer.Next();
            }
        }

        [MustUseReturnValue]
        public string? NextCSharpType()
        {
            if (lexer.NextCSharpType() is {} token) {
                _peek = null;
                return Text(token.Loc).ToString();
            }
            else {
                return null;
            }
        }

        [MustUseReturnValue]
        public string? NextCSharpBlock()
        {
            if (lexer.NextCSharpBlock() is {} token) {
                _peek = null;
                return Text(token.Loc).ToString();
            }
            else {
                return null;
            }
        }

        [MustUseReturnValue]
        public string? NextCSharpExpr()
        {
            if (lexer.NextCSharpExpr() is {} token) {
                _peek = null;
                return Text(token.Loc).ToString();
            }
            else {
                return null;
            }
        }

        [Pure]
        public bool Has(TokenKind kind)
        {
            return Current.Kind == kind;
        }

        [Pure]
        public bool HasAny(params ReadOnlySpan<TokenKind> kinds)
        {
            return kinds.Contains(Current.Kind);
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
        public Token? MatchAny(params ReadOnlySpan<TokenKind> kinds)
        {
            if (HasAny(kinds)) {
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

        [Pure]
        public ReadOnlySpan<char> Text(Loc loc) => source[loc.Start .. loc.End];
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
