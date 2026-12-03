using Eqlio.Core.Ai;

namespace Eqlio.Tests.Ai;

/// <summary>Reading a model's answer to a fix request.</summary>
public sealed class FixPromptTests
{
    [Fact]
    public void An_answer_in_the_format_is_read()
    {
        var answer = FixPrompt.Parse("<fixed_html>\n<button aria-label=\"Close\"></button>\n</fixed_html>\n<reason>\nAdded a name.\n</reason>\n<needs_review>no</needs_review>");
        Assert.Equal(new FixAnswer("<button aria-label=\"Close\"></button>", "Added a name.", false), answer);
    }

    [Fact]
    public void Code_fences_and_a_missing_review_flag_are_handled()
    {
        var answer = FixPrompt.Parse("<fixed_html>\n```html\n<img src=\"a.png\" alt=\"\">\n```\n</fixed_html>\n<reason>Decorative.</reason>");
        Assert.Equal("<img src=\"a.png\" alt=\"\">", answer!.Html);
        Assert.True(answer.NeedsReview);
    }

    [Fact]
    public void An_answer_that_starts_with_the_element_without_its_tags_is_read()
    {
        // As a small model answered when asked in German.
        var answer = FixPrompt.Parse("<select aria-label=\"Wählen Sie eine Option\">\n</select>\n\n<reason>\nIch habe ein aria-label hinzugefügt.\n</reason>\n<needs_review>no</needs_review>");
        Assert.Equal("<select aria-label=\"Wählen Sie eine Option\">\n</select>", answer!.Html);
        Assert.Equal("Ich habe ein aria-label hinzugefügt.", answer.Rationale);
    }

    [Theory]
    [InlineData("I cannot help with that.")]
    [InlineData("<fixed_html>\n\n</fixed_html>")]
    [InlineData("Sure! <reason>No change needed.</reason>")]
    [InlineData("<fixed_html><button>")]
    public void An_answer_without_a_fix_is_refused(string text) => Assert.Null(FixPrompt.Parse(text));
}
