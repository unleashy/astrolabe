using System.CommandLine;
using Astrolabe.Core;

var (maybeOptions, exitCode) = ParseCli(args);
if (maybeOptions is not var (input, output)) return exitCode;

var problems = new ProblemList();
var source = new Source(input.ToString(), File.ReadAllText(input.FullName));
var compiler = new Compiler(source, problems);

var code = compiler.Compile();
if (code is null) {
    PrintProblems();
    return 1;
}

File.WriteAllText(output.FullName, code);
return 0;

void PrintProblems()
{
    foreach (var problem in problems) {
        var humanLoc = problem.Loc.Humanise(source);
        Console.Error.WriteLine($"error({humanLoc}): {problem.Message} [{problem.Id}]");
    }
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
