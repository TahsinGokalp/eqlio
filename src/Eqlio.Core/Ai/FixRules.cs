namespace Eqlio.Core.Ai;

/// <summary>What is known about a rule when its fix is checked or shown.</summary>
public static class FixRules
{
    /// <summary>
    /// Rules whose result depends on more than the element and its content: the page's styles, other elements or
    /// the document as a whole. The check page holds the element alone, so a fix passing there does not show the
    /// rule passes on the page.
    /// </summary>
    private static readonly HashSet<string> ContextRules = new(StringComparer.Ordinal)
    {
        "color-contrast",
        "color-contrast-enhanced",
        "link-in-text-block",
        "target-size",
        "avoid-inline-spacing",
        "css-orientation-lock",
        "scrollable-region-focusable",
        "heading-order",
        "page-has-heading-one",
        "p-as-heading",
        "bypass",
        "skip-link",
        "region",
        "landmark-banner-is-top-level",
        "landmark-complementary-is-top-level",
        "landmark-contentinfo-is-top-level",
        "landmark-main-is-top-level",
        "landmark-no-duplicate-banner",
        "landmark-no-duplicate-contentinfo",
        "landmark-no-duplicate-main",
        "landmark-one-main",
        "landmark-unique",
        "duplicate-id",
        "duplicate-id-active",
        "duplicate-id-aria",
        "aria-required-parent",
        "aria-required-children",
        "list",
        "listitem",
        "definition-list",
        "dlitem",
        "td-headers-attr",
        "th-has-data-cells",
        "td-has-header",
        "table-duplicate-name",
        "identical-links-same-purpose",
        "document-title",
        "meta-viewport",
        "meta-viewport-large",
        "meta-refresh",
        "meta-refresh-no-exceptions",
        "frame-focusable-content",
        "frame-tested",
        "frame-title-unique",
        "aria-hidden-body",
        "presentation-role-conflict",
        "focus-order-semantics",
    };

    /// <summary>
    /// Rules whose fix needs words only a person can choose: a text alternative, a name, a label or a language.
    /// A model can only guess them from the markup, so these fixes are drafts that a person has to approve.
    /// </summary>
    private static readonly HashSet<string> MeaningRules = new(StringComparer.Ordinal)
    {
        "image-alt",
        "input-image-alt",
        "area-alt",
        "object-alt",
        "svg-img-alt",
        "role-img-alt",
        "image-redundant-alt",
        "video-caption",
        "audio-caption",
        "button-name",
        "input-button-name",
        "link-name",
        "label",
        "label-title-only",
        "select-name",
        "summary-name",
        "frame-title",
        "document-title",
        "empty-heading",
        "empty-table-header",
        "html-has-lang",
        "html-lang-valid",
        "html-xml-lang-mismatch",
        "valid-lang",
        "aria-command-name",
        "aria-dialog-name",
        "aria-input-field-name",
        "aria-meter-name",
        "aria-progressbar-name",
        "aria-text",
        "aria-toggle-field-name",
        "aria-tooltip-name",
        "aria-treeitem-name",
        "label-content-name-mismatch",
        "identical-links-same-purpose",
    };

    /// <summary>Whether checking the element alone can show the rule passes.</summary>
    public static bool DependsOnContext(string ruleId) => ContextRules.Contains(ruleId);

    /// <summary>Whether a fix for the rule needs wording a person has to approve.</summary>
    public static bool NeedsMeaning(string ruleId) => MeaningRules.Contains(ruleId);
}
