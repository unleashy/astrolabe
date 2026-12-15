using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Astrolabe.Core;

namespace Astrolabe.Tests;

public static class AstPrinter
{
    public static string ToDebugString(this Ast ast)
    {
        var sb = new StringBuilder();
        var core = new Core(sb);
        core.Visit(ast);
        return sb.ToString().Trim();
    }

    private sealed class Core(StringBuilder writer)
    {
        public StringBuilder Writer { get; } = writer;
        private string? _indentOverride = null;

        public void Visit(Ast ast, string indent = "")
        {
            var name = ast.GetType().Name;
            var props = ast
                .GetType()
                .GetProperties(
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly
                )
                .Where(p => p.CanRead)
                .Select(p => (p.Name, p.GetValue(ast)))
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToArray();

            Visit(name, props, ast.Loc, indent);
        }

        private void Visit(
            string name,
            (string Name, object? Value)[] props,
            Loc loc,
            string indent = ""
        )
        {
            AppendLine(indent, $"@ {name} (location: {loc})");

            for (var i = 0; i < props.Length; ++i) {
                var (propName, value) = props[i];
                var isLast = i == props.Length - 1;

                PrintProperty(propName, value, isLast, indent);
            }
        }

        private void PrintProperty(string name, object? value, bool isLast, string indent)
        {
            var pointer = isLast ? "└── " : "├── ";
            var continuation = isLast ? "    " : "│   ";

            switch (value) {
                case null: AppendLine(indent, $"{pointer}{name}: ∅"); break;
                case string s: AppendLine(indent, $"{pointer}{name}: {s.Escape()}"); break;
                case Loc loc: AppendLine(indent, $"{pointer}{name}: {loc}"); break;

                case Ast child: {
                    AppendLine(indent, $"{pointer}{name}:");
                    Visit(child, indent + continuation);
                    break;
                }

                case IEnumerable<Ast> children: {
                    PrintChildren(indent, children, name, pointer, continuation);
                    break;
                }

                case IEnumerable values: {
                    var e = values.Cast<object?>();
                    AppendLine(indent, $"{pointer}{name}: [{string.Join(", ", e)}]");
                    break;
                }

                default: {
                    AppendLine(indent, $"{pointer}{name}: {value}");
                    break;
                }
            }
        }

        private void PrintChildren(
            string indent,
            IEnumerable<Ast> children,
            string name,
            string pointer,
            string continuation
        )
        {
            if (children.TryGetNonEnumeratedCount(out var count)) {
                AppendLine(indent, $"{pointer}{name}: (count: {count})");
            }
            else {
                AppendLine(indent, $"{pointer}{name}:");
            }

            using var e = children.GetEnumerator();
            if (e.MoveNext()) {
                bool isLast;
                do {
                    var child = e.Current;
                    isLast = !e.MoveNext();

                    var childPointer = isLast ? "└── " : "├── ";
                    var childContinuation = isLast ? "    " : "│   ";

                    _indentOverride = indent + continuation + childPointer;
                    Visit(child, indent + continuation + childContinuation);
                } while (!isLast);
            }
        }

        private void AppendLine(string indent, string s)
        {
            Writer.AppendLine($"{EffectiveIndent(indent)}{s}");
            _indentOverride = null;
        }

        private void AppendLine(
            string indent,
            [InterpolatedStringHandlerArgument("", "indent")] ref IndentedHandler handler
        )
        {
            _ = indent;
            _ = handler;

            Writer.Append('\n');
            _indentOverride = null;
        }

        public string EffectiveIndent(string indent) => _indentOverride ?? indent;
    }

    [InterpolatedStringHandler]
    private struct IndentedHandler
    {
        private StringBuilder.AppendInterpolatedStringHandler _inner;

        public IndentedHandler(
            int literalLength,
            int formattedCount,
            Core core,
            string indent
        )
        {
            core.Writer.Append(core.EffectiveIndent(indent));
            _inner = new(literalLength, formattedCount, core.Writer);
        }

        public void AppendLiteral(string value) => _inner.AppendLiteral(value);
        public void AppendFormatted<T>(T value) => _inner.AppendFormatted(value);
        public void AppendFormatted(ReadOnlySpan<char> value) => _inner.AppendFormatted(value);
        public void AppendFormatted(string? value) => _inner.AppendFormatted(value);
    }
}
