namespace Eqlio.Core.Audits.France;

/// <summary>What one criterion adds up to over the sample, in the RGAA's terms.</summary>
public enum RgaaStatus
{
    /// <summary>Conforme: met on at least one page and not failed on any.</summary>
    Conforming,

    /// <summary>Non conforme: failed on at least one page.</summary>
    NonConforming,

    /// <summary>Non applicable: not applicable on every page.</summary>
    NotApplicable,

    /// <summary>Non testé: not failed or met anywhere, and still open on a page.</summary>
    NotTested,
}

/// <summary>The rate of one page of the sample: its met criteria over its applicable ones.</summary>
/// <param name="Rate">Between 0 and 1; null when no criterion applies to the page.</param>
public sealed record RgaaPageRate(string Url, int Conforming, int NonConforming, int NotApplicable, int NotTested, decimal? Rate);

/// <summary>The RGAA rates of an audit.</summary>
/// <param name="Statuses">Each criterion's status over the sample, by its key (<c>RGAA-1.1</c>).</param>
/// <param name="OpenCells">How many results (criterion and page) are still open; the rates wait for every one.</param>
/// <param name="Percentage">
/// The share of criteria met (pourcentage de critères respectés): met criteria over applicable ones, from 0 to 100,
/// not rounded; null while a result is open or when no criterion applies.
/// </param>
/// <param name="Average">
/// The average rate of the online service (taux moyen de conformité): the mean of the pages' rates, from 0 to 100,
/// rounded to one decimal as the referential's audit grid does; null while a result is open or when no criterion
/// applies to any page.
/// </param>
public sealed record RgaaRates(
    IReadOnlyDictionary<string, RgaaStatus> Statuses,
    IReadOnlyList<RgaaPageRate> Pages,
    int OpenCells,
    decimal? Percentage,
    decimal? Average)
{
    public int Conforming => Statuses.Values.Count(s => s == RgaaStatus.Conforming);

    public int NonConforming => Statuses.Values.Count(s => s == RgaaStatus.NonConforming);

    public int NotApplicable => Statuses.Values.Count(s => s == RgaaStatus.NotApplicable);

    public int NotTested => Statuses.Values.Count(s => s == RgaaStatus.NotTested);

    /// <summary>Whether every result is in, so the rates can be given.</summary>
    public bool Complete => OpenCells == 0;
}

/// <summary>
/// The conformance rates of an audit under the RGAA, computed as the referential's method and its audit grid
/// (grille d'audit) compute them (see <c>docs/rgaa.md</c>).
/// </summary>
/// <remarks>
/// The grid gives each criterion a status per page: C (met), NC (failed), NA (not applicable) or NT (not tested). Over
/// the sample, a criterion is NC when it failed on any page, otherwise C when it was met on any page, otherwise NT when
/// a page is still open, otherwise NA. The share of criteria met is C over C + NC. A page's rate is its C over its
/// C + NC, and a page where no criterion applies has none; the average rate is the mean of the pages' rates, rounded to
/// one decimal. Neither rate is given while any page still has a criterion not tested.
/// </remarks>
public static class RgaaRateCalculator
{
    /// <summary>A page's result for a criterion as the grid writes it.</summary>
    public static RgaaStatus Cell(AuditOutcome outcome) => outcome switch
    {
        AuditOutcome.Pass => RgaaStatus.Conforming,
        AuditOutcome.Fail => RgaaStatus.NonConforming,
        AuditOutcome.NotApplicable => RgaaStatus.NotApplicable,
        _ => RgaaStatus.NotTested,
    };

    /// <summary>A criterion's status over the sample from its pages' cells.</summary>
    public static RgaaStatus Overall(IEnumerable<RgaaStatus> cells)
    {
        var list = cells as IReadOnlyCollection<RgaaStatus> ?? [.. cells];
        return list.Contains(RgaaStatus.NonConforming) ? RgaaStatus.NonConforming
            : list.Contains(RgaaStatus.Conforming) ? RgaaStatus.Conforming
            : list.Contains(RgaaStatus.NotTested) || list.Count == 0 ? RgaaStatus.NotTested
            : RgaaStatus.NotApplicable;
    }

    /// <summary>The rates of a grid: for each page (by its address), its cells by criterion key.</summary>
    /// <param name="criteria">The criteria's keys, in order; a page without a cell for one counts it as not tested.</param>
    /// <param name="pages">The pages of the sample, in order, with their cells.</param>
    public static RgaaRates Compute(
        IReadOnlyList<string> criteria, IReadOnlyList<(string Url, IReadOnlyDictionary<string, RgaaStatus> Cells)> pages)
    {
        var statuses = criteria.ToDictionary(
            c => c,
            c => Overall(pages.Select(p => p.Cells.TryGetValue(c, out var cell) ? cell : RgaaStatus.NotTested)),
            StringComparer.Ordinal);

        var pageRates = pages.Select(p =>
        {
            var cells = criteria.Select(c => p.Cells.TryGetValue(c, out var cell) ? cell : RgaaStatus.NotTested).ToList();
            var met = cells.Count(c => c == RgaaStatus.Conforming);
            var failed = cells.Count(c => c == RgaaStatus.NonConforming);
            return new RgaaPageRate(
                p.Url,
                met,
                failed,
                cells.Count(c => c == RgaaStatus.NotApplicable),
                cells.Count(c => c == RgaaStatus.NotTested),
                met + failed == 0 ? null : (decimal)met / (met + failed));
        }).ToList();

        var open = pageRates.Sum(p => p.NotTested);
        decimal? percentage = null;
        decimal? average = null;
        if (open == 0 && pages.Count > 0)
        {
            var met = statuses.Values.Count(s => s == RgaaStatus.Conforming);
            var failed = statuses.Values.Count(s => s == RgaaStatus.NonConforming);
            percentage = met + failed == 0 ? null : (decimal)met * 100 / (met + failed);
            var rated = pageRates.Where(p => p.Rate is not null).Select(p => p.Rate!.Value).ToList();
            average = rated.Count == 0 ? null : Math.Round(rated.Average() * 100, 1, MidpointRounding.AwayFromZero);
        }

        return new RgaaRates(statuses, pageRates, pages.Count == 0 ? criteria.Count : open, percentage, average);
    }

    /// <summary>
    /// The rates of an audit from its results. A page's cell is the page's own result for the criterion, or the result
    /// given for the whole criterion when the page has none. An audit without sample pages counts as one page holding
    /// the results of the whole criteria.
    /// </summary>
    /// <param name="own">The results given for whole criteria, by key.</param>
    /// <param name="pages">The sample's pages, in order, with their results by criterion key.</param>
    public static RgaaRates ForAudit(
        IReadOnlyList<string> criteria,
        IReadOnlyDictionary<string, AuditOutcome> own,
        IReadOnlyList<(string Url, IReadOnlyDictionary<string, AuditOutcome> Results)> pages)
    {
        var grid = pages.Count == 0
            ? [(string.Empty, Cells(criteria, own, null))]
            : pages.Select(p => (p.Url, Cells(criteria, own, p.Results))).ToList();
        return Compute(criteria, grid);
    }

    private static IReadOnlyDictionary<string, RgaaStatus> Cells(
        IReadOnlyList<string> criteria, IReadOnlyDictionary<string, AuditOutcome> own, IReadOnlyDictionary<string, AuditOutcome>? page) =>
        criteria.ToDictionary(
            c => c,
            c => Cell(page is not null && page.TryGetValue(c, out var result) && result != AuditOutcome.NotChecked
                ? result
                : own.GetValueOrDefault(c, AuditOutcome.NotChecked)),
            StringComparer.Ordinal);
}
