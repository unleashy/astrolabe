using System.Collections.Immutable;
using System.CommandLine;
using Astrolabe.Core;

var (maybeOptions, exitCode) = ParseCli(args);
if (maybeOptions is not var (input, output)) return exitCode;

var problems = new ProblemList();
var source = new Source(input.ToString(), File.ReadAllText(input.FullName));
var parser = new Parser(source, new Lexer(source, problems), problems);

var root = parser.Parse();

if (PrintProblems()) return 1;

var resolvedRulesPerDecl =
    root.Declarations
        .Select(decl => (decl, ResolvedRule.FromMembers(decl.Members, problems)))
        .ToImmutableArray();

if (PrintProblems()) return 1;

foreach (var (decl, resolvedRules) in resolvedRulesPerDecl) {
    Console.WriteLine($"-- {decl.Name.Value} --");
    foreach (var rule in resolvedRules) {
        if (rule.Action.IsExpression) {
            Console.WriteLine($"{rule.Re} => {rule.Action.ActionCode}");
        }
        else {
            Console.WriteLine($"{rule.Re} {{ {rule.Action.ActionCode} }}");
        }
    }
}

return 0;

bool PrintProblems()
{
    foreach (var problem in problems) {
        var humanLoc = problem.Loc.Humanise(source);
        Console.Error.WriteLine($"error({humanLoc}): {problem.Message} [{problem.Id}]");
    }

    return problems.Count > 0;
}

static (Options?, int) ParseCli(string[] args)
{
    var inputArg = new Argument<FileInfo>("input") {
        Description = "Path to Astrolabe specification",
        Arity = ArgumentArity.ExactlyOne,
    };

    inputArg.Validators.Add(result => {
        var input = result.Tokens[0].Value;
        if (Directory.Exists(input)) {
            result.AddError($"Path is a directory: '{input}'");
        }
        else if (!File.Exists(input)) {
            result.AddError($"File does not exist: '{input}'");
        }
    });

    var outputOpt = new Option<FileInfo>("--output", "-o") {
        Description = "Path to output C# file. Defaults to the same as input, with .g.cs extension.",
        Required = false,
        Arity = ArgumentArity.ExactlyOne,
    };

    var root = new RootCommand("Astrolabe") {
        inputArg,
        outputOpt,
    };

    Options? options = null;
    root.SetAction(result => {
        var input = result.GetRequiredValue(inputArg);
        var output =
            result.GetValue(outputOpt) ??
            new FileInfo(Path.ChangeExtension(input.ToString(), ".g.cs"));

        options = new Options(input, output);
    });

    var result = root.Parse(args).Invoke();
    return (options, result);
}

internal readonly record struct Options(FileInfo Input, FileInfo Output);
