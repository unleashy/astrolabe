using System.CommandLine;

var (maybeOptions, exitCode) = ParseCli(args);
if (maybeOptions is not {} options) return exitCode;

Console.WriteLine(options);

return 0;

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
