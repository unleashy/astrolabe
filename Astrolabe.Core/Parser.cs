using System.Globalization;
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
        var array = new AstArrayBuilder<UsingDirective>(_cursor.Current.Loc);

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
        var array = new AstArrayBuilder<Declaration>(_cursor.Current.Loc);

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
        var array = new AstArrayBuilder<Member>(_cursor.Current.Loc);

        while (_cursor.HasAny(MemberStartKinds)) {
            array.Add(ParseMember());
        }

        var close = _cursor.Expect(TokenKind.BraceClose);

        return (array.Finish(), Loc.Join(open.Loc, close.Loc));
    }

    private static TokenKind[] MemberStartKinds => [
        TokenKind.KwVar,
        ..QuantifiedStartKinds,
    ];

    private Member ParseMember()
    {
        if (_cursor.Has(TokenKind.KwVar)) {
            return ParseDefinition();
        }
        else {
            return ParseRule();
        }
    }

    private Member.Definition ParseDefinition()
    {
        var kwVar = _cursor.Expect(TokenKind.KwVar);
        var name = ParseName();
        _ = _cursor.Expect(TokenKind.Equal);
        var expr = ParseExpr();
        var semicolon = _cursor.Expect(TokenKind.Semicolon);

        return new Member.Definition {
            Name = name,
            Expr = expr,
            Loc = Loc.Join(kwVar.Loc, semicolon.Loc),
        };
    }

    private Member.Rule ParseRule()
    {
        var expr = ParseExpr();
        var action = ParseRuleAction();

        return new Member.Rule {
            Expr = expr,
            Action = action,
            Loc = Loc.Join(expr.Loc, action.Loc),
        };
    }

    private RuleAction ParseRuleAction()
    {
        if (_cursor.Match(TokenKind.BraceOpen) is {} open) {
            var content = _cursor.NextCSharpBlock()?.Trim();
            var close = _cursor.Expect(TokenKind.BraceClose);

            if (string.IsNullOrEmpty(content)) {
                problems.Add(
                    new Problem(
                        "unterminated-action-block",
                        "unterminated action block",
                        Loc.Join(open.Loc, close.Loc)
                    )
                );
            }

            return new RuleAction {
                ActionCode = content ?? "",
                IsExpression = false,
                Loc = Loc.Join(open.Loc, close.Loc),
            };
        }
        else if (_cursor.Match(TokenKind.Arrow) is {} arrow) {
            var content = _cursor.NextCSharpExpr()?.Trim();
            var close = _cursor.Expect(TokenKind.Semicolon);

            if (string.IsNullOrEmpty(content)) {
                problems.Add(
                    new Problem(
                        "unterminated-action-expr",
                        "unterminated action expression",
                        Loc.Join(arrow.Loc, close.Loc)
                    )
                );
            }

            return new RuleAction {
                ActionCode = content ?? "",
                IsExpression = true,
                Loc = Loc.Join(arrow.Loc, close.Loc),
            };
        }
        else {
            problems.Add(
                new Problem(
                    "missing-action",
                    "expected an action after rule expression",
                    _cursor.Current.Loc
                )
            );

            return new RuleAction {
                ActionCode = "",
                IsExpression = false,
                Loc = _cursor.Current.Loc,
            };
        }
    }

    public Expr ParseExpr()
    {
        return ParseOneOf();
    }

    private Expr ParseOneOf()
    {
        var array = new AstArrayBuilder<Expr>(ParseConcat());

        while (_cursor.Match(TokenKind.Pipe) is not null) {
            array.Add(ParseConcat());
        }

        var (exprs, loc) = array.FinishWithLoc();
        if (exprs.Length == 1) return exprs[0];

        return new Expr.OneOf {
            Exprs = exprs,
            Loc = loc,
        };
    }

    private Expr ParseConcat()
    {
        var array = new AstArrayBuilder<Expr>(ParseQuantified());

        while (_cursor.HasAny(QuantifiedStartKinds)) {
            array.Add(ParseQuantified());
        }

        var (exprs, loc) = array.FinishWithLoc();
        if (exprs.Length == 1) return exprs[0];

        return new Expr.Concat {
            Exprs = exprs,
            Loc = loc,
        };
    }

    private static ReadOnlySpan<TokenKind> QuantifiedStartKinds => [
        TokenKind.Bang,
        TokenKind.ParenOpen,
        TokenKind.Name,
        TokenKind.StringLiteral,
        TokenKind.CharClass,
        TokenKind.KwAny,
        TokenKind.KwEmpty,
    ];

    private Expr ParseQuantified()
    {
        var expr = ParseExcept();
        Quantifier? quantifier = _cursor.Current.Kind switch {
            TokenKind.Star     => Quantifier.ZeroOrMore,
            TokenKind.Plus     => Quantifier.OneOrMore,
            TokenKind.Question => Quantifier.ZeroOrOne,
            _ => null,
        };

        if (quantifier is {} q) {
            var op = _cursor.Next();
            return new Expr.Quantified {
                Expr = expr,
                Quantifier = q,
                Loc = Loc.Join(expr.Loc, op.Loc),
            };
        }
        else {
            return expr;
        }
    }

    private Expr ParseExcept()
    {
        if (_cursor.Match(TokenKind.Bang) is {} op) {
            var expr = ParsePrimary();
            return new Expr.Except {
                Expr = expr,
                Loc = Loc.Join(op.Loc, expr.Loc),
            };
        }
        else {
            return ParsePrimary();
        }
    }

    private Expr ParsePrimary()
    {
        var token = _cursor.Next();
        switch (token.Kind) {
            case TokenKind.KwAny:   return new Expr.Any { Loc = token.Loc };
            case TokenKind.KwEmpty: return new Expr.Empty { Loc = token.Loc };

            case TokenKind.Name: {
                return new Expr.NameRef {
                    Value = StringPool.Shared.GetOrAdd(_cursor.Text(token.Loc)),
                    Loc = token.Loc,
                };
            }

            case TokenKind.StringLiteral: return ParseString(token);
            case TokenKind.CharClass: return ParseCharClass(token);

            case TokenKind.ParenOpen: {
                var expr = ParseExpr();
                var close = _cursor.Expect(TokenKind.ParenClose);
                return new Expr.Group {
                    Expr = expr,
                    Loc = Loc.Join(token.Loc, close.Loc),
                };
            }

            default: {
                problems.Add(new Problem("expected-expr", "expected an expression", token.Loc));
                return new Expr.Missing { Loc = token.Loc };
            }
        }
    }

    private Expr.LiteralString ParseString(Token token)
    {
        // ReSharper disable once WithExpressionModifiesAllMembers
        var contentLoc =
            token.Props.HasFlag(TokenProps.Unterminated)
                ? token.Loc with { Start = token.Loc.Start + 1 }
                : token.Loc with { Start = token.Loc.Start + 1, End = token.Loc.End - 1 };

        var content =
            token.Props.HasFlag(TokenProps.HasEscapes)
                ? Unescape(_cursor.Text(contentLoc), contentLoc)
                : _cursor.Text(contentLoc).ToString();

        return new Expr.LiteralString {
            Content = content,
            ContentLoc = contentLoc,
            Loc = token.Loc,
        };
    }

    private Expr.CharClass ParseCharClass(Token token)
    {
        // ReSharper disable once WithExpressionModifiesAllMembers
        var contentLoc =
            token.Props.HasFlag(TokenProps.Unterminated)
                ? token.Loc with { Start = token.Loc.Start + 1 }
                : token.Loc with { Start = token.Loc.Start + 1, End = token.Loc.End - 1 };

        var ranges = ParseCharClassRange(_cursor.Text(contentLoc), contentLoc);

        return new Expr.CharClass {
            Ranges = ranges,
            ContentLoc = contentLoc,
            Loc = token.Loc,
        };
    }

    private ImmutableArray<RuneRange> ParseCharClassRange(ReadOnlySpan<char> str, Loc loc)
    {
        var array = ImmutableArray.CreateBuilder<RuneRange>();

        while (!str.IsEmpty) {
            var rune = ParseCharClassItem(ref str, loc);

            if (str.Length > 1 && str[0] == '-') {
                // range
                str = str[1 ..];
                var rune2 = ParseCharClassItem(ref str, loc);
                array.Add(new RuneRange(rune, rune2));
            }
            else {
                // singleton
                array.Add(new RuneRange(rune, rune));
            }
        }

        return array.DrainToImmutable();
    }

    private Rune ParseCharClassItem(scoped ref ReadOnlySpan<char> str, Loc loc)
    {
        if (str[0] == '\\') {
            str = str[1 ..];
            return UnescapeSingle(ref str, loc, allowAny: true);
        }
        else {
            _ = Rune.DecodeFromUtf16(str, out var rune, out var len);
            str = str[len ..];

            return rune;
        }
    }

    private string Unescape(ReadOnlySpan<char> str, Loc loc)
    {
        var sb = new StringBuilder(str.Length / 2);

        while (str.IndexOf('\\') is var unescapedPrefix and not -1) {
            sb.Append(str[.. unescapedPrefix]);
            str = str[(unescapedPrefix + 1) ..];

            if (str.IsEmpty) break;
            sb.Append(UnescapeSingle(ref str, loc));
        }

        sb.Append(str);
        return sb.ToString();
    }

    private Rune UnescapeSingle(scoped ref ReadOnlySpan<char> str, Loc loc, bool allowAny = false)
    {
        _ = Rune.DecodeFromUtf16(str, out var escape, out var escapeLen);
        str = str[escapeLen ..];
        switch (escape.Value) {
            case '\'': return new Rune('\'');
            case '"':  return new Rune('"');
            case '\\': return new Rune('\\');
            case '0':  return new Rune('\0');
            case 'a':  return new Rune('\a');
            case 'b':  return new Rune('\b');
            case 'e':  return new Rune('\e');
            case 'f':  return new Rune('\f');
            case 'n':  return new Rune('\n');
            case 'r':  return new Rune('\r');
            case 't':  return new Rune('\t');
            case 'v':  return new Rune('\v');

            case 'x': return UnescapeUnicode(ref str, loc, digitCount: Math.Min(4, str.Length), allowPartial: true);
            case 'u': return UnescapeUnicode(ref str, loc, digitCount: 4);
            case 'U': return UnescapeUnicode(ref str, loc, digitCount: 8);

            default: {
                if (allowAny) {
                    return escape;
                }
                else {
                    InvalidEscape(str, loc, escapeLen: 1 + escapeLen);
                    return Rune.ReplacementChar;
                }
            }
        }
    }

    private Rune UnescapeUnicode(
        scoped ref ReadOnlySpan<char> str,
        Loc loc,
        int digitCount,
        bool allowPartial = false
    )
    {
        if (!allowPartial && str.Length < digitCount) {
            InvalidEscape(str, loc, escapeLen: 2);
            return Rune.ReplacementChar;
        }

        var hex = str[.. digitCount];
        var ok = int.TryParsePartial(
            hex,
            NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture,
            out var result,
            out var length
        );

        if (ok && (allowPartial || length == digitCount)) {
            if (Rune.TryCreate(result, out var rune)) {
                str = str[length ..];
                return rune;
            }
            else {
                InvalidUnicodeEscape(str, loc, escapeLen: 2 + length);
            }
        }
        else {
            InvalidEscape(str, loc, escapeLen: 2 + length);
        }

        str = str[length ..];
        return Rune.ReplacementChar;
    }

    private void InvalidEscape(scoped ReadOnlySpan<char> str, Loc loc, int escapeLen)
    {
        var start = loc.Start + (loc.Length - (str.Length + 2));
        var escapeLoc = new Loc(start, start + escapeLen);
        var escape = _cursor.Text(escapeLoc);
        problems.Add(
            new Problem(
                "invalid-escape",
                $"invalid escape sequence '{escape}'",
                escapeLoc
            )
        );
    }

    private void InvalidUnicodeEscape(scoped ReadOnlySpan<char> str, Loc loc, int escapeLen)
    {
        var start = loc.Start + (loc.Length - (str.Length + 2));
        var escapeLoc = new Loc(start, start + escapeLen);
        var escape = _cursor.Text(escapeLoc);
        problems.Add(
            new Problem(
                "invalid-escape",
                $"invalid Unicode character escape '{escape}'",
                escapeLoc
            )
        );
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
        private readonly ImmutableArray<T>.Builder _array;
        private Loc _loc = default;

        public AstArrayBuilder(Loc initialLoc)
        {
            _array = ImmutableArray.CreateBuilder<T>();
            _loc = initialLoc;
        }

        public AstArrayBuilder(T initialElement)
        {
            _array = ImmutableArray.CreateBuilder<T>(1);
            _loc = initialElement.Loc;
            Add(initialElement);
        }

        public void Add(in T value)
        {
            _array.Add(value);
            _loc = Loc.Join(_loc, value.Loc);
        }

        public ImmutableArray<T> Finish()
        {
            return _array.DrainToImmutable();
        }

        public (ImmutableArray<T>, Loc) FinishWithLoc()
        {
            return (_array.DrainToImmutable(), _loc);
        }
    }
}
