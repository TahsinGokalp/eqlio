using System.Text.Json;
using Eqlio.Core.Scans;

namespace Eqlio.Tests.Scanning;

public class ScanProblemTests
{
    public static TheoryData<string> Codes => [.. ScanProblemCode.All];

    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_code_has_an_english_message(string code)
    {
        var problem = ScanProblem.Of(code, ("host", "h"), ("address", "a"), ("setting", "s"), ("seconds", 1), ("detail", "d"),
            ("status", 500), ("type", "t"), ("url", "u"), ("count", 2));

        Assert.DoesNotContain("Unknown problem", problem.Message);
        Assert.NotEmpty(problem.Message);
    }

    [Fact]
    public void Values_fill_the_english_message()
    {
        Assert.Equal(
            "app.example (10.0.0.5) is a private or internal network address and cannot be scanned. " +
            "An administrator can allow it with the Scanner:AllowedPrivateTargets setting.",
            ScanProblem.Of(ScanProblemCode.PrivateAddress, ("host", "app.example"), ("address", "10.0.0.5"), ("setting", "Scanner:AllowedPrivateTargets")).Message);
        Assert.Equal(
            "10.0.0.5 is a private or internal network address and cannot be scanned. An administrator can allow it with the X setting.",
            ScanProblem.Of(ScanProblemCode.PrivateAddress, ("host", "10.0.0.5"), ("address", ""), ("setting", "X")).Message);
        Assert.Equal("The page did not finish loading within 45 seconds.", ScanProblem.Of(ScanProblemCode.Timeout, ("seconds", 45)).Message);
    }

    [Fact]
    public void An_unknown_code_falls_back_to_its_detail()
    {
        Assert.Equal("Something odd.", ScanProblem.Of("later", ("detail", "Something odd.")).Message);
        Assert.Equal("Unknown problem (later).", ScanProblem.Of("later").Message);
    }

    [Fact]
    public void A_problem_is_stored_as_code_and_values()
    {
        var json = JsonSerializer.Serialize(ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", 404)), JsonSerializerOptions.Web);

        Assert.Equal("""{"code":"httpStatus","args":{"status":"404"}}""", json);
        var read = JsonSerializer.Deserialize<ScanProblem>(json, JsonSerializerOptions.Web)!;
        Assert.Equal("The page answered with HTTP status 404.", read.Message);
    }

    /// <summary>The web interface shows each code in English, Turkish and German.</summary>
    [Theory]
    [InlineData("en")]
    [InlineData("tr")]
    [InlineData("de")]
    public void Every_code_is_translated_in_the_web_interface(string language)
    {
        var path = Path.Combine(RepositoryRoot(), "web", "src", "locales", language, "results.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var problems = document.RootElement.GetProperty("problem");

        Assert.All(ScanProblemCode.All, code => Assert.True(problems.TryGetProperty(code, out _), $"{language}: results.problem.{code}"));
        Assert.True(problems.TryGetProperty("unknown", out _));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
