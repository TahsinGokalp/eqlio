using System.Diagnostics;

namespace Eqlio.Tests.Cli;

/// <summary>
/// The built tool in its own process, with its own runtime settings: it runs with invariant globalization, which the
/// tests in this process do not, so code that needs culture data fails only here.
/// </summary>
public class CliProcessTests
{
    [Fact]
    public async Task The_tool_starts_with_invariant_globalization_and_checks_the_language()
    {
        var (exitCode, output) = await RunAsync("scan", "http://127.0.0.1:9/", "--lang", "ja");

        Assert.Equal(2, exitCode);
        Assert.Contains("--lang takes en, tr, de, fr, es, it, nl, pt, pl.", output);
        Assert.DoesNotContain("Exception", output);
    }

    [Fact]
    public async Task The_help_names_every_language()
    {
        var (exitCode, output) = await RunAsync("scan", "--help");

        Assert.Equal(0, exitCode);
        Assert.Contains("en (default), tr, de, fr, es, it, nl, pt or pl", output);
    }

    private static async Task<(int ExitCode, string Output)> RunAsync(params string[] args)
    {
        var tool = Path.Combine(AppContext.BaseDirectory, "eqlio.dll");
        var config = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "eqlio.runtimeconfig.json"));
        Assert.Contains("\"System.Globalization.Invariant\": true", config);

        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(tool);
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await process.WaitForExitAsync(timeout.Token);
        return (process.ExitCode, await stdout + await stderr);
    }
}
