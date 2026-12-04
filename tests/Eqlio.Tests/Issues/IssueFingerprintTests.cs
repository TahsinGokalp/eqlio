using Eqlio.Core.Issues;

namespace Eqlio.Tests.Issues;

public sealed class IssueFingerprintTests
{
    private static string Of(string? path, string? html, string rule = "image-alt") =>
        IssueFingerprint.Compute(rule, path, html).Fingerprint;

    [Fact]
    public void The_fingerprint_is_a_sha256_in_hexadecimal()
    {
        var fingerprint = Of("html > body > img", "<img src=\"/a.png\">");
        Assert.Equal(64, fingerprint.Length);
        Assert.Matches("^[0-9a-f]{64}$", fingerprint);
        Assert.Equal(fingerprint, Of("html > body > img", "<img src=\"/a.png\">"));
    }

    [Theory]
    [InlineData("#header-8f14e45f > a > img", "#header-1c383cd3 > a > img")]
    [InlineData("#ember482 > img", "#ember1077 > img")]
    [InlineData("#\\:r1\\: > img", "#\\:r7\\: > img")]
    [InlineData(".css-1x2abc > img", ".css-9q8zyx > img")]
    [InlineData("div[data-reactid=\"12\"] > img", "div[data-reactid=\"7\"] > img")]
    public void Generated_ids_classes_and_attribute_values_do_not_change_it(string one, string other)
    {
        Assert.Equal(Of(one, "<img>"), Of(other, "<img>"));
    }

    [Theory]
    [InlineData("html > body > header:nth-child(1) > a:nth-child(1) > img", "html > body > header:nth-child(1) > a:nth-child(2) > img")]
    [InlineData("ul > li:nth-child(3) > a", "ul > li:nth-child(5) > a")]
    [InlineData("ul > li:nth-of-type(2) > a", "ul > li:first-child > a")]
    [InlineData("ul > li:last-child > a", "ul > li:nth-last-child(2) > a")]
    public void Position_numbers_do_not_change_it(string one, string other)
    {
        Assert.Equal(Of(one, "<a href=\"/x\">"), Of(other, "<a href=\"/x\">"));
    }

    [Fact]
    public void Text_and_text_attributes_do_not_change_it()
    {
        Assert.Equal(
            Of("main > p > a", "<a href=\"/offers\" title=\"Today only\" aria-label=\"See 3 offers\">3 offers today</a>"),
            Of("main > p > a", "<a href=\"/offers\" title=\"Last day\" aria-label=\"See 5 offers\">5 offers, last day</a>"));
    }

    [Fact]
    public void State_inline_styles_and_data_attributes_do_not_change_it()
    {
        Assert.Equal(
            Of("nav > a", "<a href=\"/about\" class=\"link active\" aria-current=\"page\" style=\"color:red\" data-track=\"17\" id=\"l-9\">"),
            Of("nav > a", "<a href=\"/about\" class=\"link\" id=\"l-12\">"));
    }

    [Fact]
    public void Query_strings_fragments_and_build_hashes_in_addresses_do_not_change_it()
    {
        Assert.Equal(Of("header > img", "<img src=\"/logo.png?v=3\">"), Of("header > img", "<img src=\"/logo.png?v=4#x\">"));
        Assert.Equal(Of("header > img", "<img src=\"/static/logo.3f2a1b9c.png\">"), Of("header > img", "<img src=\"/static/logo.77d0e1aa.png\">"));
        Assert.Equal(
            Of("header > img", "<img src=\"/media/0f8fad5b-d9cb-469f-a165-70867728950e/logo.png\">"),
            Of("header > img", "<img src=\"/media/7c9e6679-7425-40de-944b-e07fc1f90ae7/logo.png\">"));
    }

    [Fact]
    public void A_different_element_has_a_different_fingerprint()
    {
        // Another place in the document.
        Assert.NotEqual(Of("html > body > header > a > img", "<img src=\"/logo.png\">"), Of("html > body > footer > a > img", "<img src=\"/logo.png\">"));
        // Another image at the same place.
        Assert.NotEqual(Of("main > p > img", "<img src=\"/photos/1.png\">"), Of("main > p > img", "<img src=\"/photos/2.png\">"));
        // Another kind of element.
        Assert.NotEqual(Of("form > input", "<input type=\"text\" name=\"q\">"), Of("form > input", "<input type=\"email\" name=\"q\">"));
        Assert.NotEqual(Of("form > input", "<input name=\"q\">"), Of("form > input", "<input name=\"email\">"));
    }

    [Fact]
    public void Another_rule_has_a_different_fingerprint()
    {
        Assert.NotEqual(Of("main > a", "<a href=\"/\">", "link-name"), Of("main > a", "<a href=\"/\">", "color-contrast"));
    }

    [Fact]
    public void The_finding_type_is_not_part_of_the_signature()
    {
        // An element the engine could not decide on and later finds failing is the same issue.
        Assert.Equal("color-contrast\nmain > a\n<a href=\"/\">", IssueFingerprint.Signature("color-contrast", "main > a", "<a href=\"/\">"));
    }

    [Fact]
    public void Selectors_inside_frames_and_shadow_roots_keep_each_part()
    {
        Assert.Equal("iframe | main > img", IssueFingerprint.NormalizeSelector("[\"iframe:nth-child(2)\",\"main > img:nth-of-type(1)\"]"));
        Assert.Equal("my-widget | button", IssueFingerprint.NormalizeSelector("[[\"my-widget\",\"button\"]]"));
        Assert.Equal("[role=\"banner\"] > img", IssueFingerprint.NormalizeSelector("[role=\"banner\"] > img"));
    }

    [Theory]
    [InlineData("menu-item-123", "menu-item-*")]
    [InlineData("ember482", "*")]
    [InlineData("site-header", "site-header")]
    [InlineData("\\31 23", "*")]
    [InlineData("col_md_6", "col_md_*")]
    public void Generated_parts_of_names_are_replaced(string name, string expected)
    {
        Assert.Equal(expected, IssueFingerprint.NormalizeName(name));
    }

    [Fact]
    public void The_html_skeleton_keeps_tags_and_identifying_attributes_only()
    {
        Assert.Equal(
            "<a href=\"/shop\"><img src=\"/i/cart.png\">",
            IssueFingerprint.HtmlSkeleton("<a HREF='/shop?ref=nav' class=\"x\" id=\"n-3\"><!-- cart --><img alt=\"Cart (2)\" src=\"/i/cart.png\"> Cart (2)</a>"));
        Assert.Equal("<button type=\"submit\">", IssueFingerprint.HtmlSkeleton("<button type=\"SUBMIT\" disabled>Send</button>"));
        // Markup the engine cut short still gives a skeleton.
        Assert.Equal("<div role=\"navigation\"><ul><li>", IssueFingerprint.HtmlSkeleton("<div role=\"navigation\"><ul><li cla"));
        Assert.Equal(string.Empty, IssueFingerprint.HtmlSkeleton(null));
    }
}
