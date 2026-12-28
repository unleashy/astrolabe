using System.Runtime.CompilerServices;
using System.Text;
using Astrolabe.Core;
using CliWrap;
using CliWrap.Buffered;

namespace Astrolabe.Tests;

[Parallelizable(ParallelScope.Children)]
public class E2ETests
{
    [Test]
    public async Task Simple()
    {
        Snapshot.Matches(await E2E(
            """
            public lexer Lexer(int)
            {
                "a" => 1;
                "b" => 2;
                any => 3;
            }
            """,
            inputs: ["", "a", "b", "abcabc"]
        ));
    }

    [Test]
    public async Task Skipping()
    {
        Snapshot.Matches(await E2E(
            """
            public lexer Lexer(string)
            {
                [a-z]+ => text.ToString();
                " "+   => Skip();
            }
            """,
            inputs: ["foo bar", "bread   eggs         ham"]
        ));
    }

    private static async Task<string> E2E(
        string code,
        string[] inputs,
        [CallerMemberName] string name = ""
    )
    {
        var (output, error) = await RunCli(code);
        if (error.Length > 0) {
            return $"!!!\n{error}";
        }

        var runner = InjectRunner(output);
        var path = Path.Join(Path.GetTempPath(), $"astrolabe-e2e-{name}.cs");
        await File.WriteAllTextAsync(path, runner);

        var result = new StringBuilder();
        foreach (var input in inputs) {
            result.AppendLine($"--- {input.Escape()} ---");
            result.AppendLine(await RunRunner(path, input));
        }

        File.Delete(path);
        return result.ToString();
    }

    private static string InjectRunner(string s)
    {
        // for a C# file based app we need to put statements right above the first declaration
        var i = s.IndexOf("public", StringComparison.Ordinal);
        return s.Insert(
            i,
            """
            var input = Console.In.ReadToEnd().Trim();
            foreach (var token in new Lexer(input)) {
                Console.WriteLine(token);
            }
            """ + "\n\n"
        );
    }

    private static async Task<(string Output, string Error)> RunCli(
        string input,
        [CallerFilePath] string path = ""
    )
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var projectFolder = new DirectoryInfo(Path.GetDirectoryName(path)!).Parent!.FullName;
        var result = await Cli.Wrap("dotnet")
            .WithArguments(["run", "--project", "Astrolabe", "--verbosity", "quiet", "--", "-"])
            .WithWorkingDirectory(projectFolder)
            .WithValidation(CommandResultValidation.None)
            .WithStandardInputPipe(PipeSource.FromString(input))
            .ExecuteBufferedAsync(cts.Token);

        return (result.StandardOutput, result.StandardError);
    }

    private static async Task<string> RunRunner(string path, string input)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var result = await Cli.Wrap("dotnet")
            .WithArguments(["run", "--file", path])
            .WithStandardInputPipe(PipeSource.FromString(input))
            .ExecuteBufferedAsync(cts.Token);

        return result.StandardOutput;
    }
}
