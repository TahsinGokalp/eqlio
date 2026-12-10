using System.Text.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Ai;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Ai.Review;
using Xunit.Abstractions;

namespace Eqlio.Tests.Ai;

/// <summary>
/// The evaluation set of the AI review: hand-labelled good and bad examples in <c>tests/ai-review/cases.json</c>
/// (images in <c>tests/ai-review/images</c>). With a real model it measures how many items the review judges as a
/// person did, and records the result in <c>tests/ai-review/results.json</c>; a test fails while the latest recorded
/// result is for another version of the prompt, so a changed prompt is measured before it is kept.
/// </summary>
/// <remarks>
/// Run against a model with, for example:
/// <code>
/// EQLIO_EVAL_URL=http://localhost:11434/v1 EQLIO_EVAL_MODEL=qwen3:4b-instruct EQLIO_EVAL_VISION_MODEL=qwen2.5vl:3b \
/// EQLIO_EVAL_RECORD=1 dotnet test tests/Eqlio.Tests --filter "FullyQualifiedName~AiReviewEvaluation.Run"
/// </code>
/// <c>EQLIO_EVAL_PROTOCOL=anthropic</c> and <c>EQLIO_EVAL_KEY</c> select another provider; <c>EQLIO_EVAL_CASES</c>
/// (case id prefixes, comma-separated) runs some cases only, and is then never recorded. Without
/// <c>EQLIO_EVAL_URL</c> the run does nothing.
/// </remarks>
public sealed class AiReviewEvaluation(ITestOutputHelper output)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private static string Folder => Path.Combine(RepositoryRoot(), "tests", "ai-review");

    private sealed record Case(string Id, string Kind, string NoteLanguage, AiReviewContent Content, Dictionary<string, string> Labels);

    private static List<Case> Cases() =>
        JsonSerializer.Deserialize<List<Case>>(File.ReadAllText(Path.Combine(Folder, "cases.json")), Json)!;

    private static AiReviewKind KindOf(string name) => Enum.GetValues<AiReviewKind>().Single(k => AiReviewer.Name(k) == name);

    /// <summary>The label key of an item: its selector, or its number for a paragraph.</summary>
    private static string Key(AiReviewItem item) => item.Selector ?? item.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void Every_case_labels_each_item_it_sends_and_each_kind_has_good_and_bad_examples()
    {
        var cases = Cases();
        foreach (var kind in Enum.GetValues<AiReviewKind>())
        {
            var labels = cases.Where(c => KindOf(c.Kind) == kind).SelectMany(c => c.Labels.Values).ToList();
            Assert.Contains("good", labels);
            Assert.Contains("bad", labels);
        }

        foreach (var c in cases)
        {
            var items = AiReviewItems.For(KindOf(c.Kind), c.Content);
            Assert.Equal(c.Labels.Keys.Order(), items.Select(Key).Order());
            Assert.All(c.Labels.Values, label => Assert.Contains(label, new[] { "good", "bad" }));
            foreach (var item in items.Where(i => i.ImagePath is not null))
            {
                Assert.True(File.Exists(Path.Combine(Folder, "images", item.ImagePath!)), item.ImagePath);
            }
        }
    }

    [Fact]
    public void The_recorded_evaluation_is_for_the_current_prompt()
    {
        var results = JsonNode.Parse(File.ReadAllText(Path.Combine(Folder, "results.json")))!;
        var latest = results["runs"]!.AsArray().Last()!;
        Assert.True(
            latest["promptVersion"]!.GetValue<int>() == AiReviewPrompt.Version,
            $"The prompt is at version {AiReviewPrompt.Version}; run the evaluation with a real model and record it (see AiReviewEvaluation).");
        foreach (var kind in Enum.GetValues<AiReviewKind>())
        {
            Assert.NotNull(latest["kinds"]![AiReviewer.Name(kind)]);
        }
    }

    [Fact]
    public async Task Run()
    {
        var url = Environment.GetEnvironmentVariable("EQLIO_EVAL_URL");
        if (string.IsNullOrEmpty(url))
        {
            output.WriteLine("EQLIO_EVAL_URL is not set; nothing to evaluate.");
            return;
        }

        var protocol = AiProtocol.For(Environment.GetEnvironmentVariable("EQLIO_EVAL_PROTOCOL") == "anthropic"
            ? AiProviderKind.Anthropic
            : AiProviderKind.OpenAiCompatible);
        var endpoint = new AiEndpoint(url.TrimEnd('/'), Environment.GetEnvironmentVariable("EQLIO_EVAL_KEY"));
        var textModel = Environment.GetEnvironmentVariable("EQLIO_EVAL_MODEL") ?? throw new InvalidOperationException("Set EQLIO_EVAL_MODEL.");
        var visionModel = Environment.GetEnvironmentVariable("EQLIO_EVAL_VISION_MODEL");
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };

        var tallies = new Dictionary<AiReviewKind, Tally>();
        var details = new JsonArray();
        var only = Environment.GetEnvironmentVariable("EQLIO_EVAL_CASES")?.Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var c in Cases().Where(c => only is null || only.Any(prefix => c.Id.StartsWith(prefix, StringComparison.Ordinal))))
        {
            var kind = KindOf(c.Kind);
            var model = kind == AiReviewKind.AltText ? visionModel : textModel;
            if (model is null)
            {
                output.WriteLine($"{c.Id}: no model for {c.Kind}, skipped");
                continue;
            }

            var items = AiReviewItems.For(kind, c.Content);
            List<AiImage>? images = kind == AiReviewKind.AltText
                ? [.. items.Select(i => new AiImage("image/jpeg", File.ReadAllBytes(Path.Combine(Folder, "images", i.ImagePath!))))]
                : null;
            var pageLanguage = AltTextPrompt.PrimaryLanguage(c.Content.Language);
            var prompt = AiReviewPrompt.Build(kind, c.Content, items, pageLanguage, c.NoteLanguage, images);
            var started = DateTimeOffset.UtcNow;
            var answer = await protocol.CompleteAsync(http, endpoint, model, prompt, CancellationToken.None);
            var findings = AiReviewPrompt.Parse(answer.Text, items.Count);
            var tally = tallies.TryGetValue(kind, out var found) ? found : tallies[kind] = new Tally();
            tally.Requests++;
            tally.Seconds += (DateTimeOffset.UtcNow - started).TotalSeconds;
            if (findings is null)
            {
                tally.Unreadable++;
                output.WriteLine($"{c.Id}: unreadable answer: {answer.Text}");
            }

            var flagged = (findings ?? []).Select(f => Key(items[f.Item - 1])).ToHashSet();
            foreach (var item in items)
            {
                var bad = c.Labels[Key(item)] == "bad";
                var hit = flagged.Contains(Key(item));
                tally.Add(bad, hit);
                details.Add(new JsonObject
                {
                    ["case"] = c.Id,
                    ["item"] = Key(item),
                    ["label"] = c.Labels[Key(item)],
                    ["flagged"] = hit,
                    ["problem"] = findings?.FirstOrDefault(f => Key(items[f.Item - 1]) == Key(item))?.Problem,
                });
                output.WriteLine($"{c.Id} {Key(item)}: label {c.Labels[Key(item)]}, flagged {hit}");
            }
        }

        var run = new JsonObject
        {
            ["date"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["promptVersion"] = AiReviewPrompt.Version,
            ["protocol"] = Environment.GetEnvironmentVariable("EQLIO_EVAL_PROTOCOL") ?? "openAiCompatible",
            ["models"] = new JsonObject { ["text"] = textModel, ["vision"] = visionModel },
            ["kinds"] = new JsonObject(tallies.OrderBy(t => t.Key).Select(t => KeyValuePair.Create(AiReviewer.Name(t.Key), (JsonNode?)t.Value.ToJson()))),
            ["overall"] = tallies.Values.Aggregate(new Tally(), (sum, t) => sum.Plus(t)).ToJson(),
            ["items"] = details,
        };
        output.WriteLine(run.ToJsonString(Json));

        if (Environment.GetEnvironmentVariable("EQLIO_EVAL_RECORD") == "1" && only is null)
        {
            var path = Path.Combine(Folder, "results.json");
            var results = File.Exists(path) ? JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject() : new JsonObject { ["runs"] = new JsonArray() };
            results["runs"]!.AsArray().Add(run);
            await File.WriteAllTextAsync(path, results.ToJsonString(Json) + "\n");
        }
    }

    private sealed class Tally
    {
        public int TruePositives { get; set; }

        public int FalsePositives { get; set; }

        public int FalseNegatives { get; set; }

        public int TrueNegatives { get; set; }

        public int Requests { get; set; }

        public int Unreadable { get; set; }

        public double Seconds { get; set; }

        public void Add(bool bad, bool flagged)
        {
            if (bad && flagged)
            {
                TruePositives++;
            }
            else if (flagged)
            {
                FalsePositives++;
            }
            else if (bad)
            {
                FalseNegatives++;
            }
            else
            {
                TrueNegatives++;
            }
        }

        public Tally Plus(Tally other) => new()
        {
            TruePositives = TruePositives + other.TruePositives,
            FalsePositives = FalsePositives + other.FalsePositives,
            FalseNegatives = FalseNegatives + other.FalseNegatives,
            TrueNegatives = TrueNegatives + other.TrueNegatives,
            Requests = Requests + other.Requests,
            Unreadable = Unreadable + other.Unreadable,
            Seconds = Seconds + other.Seconds,
        };

        public JsonObject ToJson()
        {
            var items = TruePositives + FalsePositives + FalseNegatives + TrueNegatives;
            return new JsonObject
            {
                ["items"] = items,
                ["accuracy"] = Round(items == 0 ? 0 : (double)(TruePositives + TrueNegatives) / items),
                ["precision"] = Round(TruePositives + FalsePositives == 0 ? 0 : (double)TruePositives / (TruePositives + FalsePositives)),
                ["recall"] = Round(TruePositives + FalseNegatives == 0 ? 0 : (double)TruePositives / (TruePositives + FalseNegatives)),
                ["truePositives"] = TruePositives,
                ["falsePositives"] = FalsePositives,
                ["falseNegatives"] = FalseNegatives,
                ["trueNegatives"] = TrueNegatives,
                ["requests"] = Requests,
                ["unreadable"] = Unreadable,
                ["seconds"] = Math.Round(Seconds, 1),
            };
        }

        private static double Round(double value) => Math.Round(value, 3);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
