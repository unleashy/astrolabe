using System.Runtime.CompilerServices;
using System.Text;

namespace Astrolabe.Tests;

public static class Snapshot
{
    public static void Matches(
        string input,
        [CallerFilePath] string path = "",
        [CallerMemberName] string name = ""
    )
    {
        var className = Path.GetFileNameWithoutExtension(path);
        if (className.EndsWith("Tests")) {
            className = className[.. ^5];
        }

        var snapName = Path.Join(className, $"{name}.txt");
        var snapPath = Path.Join(Path.GetDirectoryName(path), "Snapshots", snapName);
        var mismatchPath = Path.Join(Path.GetDirectoryName(path), "Mismatches", snapName);

        if (File.Exists(snapPath)) {
            AssertSnapshot(input, snapName, snapPath, mismatchPath);
        }
        else {
            CreateSnapshot(input, snapName, mismatchPath);
        }
    }

    private static void CreateSnapshot(string input, string snapName, string mismatchPath)
    {
        if (File.Exists(mismatchPath)) {
            WriteSnapshot(mismatchPath, input);
            Assert.Fail($"[Snapshot] No verified snapshot for {snapName}; replaced in Mismatches");
        }
        else {
            WriteSnapshot(mismatchPath, input);
            Assert.Fail($"[Snapshot] Created {snapName} in Mismatches");
        }
    }

    private static void AssertSnapshot(
        string input,
        string snapName,
        string snapPath,
        string mismatchPath
    )
    {
        var actual = File.ReadAllText(snapPath, Encoding.UTF8);

        try {
            Assert.That(
                input,
                Is.EqualTo(actual),
                message: $"[Snapshot] Expected match at {snapName}"
            );
        }
        catch (AssertionException) {
            WriteSnapshot(mismatchPath, input);
            throw;
        }
    }

    private static void WriteSnapshot(string path, string body)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, body, Encoding.UTF8);
    }
}
