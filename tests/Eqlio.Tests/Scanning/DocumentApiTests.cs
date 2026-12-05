using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Eqlio.Core.Data;
using Eqlio.Core.Documents;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Scanning;

/// <summary>The documents of a scan through the API: the list, the type filter and the CSV export.</summary>
[Collection(PostgresCollection.Name)]
public sealed class DocumentApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Documents_are_listed_with_their_pages_and_filtered_by_type()
    {
        var scanId = await StoreScanAsync();

        var list = await GetAsync($"/api/scans/{scanId}/documents");
        Assert.Equal(2, list["counts"]!["pdf"]!.GetValue<int>());
        Assert.Equal(1, list["counts"]!["word"]!.GetValue<int>());
        Assert.Equal(0, list["counts"]!["powerPoint"]!.GetValue<int>());
        Assert.False(list["pending"]!.GetValue<bool>());

        var documents = list["documents"]!.AsArray();
        Assert.Equal(
            ["https://example.com/files/letter.docx", "https://example.com/files/report.pdf", "https://example.com/files/scan.pdf"],
            documents.Select(d => d!["url"]!.GetValue<string>()));

        var report = documents[1]!;
        Assert.Equal("pdf", report["type"]!.GetValue<string>());
        Assert.Equal("checked", report["status"]!.GetValue<string>());
        Assert.Equal(123456, report["size"]!.GetValue<long>());
        Assert.True(report["tagged"]!.GetValue<bool>());
        Assert.Null(report["hasTitle"]);
        Assert.Equal("en", report["language"]!.GetValue<string>());
        var links = report["links"]!.AsArray();
        Assert.Equal(["https://example.com/", "https://example.com/about"], links.Select(l => l!["pageUrl"]!.GetValue<string>()));
        Assert.True(links[0]!["namesType"]!.GetValue<bool>());
        Assert.True(links[0]!["namesSize"]!.GetValue<bool>());
        Assert.False(links[1]!["namesType"]!.GetValue<bool>());
        // One of its links does not say the type and size.
        Assert.True(report["linkTextSuggestion"]!.GetValue<bool>());

        var scan = documents[2]!;
        Assert.Equal("failed", scan["status"]!.GetValue<string>());
        Assert.Equal("httpError", scan["problem"]!.GetValue<string>());

        var pdfs = (await GetAsync($"/api/scans/{scanId}/documents?type=pdf"))["documents"]!.AsArray();
        Assert.Equal(2, pdfs.Count);
        Assert.Equal(2, (await GetAsync($"/api/scans/{scanId}/documents?type=PDF"))["documents"]!.AsArray().Count);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/documents?type=zip")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/documents?type=1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/documents")).StatusCode);

        var detail = await GetAsync($"/api/scans/{scanId}");
        Assert.Equal(3, detail["documentCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task The_export_has_a_row_for_each_document_and_page()
    {
        var scanId = await StoreScanAsync();

        var export = await admin.Http.GetAsync($"/api/scans/{scanId}/documents/export?lang=en&type=pdf");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var bytes = await export.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(
            "document,type,status,problem,http_status,content_type,size_bytes,tagged,title,language,page,link_text,link_names_type,link_names_size",
            lines[0]);
        Assert.Equal(
            [
                "https://example.com/files/report.pdf,pdf,checked,,200,application/pdf,123456,yes,unknown,en,https://example.com/,\"Report (PDF, 120 KB)\",yes,yes",
                "https://example.com/files/report.pdf,pdf,checked,,200,application/pdf,123456,yes,unknown,en,https://example.com/about,'=Report,no,no",
                "https://example.com/files/scan.pdf,pdf,failed,httpError,404,,,unknown,unknown,unknown,https://example.com/,Scan,no,no",
            ],
            lines[1..]);

        // Other languages default to a semicolon; office files get no first look.
        var turkish = Encoding.UTF8.GetString(await (await admin.Http.GetAsync($"/api/scans/{scanId}/documents/export?lang=tr&type=word")).Content.ReadAsByteArrayAsync());
        Assert.Contains("https://example.com/files/letter.docx;word;checked;;200;;2048;;;;https://example.com/;Letter;no;no", turkish);
    }

    private async Task<JsonObject> GetAsync(string path)
    {
        var response = await admin.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }

    private async Task<Guid> StoreScanAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var home = new ScanPage { ScanId = scanId, Url = "https://example.com/", Title = "Home", Sequence = 0, Status = ScanPageStatus.Completed };
        var about = new ScanPage { ScanId = scanId, Url = "https://example.com/about", Title = "About", Sequence = 1, Status = ScanPageStatus.Completed };
        db.ScanPages.AddRange(home, about);
        await db.SaveChangesAsync();

        var now = DateTimeOffset.UtcNow;
        db.ScanDocuments.AddRange(
            new ScanDocument
            {
                ScanId = scanId, Url = "https://example.com/files/report.pdf", Type = DocumentType.Pdf, Status = DocumentStatus.Checked,
                HttpStatus = 200, ContentType = "application/pdf", Size = 123456, Tagged = true, HasLanguage = true, Language = "en",
                FoundAt = now, CheckedAt = now,
                Links =
                [
                    new ScanDocumentLink { PageId = about.Id, Text = "=Report" },
                    new ScanDocumentLink { PageId = home.Id, Text = "Report (PDF, 120 KB)" },
                ],
            },
            new ScanDocument
            {
                ScanId = scanId, Url = "https://example.com/files/scan.pdf", Type = DocumentType.Pdf, Status = DocumentStatus.Failed,
                Problem = DocumentProblem.HttpError, HttpStatus = 404, FoundAt = now, CheckedAt = now,
                Links = [new ScanDocumentLink { PageId = home.Id, Text = "Scan" }],
            },
            new ScanDocument
            {
                ScanId = scanId, Url = "https://example.com/files/letter.docx", Type = DocumentType.Word, Status = DocumentStatus.Checked,
                HttpStatus = 200, Size = 2048, FoundAt = now, CheckedAt = now,
                Links = [new ScanDocumentLink { PageId = home.Id, Text = "Letter" }],
            });
        await db.SaveChangesAsync();
        return scanId;
    }
}
