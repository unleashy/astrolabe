using System.CommandLine;
using Astrolabe.Core;

var (maybeOptions, exitCode) = ParseCli(args);
if (maybeOptions is not var (input, output)) return exitCode;

var problems = new ProblemList();
var source = new Source(input?.ToString() ?? "-", Read(input));
var compiler = new Compiler(source, problems);

var code = compiler.Compile();
if (code is null) {
    PrintProblems();
    return 1;
}

Write(output, code);
return 0;

static string Read(FileInfo? input)
{
    return input is not null ? File.ReadAllText(input.FullName) : Console.In.ReadToEnd();
}

static void Write(FileInfo? output, string code)
{
    if (output is not null) {
        File.WriteAllText(output.FullName, code);
    }
    else {
        Console.Out.WriteLine(code);
    }
}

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
        Description = "Path to Astrolabe specification. Use - to read from standard input.",
        Arity = ArgumentArity.ExactlyOne,
    };

    inputArg.Validators.Add(result => {
        var input = result.Tokens[0].Value;
        if (Directory.Exists(input)) {
            result.AddError($"Path is a directory: '{input}'");
        }
        else if (!(File.Exists(input) || input == "-")) {
            result.AddError($"File does not exist: '{input}'");
        }
    });

    var outputOpt = new Option<FileInfo>("--output", "-o") {
        Description = "Path to output C# file. If not given, writes to standard output.",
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
        if (input.ToString() == "-") input = null;

        var output = result.GetValue(outputOpt);

        options = new Options(input, output);
    });

    var result = root.Parse(args).Invoke();
    return (options, result);
}

internal readonly record struct Options(FileInfo? Input, FileInfo? Output);
