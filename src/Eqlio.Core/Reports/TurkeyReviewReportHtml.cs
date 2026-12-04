using System.Globalization;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;

namespace Eqlio.Core.Reports;

/// <summary>
/// Writes the review report of an audit against the Turkish Level A checklist as one self-contained HTML file in
/// Turkish, in the style of the other reports. The ministry has not yet published the report layout (it is to come with
/// its monitoring plan), so the layout is Eqlio's own and lives in this class alone, to be replaced in one place when
/// the official one appears. The report says it is the institution's own review; it carries no logo and no statement
/// of conformance. Question texts are Eqlio's summaries; the report links to the ministry's document for the official
/// wording. Everything entered by a person or taken from the site is encoded as text.
/// </summary>
public static class TurkeyReviewReportHtml
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static RenderedReport Render(TurkeyReview review, DateTimeOffset createdAt)
    {
        var text = ReportText.For("tr");
        var writer = new ReportHtml.Writer();
        var subject = review.Platform == AuditPlatform.Mobile ? "Mobil Uygulama" : "Web Sitesi";
        var title = $"{subject} Erişilebilirlik İnceleme Raporu: {review.Institution ?? review.ProjectName}";

        writer.Raw("<!DOCTYPE html>\n<html lang=\"tr\">\n<head>\n<meta charset=\"utf-8\">\n");
        writer.Raw("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        writer.Raw("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'\">\n");
        writer.Raw("<meta name=\"generator\" content=\"Eqlio\">\n");
        writer.Raw("<title>").Text(title).Raw("</title>\n<style>").Raw(ReportHtml.Style).Raw(Style).Raw("</style>\n</head>\n<body>\n<main>\n");

        writer.Raw("<h1>").Text(title).Raw("</h1>\n");
        writer.Raw("<p class=\"subtitle\">").Text($"{review.Source.Title} ({review.Source.Version}) ile yapılan inceleme, {Day(review.Date)}")
            .Raw("</p>\n");
        // Borders are drawn on tagged elements (paragraphs, lists); a border on a div is printed as untagged content.
        writer.Raw("<p class=\"notice\">").Text(OwnReview).Raw("</p>\n<p class=\"notice\">").Text(LayoutNote).Raw("</p>\n");

        writer.Raw("<nav aria-labelledby=\"contents\">\n<h2 id=\"contents\">İçindekiler</h2>\n<ol>\n");
        foreach (var (id, heading) in Sections)
        {
            writer.Raw("<li>").Link("#" + id, heading).Raw("</li>\n");
        }

        writer.Raw("</ol>\n</nav>\n");

        Details(writer, review, subject, createdAt, text);
        Commission(writer, review);
        Scope(writer, review);
        Stages(writer, review, text);
        Summary(writer, review);
        Answers(writer, review);
        NotMet(writer, review);
        Method(writer, review);

        writer.Raw("</main>\n<footer>\n<p>").Text(text["generatedBy"]).Raw(" ").Text(OwnReview).Raw("</p>\n");
        writer.Raw("<p>").Text(text["wcagCopyright"]).Raw("</p>\n</footer>\n</body>\n</html>\n");
        return new RenderedReport(writer.ToString(), title, writer.Links);
    }

    private const string OwnReview =
        "Bu rapor, kurumun kendi inceleme komisyonunun yaptığı incelemenin kaydıdır. Bakanlık değerlendirmesi, " +
        "erişilebilirlik logosu başvurusunun sonucu ya da uygunluk belgesi değildir.";

    private const string LayoutNote =
        "Bakanlığın İzleme Planı'ndaki inceleme raporu biçimi henüz yayımlanmamıştır; bu düzen, biçim yayımlandığında güncellenecektir.";

    private static readonly (string Id, string Heading)[] Sections =
    [
        ("details", "1. Kurum ve inceleme bilgileri"),
        ("commission", "2. İnceleme komisyonu"),
        ("scope", "3. Kapsam ve örneklem"),
        ("stages", "4. Test aşamaları"),
        ("summary", "5. Özet"),
        ("answers", "6. Başarı kriterlerine göre yanıtlar"),
        ("not-met", "7. Karşılanmayan koşullar"),
        ("method", "8. Yöntem ve sınırlar"),
    ];

    private static void Details(ReportHtml.Writer writer, TurkeyReview review, string subject, DateTimeOffset createdAt, ReportText text)
    {
        Open(writer, 0);
        writer.Raw("<dl class=\"facts\">\n");
        Fact(writer, "Kurum", review.Institution ?? "Belirtilmedi");
        Fact(writer, "İncelenen", subject);
        Fact(writer, "Adres", review.SiteUrl);
        Fact(writer, "Proje", review.ProjectName);
        Fact(writer, "İnceleme", review.AuditName);
        Fact(writer, "İnceleme tarihi", Day(review.Date));
        Fact(writer, "Hazırlayan", review.Auditor ?? "Belirtilmedi");
        Fact(writer, "Durum", review.AuditStatus switch
        {
            AuditStatus.Completed => "Tamamlandı",
            AuditStatus.InProgress => "Sürüyor",
            _ => "Taslak",
        });
        Fact(writer, "Kilitlendi", review.LockedAt is { } locked ? text.Date(locked) : "Hayır; sonuçlar rapordan sonra değişmiş olabilir");
        writer.Raw("<dt>Kontrol listesi</dt><dd>").Text($"{review.Source.Title}, sürüm {review.Source.Version} ({review.Source.Publisher}, belge tarihi {Day(review.Source.DocumentDate)})")
            .Raw("<br>").Link(review.Source.SourceUrl, "Resmî metin için Bakanlığın belgesine bakınız").Raw("</dd>\n");
        Fact(writer, "Ölçüt", "WCAG 2.2, A düzeyi");
        Fact(writer, "Rapor tarihi", text.Date(createdAt));
        writer.Raw("</dl>\n</section>\n");
    }

    private static void Commission(ReportHtml.Writer writer, TurkeyReview review)
    {
        Open(writer, 1);
        writer.Raw("<p>Yönerge, inceleme komisyonunun en az biri web siteleri ve mobil uygulamalardan sorumlu birimde çalışan en az üç personelden oluşmasını ister.</p>\n");
        if (review.Commission.Count == 0)
        {
            writer.Raw("<p>Komisyon üyesi kaydedilmedi.</p>\n");
        }
        else
        {
            writer.Raw("<table>\n<caption>Komisyon üyeleri</caption>\n<thead>\n<tr><th scope=\"col\">Ad soyad</th><th scope=\"col\">Unvan</th>")
                .Raw("<th scope=\"col\">Birim</th><th scope=\"col\">Web/mobil biriminden</th></tr>\n</thead>\n<tbody>\n");
            foreach (var member in review.Commission)
            {
                writer.Raw("<tr><th scope=\"row\">").Text(member.Name).Raw("</th><td>").Text(member.Title ?? "–").Raw("</td><td>")
                    .Text(member.Unit ?? "–").Raw("</td><td>").Text(member.WebMobileUnit ? "Evet" : "Hayır").Raw("</td></tr>\n");
            }

            writer.Raw("</tbody>\n</table>\n");
        }

        Warnings(writer, review.Checks.CommissionWarnings.Select(w => w switch
        {
            "tooFewMembers" => $"Komisyonda {review.Commission.Count} üye kayıtlı; en az üç üye gerekir.",
            _ => "Web siteleri ve mobil uygulamalardan sorumlu birimden üye kayıtlı değil.",
        }));
        writer.Raw("</section>\n");
    }

    private static void Scope(ReportHtml.Writer writer, TurkeyReview review)
    {
        Open(writer, 2);
        writer.Raw("<p>Kontrol listesinin soruları her sayfa ya da ekran için ayrı değerlendirilir. Bu incelemede örnekleme alınan sayfalar aşağıdadır; yanıtlar bu sayfaların bütünü için verilmiştir.</p>\n");
        if (review.Pages.Count == 0)
        {
            writer.Raw("<p>Örneklem kaydedilmedi.</p>\n</section>\n");
            return;
        }

        writer.Raw("<table class=\"pages\">\n<caption>Örneklem</caption>\n<thead>\n<tr><th scope=\"col\">Adres</th><th scope=\"col\">Sayfa türü</th></tr>\n</thead>\n<tbody>\n");
        foreach (var page in review.Pages)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(page.Url);
            if (!string.IsNullOrWhiteSpace(page.Title))
            {
                writer.Raw("<br><span class=\"page-title\">Başlık: ").Text(page.Title).Raw("</span>");
            }

            writer.Raw("</th><td>").Text(ReportText.For("tr")["audit.type." + page.PageType]).Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n</section>\n");
    }

    private static void Stages(ReportHtml.Writer writer, TurkeyReview review, ReportText text)
    {
        Open(writer, 3);
        writer.Raw("<p>Yönergeye göre inceleme üç aşamada yapılır: otomatik test, elle test ve engelli kullanıcı testi.</p>\n");

        writer.Raw("<h3>Otomatik test</h3>\n<p>").Text(review.ScanCreatedAt is { } scanned
            ? $"Eqlio taraması ({text.Date(scanned)}) bulguları her başarı kriterinin yanında verilmiştir."
            : "Karşılaştırılacak bir Eqlio taraması yok.").Raw("</p>\n");
        Tests(writer, review.Tests.Where(t => t.Stage == ReviewStage.Automated).ToList(), user: false);

        writer.Raw("<h3>Elle test</h3>\n");
        Tests(writer, review.Tests.Where(t => t.Stage == ReviewStage.Manual).ToList(), user: false);

        writer.Raw("<h3>Engelli kullanıcı testi</h3>\n");
        writer.Raw("<p>Görme, işitme ve ortopedik engelli kullanıcılarla test zorunludur; bilişsel engelli, otizm spektrum bozukluğu olan, özgül öğrenme güçlüğü olan ve renk körlüğü bulunan kullanıcılarla test önerilir.</p>\n");
        Tests(writer, review.Tests.Where(t => t.Stage == ReviewStage.User).ToList(), user: true);

        var warnings = review.Checks.MissingStages.Select(s => $"{StageName(s)} kaydı yok.").ToList();
        if (review.Checks.MissingGroups.Count > 0)
        {
            warnings.Add("Şu zorunlu engel grupları için kullanıcı testi kaydedilmedi: " +
                         string.Join(", ", review.Checks.MissingGroups.Select(GroupName)) + ".");
        }

        Warnings(writer, warnings);
        writer.Raw("</section>\n");
    }

    private static void Tests(ReportHtml.Writer writer, IReadOnlyList<ReviewTest> tests, bool user)
    {
        if (tests.Count == 0)
        {
            writer.Raw("<p>Bu aşamada test kaydedilmedi.</p>\n");
            return;
        }

        writer.Raw("<table>\n<thead>\n<tr><th scope=\"col\">Tarih</th><th scope=\"col\">").Text(user ? "Katılımcı" : "Yapan").Raw("</th>");
        if (user)
        {
            writer.Raw("<th scope=\"col\">Engel grubu</th><th scope=\"col\">Yardımcı teknoloji</th>");
        }

        writer.Raw("<th scope=\"col\">Araçlar</th><th scope=\"col\">Sonuç</th></tr>\n</thead>\n<tbody>\n");
        foreach (var test in tests)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(Day(test.Date)).Raw("</th><td>").Text(test.PerformedBy).Raw("</td>");
            if (user)
            {
                writer.Raw("<td>").Text(test.DisabilityGroup is { } group ? GroupName(group) : "–").Raw("</td><td>")
                    .Text(test.AssistiveTechnology ?? "–").Raw("</td>");
            }

            writer.Raw("<td>").Text(test.Tools ?? "–").Raw("</td><td>").Text(test.Result ?? "–").Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n");
    }

    private static void Summary(ReportHtml.Writer writer, TurkeyReview review)
    {
        Open(writer, 4);
        var summary = review.Summary;
        writer.Raw("<table class=\"counts\">\n<caption>Başarı kriterleri durumlarına göre</caption>\n<thead>\n<tr><th scope=\"col\">Durum</th><th scope=\"col\">Başarı kriteri</th></tr>\n</thead>\n<tbody>\n");
        foreach (var (status, count) in new[]
        {
            (ChecklistCriterionStatus.Met, summary.Met),
            (ChecklistCriterionStatus.NotMet, summary.NotMet),
            (ChecklistCriterionStatus.NotApplicable, summary.NotApplicable),
            (ChecklistCriterionStatus.Open, summary.Open),
        })
        {
            writer.Raw("<tr><th scope=\"row\">").Text(StatusName(status)).Raw("</th><td>").Text(Number(count)).Raw("</td></tr>\n");
        }

        writer.Raw("<tr class=\"total\"><th scope=\"row\">Toplam</th><td>").Text(Number(summary.Criteria)).Raw("</td></tr>\n</tbody>\n</table>\n");
        writer.Raw("<p>").Text($"{Number(summary.Questions)} sorudan {Number(summary.QuestionsNotMet)} soruda koşul karşılanmadı; {Number(summary.Unanswered)} soru yanıt bekliyor.")
            .Raw("</p>\n</section>\n");
    }

    private static void Answers(ReportHtml.Writer writer, TurkeyReview review)
    {
        Open(writer, 5);
        writer.Raw("<p>Soru metinleri Eqlio'nun kısa özetleridir. ").Link(review.Source.SourceUrl, "Resmî metin için Bakanlığın belgesine bakınız")
            .Raw(". Soru türü: ★ karşılanması gereken koşul (Evet: karşılandı), ★★ bulunmaması gereken durum (Evet: durum var), ön koşul (yalnızca hangi soruların sorulacağını belirler).</p>\n");
        foreach (var criterion in review.Criteria)
        {
            writer.Raw($"<h3 id=\"bk-{criterion.Number}\">").Text($"BK {criterion.Number}: {criterion.Wcag} {criterion.Name}").Raw("</h3>\n");
            writer.Raw("<p><span class=\"label\">Durum:</span> ").Text(StatusName(criterion.Status)).Raw("<br><span class=\"label\">Otomatik test:</span> ")
                .Text(Automated(criterion)).Raw("</p>\n");
            writer.Raw("<table class=\"questions\">\n<caption>").Text($"BK {criterion.Number} soruları").Raw("</caption>\n<thead>\n<tr>")
                .Raw("<th scope=\"col\">Soru</th><th scope=\"col\">Tür</th><th scope=\"col\">Yanıt</th><th scope=\"col\">Sonuç</th><th scope=\"col\">Açıklama ve kanıt</th></tr>\n</thead>\n<tbody>\n");
            foreach (var question in criterion.Questions)
            {
                writer.Raw("<tr><th scope=\"row\">").Text($"{question.Number}. {question.Text}").Raw("</th><td>").Text(KindName(question.Kind))
                    .Raw("</td><td>").Text(AnswerName(question.Answer)).Raw("</td><td>").Text(ResultName(question.Result)).Raw("</td><td>");
                NoteAndEvidence(writer, question);
                writer.Raw("</td></tr>\n");
            }

            writer.Raw("</tbody>\n</table>\n");
        }

        writer.Raw("</section>\n");
    }

    private static void NotMet(ReportHtml.Writer writer, TurkeyReview review)
    {
        Open(writer, 6);
        var notMet = review.Criteria.SelectMany(c => c.Questions.Where(q => q.Result == QuestionResult.NotMet).Select(q => (c, q))).ToList();
        if (notMet.Count == 0)
        {
            writer.Raw("<p>Yanıtlanan sorularda karşılanmayan koşul yok.</p>\n</section>\n");
            return;
        }

        writer.Raw("<ul>\n");
        foreach (var (criterion, question) in notMet)
        {
            writer.Raw("<li>").Link($"#bk-{criterion.Number}", $"BK {criterion.Number} ({criterion.Wcag})").Raw(", ")
                .Text($"soru {question.Number}: {question.Text}");
            if (!string.IsNullOrWhiteSpace(question.Note) || !string.IsNullOrWhiteSpace(question.Evidence))
            {
                writer.Raw("<br>");
                NoteAndEvidence(writer, question);
            }

            writer.Raw("</li>\n");
        }

        writer.Raw("</ul>\n</section>\n");
    }

    private static void Method(ReportHtml.Writer writer, TurkeyReview review)
    {
        Open(writer, 7);
        writer.Raw("<ul>\n");
        foreach (var line in new[]
        {
            "Sorular sırayla yanıtlanır. Bir ön koşul sorusunun yanıtı, listenin yönlendirdiği sorulara kadar olanları atlatır; atlanan sorular uygulanamaz (atlandı) sayılır ve sonuca katılmaz.",
            "Listede sayılan istisnalardan biri geçerliyse ön koşul sorusu gerekçesiyle uygulanamaz olarak yanıtlanır; bu da \"Hayır\" yanıtı gibi atlatır.",
            "Elle seçilen \"uygulanamaz\" için açıklama zorunludur.",
            "Bir başarı kriteri, sorularından biri karşılanmadıysa karşılanmadı; yanıt bekleyen soru varsa açık; en az bir koşul karşılandıysa karşılandı; diğer durumlarda uygulanamaz sayılır.",
            "Otomatik test bulguları yalnız bilgi içindir ve yanıtları değiştirmez: kurallar başarı kriterlerinin yalnız bir bölümünü denetleyebilir.",
            "Yanıtlar örneklemdeki sayfalar içindir; sitenin ya da uygulamanın tamamı için bir uygunluk beyanı değildir.",
        })
        {
            writer.Raw("<li>").Text(line).Raw("</li>\n");
        }

        if (review.LockedAt is null)
        {
            writer.Raw("<li>İnceleme kilitlenmediği için sonuçlar bu rapordan sonra değişmiş olabilir.</li>\n");
        }

        writer.Raw("</ul>\n</section>\n");
    }

    private static void NoteAndEvidence(ReportHtml.Writer writer, ReviewQuestion question)
    {
        if (string.IsNullOrWhiteSpace(question.Note) && string.IsNullOrWhiteSpace(question.Evidence))
        {
            writer.Text("–");
            return;
        }

        if (!string.IsNullOrWhiteSpace(question.Note))
        {
            writer.Raw("<span class=\"label\">Açıklama:</span> ").Text(question.Note);
        }

        if (!string.IsNullOrWhiteSpace(question.Evidence))
        {
            if (!string.IsNullOrWhiteSpace(question.Note))
            {
                writer.Raw("<br>");
            }

            writer.Raw("<span class=\"label\">Kanıt:</span> ").Text(question.Evidence);
        }
    }

    private static void Open(ReportHtml.Writer writer, int section) =>
        writer.Raw($"<section aria-labelledby=\"{Sections[section].Id}\">\n<h2 id=\"{Sections[section].Id}\">").Text(Sections[section].Heading).Raw("</h2>\n");

    private static void Warnings(ReportHtml.Writer writer, IEnumerable<string> warnings)
    {
        var list = warnings.ToList();
        if (list.Count == 0)
        {
            return;
        }

        writer.Raw("<p class=\"label\">Eksikler</p>\n<ul class=\"warning\">\n");
        foreach (var warning in list)
        {
            writer.Raw("<li>").Text(warning).Raw("</li>\n");
        }

        writer.Raw("</ul>\n");
    }

    private static string Automated(ReviewCriterion criterion)
    {
        var finding = criterion.Automated switch
        {
            AutomatedStatus.Violations => $"{Number(criterion.Violations)} sorun bulundu",
            AutomatedStatus.Clean => "Kurallar sorun bulmadı (bu, koşulun karşılandığı anlamına gelmez)",
            AutomatedStatus.NotCovered => "Bu ölçütü denetleyen otomatik kural yok",
            _ => "Karşılaştırılacak tarama yok",
        };
        return criterion.NeedsReview > 0 ? $"{finding}; {Number(criterion.NeedsReview)} sonuç insan incelemesi bekliyor" : finding;
    }

    private static void Fact(ReportHtml.Writer writer, string term, string value) =>
        writer.Raw("<dt>").Text(term).Raw("</dt><dd>").Text(value).Raw("</dd>\n");

    private static string Day(DateOnly date) => date.ToString("d MMMM yyyy", Turkish);

    private static string Number(int value) => value.ToString("N0", Turkish);

    private static string StageName(ReviewStage stage) => stage switch
    {
        ReviewStage.Automated => "Otomatik test",
        ReviewStage.Manual => "Elle test",
        _ => "Engelli kullanıcı testi",
    };

    internal static string GroupName(DisabilityGroup group) => group switch
    {
        DisabilityGroup.Visual => "görme",
        DisabilityGroup.Hearing => "işitme",
        DisabilityGroup.Physical => "ortopedik",
        DisabilityGroup.Cognitive => "bilişsel",
        DisabilityGroup.Autism => "otizm spektrum bozukluğu",
        DisabilityGroup.SpecificLearning => "özgül öğrenme güçlüğü",
        _ => "renk körlüğü",
    };

    private static string StatusName(ChecklistCriterionStatus status) => status switch
    {
        ChecklistCriterionStatus.Met => "Karşılandı",
        ChecklistCriterionStatus.NotMet => "Karşılanmadı",
        ChecklistCriterionStatus.NotApplicable => "Uygulanamaz",
        _ => "Açık (yanıt bekliyor)",
    };

    private static string KindName(ChecklistQuestionKind kind) => kind switch
    {
        ChecklistQuestionKind.Required => "★ Zorunlu koşul",
        ChecklistQuestionKind.Unwanted => "★★ İstenmeyen durum",
        _ => "Ön koşul",
    };

    private static string AnswerName(ChecklistAnswer? answer) => answer switch
    {
        ChecklistAnswer.Yes => "Evet",
        ChecklistAnswer.No => "Hayır",
        ChecklistAnswer.NotApplicable => "Uygulanamaz",
        _ => "–",
    };

    private static string ResultName(QuestionResult result) => result switch
    {
        QuestionResult.Met => "Karşılandı",
        QuestionResult.NotMet => "Karşılanmadı",
        QuestionResult.NotApplicable => "Uygulanamaz",
        QuestionResult.Skipped => "Uygulanamaz (atlandı)",
        QuestionResult.Answered => "Yanıtlandı",
        _ => "Yanıt bekliyor",
    };

    /// <summary>Additions to the shared report styles. Question tables stay tables; long text wraps inside its cell.</summary>
    private const string Style = """
        .notice + .notice { margin-top: .5rem; }
        .warning { border: 2px solid #8a1c1c; padding: .5rem 1rem .5rem 2rem; margin: .25rem 0 1rem; }
        .questions th[scope="row"] { width: 34%; }
        @media print, (min-width: 40rem) {
          .questions td:nth-child(2), .questions td:nth-child(3), .questions td:nth-child(4), .questions thead th { overflow-wrap: normal; }
          .questions td:nth-child(3) { width: 4.5rem; }
          .questions td:nth-child(4) { width: 6.5rem; }
          .questions td:nth-child(5) { width: 28%; }
        }
        """;
}
