using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Issues;

/// <summary>Assigning issues, comments, the activity stream and the e-mails about them, with each role.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueCollaborationApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Password = "a long enough password";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly RecordingQueue queue = new();
    private readonly RecordingMail mail = new();
    private EqlioApp app = null!;
    private TestClient owner = null!;
    private TestClient admin = null!;
    private TestClient member = null!;
    private TestClient otherMember = null!;
    private TestClient viewer = null!;
    private Guid ownerId;
    private Guid memberId;
    private Guid otherMemberId;
    private Guid viewerId;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase())
        {
            TestServices = services =>
            {
                services.AddScoped<IIssueNotificationQueue>(_ => queue);
                services.AddSingleton<IMailSender>(mail);
            },
        };
        owner = await app.AdminClientAsync();
        ownerId = (await owner.StartSessionAsync()).User!.Id;
        admin = await AcceptAsync(await InviteAsync("second-admin@example.org", "admin"));
        (member, memberId) = await JoinAsync("member@example.org", "member");
        (otherMember, otherMemberId) = await JoinAsync("other@example.org", "member");
        (viewer, viewerId) = await JoinAsync("viewer@example.org", "viewer");
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Issues_are_assigned_one_by_one_and_in_bulk_and_the_list_filters_by_assignee()
    {
        var (_, projectId, ids) = await StoreAsync("logo", "photo", "badge");

        // The people issues can be given: members and above, not viewers.
        var assignees = await viewer.Http.GetFromJsonAsync<List<User>>("/api/issues/assignees", Json);
        Assert.Equal(
            [EqlioApp.AdminEmail, "member@example.org", "other@example.org", "second-admin@example.org"],
            assignees!.Select(a => a.Email).Order(StringComparer.Ordinal));

        var response = await owner.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[0]}", new { assignee = memberId.ToString() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var state = await response.Content.ReadFromJsonAsync<State>(Json);
        Assert.Equal("member@example.org", state!.Assignee!.Email);
        var change = Assert.Single(state.History);
        Assert.True(change.AssignmentChanged);
        Assert.Equal((null, "member@example.org", EqlioApp.AdminEmail), (change.FromAssignee, change.ToAssignee, change.ChangedBy));
        // Assigning does not count as a status change.
        Assert.Null(state.StatusChangedAt);
        var queued = Assert.Single(queue.Assigned);
        Assert.Equal([ids[0]], queued.Issues);
        Assert.Equal((memberId, ownerId), (queued.Recipient, queued.Actor));

        // In bulk, by the member to themselves: no e-mail to oneself.
        response = await member.PostAsync("/api/issues/status", new { ids = new[] { ids[1], ids[2] }, assignee = memberId.ToString() });
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<Bulk>(Json))!.Changed);
        Assert.Single(queue.Assigned);

        var mine = await member.Http.GetFromJsonAsync<List>($"/api/projects/{projectId}/issues?assignee=me", Json);
        Assert.Equal(3, mine!.Total);
        Assert.All(mine.Items, item => Assert.Equal("member@example.org", item.Assignee!.Email));
        Assert.Equal(0, (await owner.Http.GetFromJsonAsync<List>($"/api/projects/{projectId}/issues?assignee=me", Json))!.Total);

        // Unassigning one, then filtering for unassigned and by a person's id.
        response = await member.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[2]}", new { assignee = "none" });
        Assert.Null((await response.Content.ReadFromJsonAsync<State>(Json))!.Assignee);
        var none = await viewer.Http.GetFromJsonAsync<List>($"/api/projects/{projectId}/issues?assignee=none", Json);
        Assert.Equal([ids[2]], none!.Items.Select(i => i.Id));
        var byId = await viewer.Http.GetFromJsonAsync<List>($"/api/projects/{projectId}/issues?assignee={memberId}", Json);
        Assert.Equal(2, byId!.Total);
        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.Http.GetAsync($"/api/projects/{projectId}/issues?assignee=someone")).StatusCode);

        // Every issue the filters match, at once.
        response = await owner.PostAsync($"/api/projects/{projectId}/issues/status?assignee=me", new { assignee = otherMemberId.ToString() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await response.Content.ReadFromJsonAsync<Filtered>(Json))!.Matched);
        response = await owner.PostAsync($"/api/projects/{projectId}/issues/status?assignee={memberId}", new { assignee = otherMemberId.ToString(), expected = 2 });
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<Filtered>(Json))!.Changed);
        Assert.Equal(2, (await otherMember.Http.GetFromJsonAsync<List>($"/api/projects/{projectId}/issues?assignee=me", Json))!.Total);
        Assert.Equal(otherMemberId, queue.Assigned.Last().Recipient);
        Assert.Equal(2, queue.Assigned.Last().Issues.Count);

        // Viewers, unknown and disabled accounts cannot be given issues; viewers cannot assign.
        foreach (var who in new[] { viewerId.ToString(), Guid.NewGuid().ToString(), "someone" })
        {
            response = await owner.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[0]}", new { assignee = who });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("assignee", await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.SendAsync(HttpMethod.Patch, $"/api/issues/{ids[0]}", new { assignee = "none" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync("/api/issues/status", new { ids = new[] { ids[0] }, assignee = "none" })).StatusCode);
    }

    [Fact]
    public async Task A_disabled_or_deleted_users_issues_become_unassigned_and_the_activity_says_why()
    {
        var (_, projectId, ids) = await StoreAsync("logo", "photo");
        await owner.PostAsync("/api/issues/status", new { ids = new[] { ids[0] }, assignee = memberId.ToString() });
        await owner.PostAsync("/api/issues/status", new { ids = new[] { ids[1] }, assignee = otherMemberId.ToString() });

        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/users/{memberId}/disable", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/users/{otherMemberId}")).StatusCode);

        var unassigned = await owner.Http.GetFromJsonAsync<List>($"/api/projects/{projectId}/issues?assignee=none", Json);
        Assert.Equal(2, unassigned!.Total);

        var disabled = await owner.Http.GetFromJsonAsync<Activity>($"/api/issues/{ids[0]}/activity", Json);
        var released = disabled!.Items.Last().Change!;
        Assert.Equal(("accountDisabled", "member@example.org", null, EqlioApp.AdminEmail), (released.Cause, released.FromAssignee, released.ToAssignee, released.ChangedBy));

        var deleted = await owner.Http.GetFromJsonAsync<Activity>($"/api/issues/{ids[1]}/activity", Json);
        Assert.Equal("accountDeleted", deleted!.Items.Last().Change!.Cause);

        // Enabling the account again does not give the issue back.
        await owner.PostAsync($"/api/users/{memberId}/enable", null);
        Assert.Null((await owner.Http.GetFromJsonAsync<Detail>($"/api/issues/{ids[0]}", Json))!.State.Assignee);
    }

    [Fact]
    public async Task Comments_are_plain_text_and_only_their_author_or_an_administrator_changes_them()
    {
        var (_, _, ids) = await StoreAsync("logo");
        var issue = ids[0];
        const string markup = "<img src=x onerror=alert(1)> <script>alert(2)</script> see https://example.com/a?b=1&c=2";

        // Viewers read but do not write.
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync($"/api/issues/{issue}/comments", new { body = "Hello" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await member.PostAsync($"/api/issues/{issue}/comments", new { body = "   " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await member.PostAsync($"/api/issues/{issue}/comments", new { body = new string('a', 5001) })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.PostAsync("/api/issues/987654/comments", new { body = "Hello" })).StatusCode);

        var response = await member.PostAsync($"/api/issues/{issue}/comments", new { body = "  " + markup + "\n" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType!.ToString());
        var comment = (await response.Content.ReadFromJsonAsync<Comment>(Json))!;
        // Stored and returned exactly as written, as data: the interface shows it as text.
        Assert.Equal(markup, comment.Body);
        Assert.Equal(("member@example.org", true), (comment.Author, comment.CanChange));

        var forViewer = await viewer.Http.GetFromJsonAsync<Activity>($"/api/issues/{issue}/activity", Json);
        Assert.False(forViewer!.CanComment);
        var seen = Assert.Single(forViewer.Items).Comment!;
        Assert.Equal(markup, seen.Body);
        Assert.False(seen.CanChange);
        Assert.False((await otherMember.Http.GetFromJsonAsync<Activity>($"/api/issues/{issue}/activity", Json))!.Items[0].Comment!.CanChange);
        Assert.True((await admin.Http.GetFromJsonAsync<Activity>($"/api/issues/{issue}/activity", Json))!.Items[0].Comment!.CanChange);

        var path = $"/api/issues/{issue}/comments/{comment.Id}";
        Assert.Equal(HttpStatusCode.Forbidden, (await otherMember.SendAsync(HttpMethod.Patch, path, new { body = "Changed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherMember.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.SendAsync(HttpMethod.Patch, path, new { body = "Changed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}/comments/987654", new { body = "Changed" })).StatusCode);

        response = await member.SendAsync(HttpMethod.Patch, path, new { body = "Fixed in the next release" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var edited = (await response.Content.ReadFromJsonAsync<Comment>(Json))!;
        Assert.Equal("Fixed in the next release", edited.Body);
        Assert.NotNull(edited.EditedAt);

        // An administrator may change or delete anyone's comment.
        Assert.Equal(HttpStatusCode.OK, (await admin.SendAsync(HttpMethod.Patch, path, new { body = "Moderated" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(path)).StatusCode);
        Assert.Empty((await member.Http.GetFromJsonAsync<Activity>($"/api/issues/{issue}/activity", Json))!.Items);

        // An author deletes their own; a member demoted to viewer no longer can.
        var second = (await (await otherMember.PostAsync($"/api/issues/{issue}/comments", new { body = "Mine" })).Content.ReadFromJsonAsync<Comment>(Json))!;
        Assert.Equal(HttpStatusCode.NoContent, (await otherMember.DeleteAsync($"/api/issues/{issue}/comments/{second.Id}")).StatusCode);
        var third = (await (await member.PostAsync($"/api/issues/{issue}/comments", new { body = "Mine too" })).Content.ReadFromJsonAsync<Comment>(Json))!;
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/users/{memberId}/role", new { role = "viewer" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.DeleteAsync($"/api/issues/{issue}/comments/{third.Id}")).StatusCode);
    }

    [Fact]
    public async Task Changes_and_comments_form_one_stream_in_the_order_they_happened()
    {
        var (_, _, ids) = await StoreAsync("logo");
        var issue = ids[0];

        await member.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { assignee = memberId.ToString() });
        await member.PostAsync($"/api/issues/{issue}/comments", new { body = "Looking into it" });
        await member.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { status = "fixed" });
        await otherMember.PostAsync($"/api/issues/{issue}/comments", new { body = "Confirmed" });

        var activity = await viewer.Http.GetFromJsonAsync<Activity>($"/api/issues/{issue}/activity", Json);
        Assert.Equal(4, activity!.Total);
        Assert.Equal(["change", "comment", "change", "comment"], activity.Items.Select(i => i.Type));
        Assert.True(activity.Items[0].Change!.AssignmentChanged);
        Assert.Equal("Looking into it", activity.Items[1].Comment!.Body);
        Assert.Equal(("open", "fixed"), (activity.Items[2].Change!.FromStatus, activity.Items[2].Change!.ToStatus));
        Assert.Equal("other@example.org", activity.Items[3].Comment!.Author);
        Assert.True(activity.Items.Zip(activity.Items.Skip(1)).All(pair => pair.First.At <= pair.Second.At));
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.Http.GetAsync("/api/issues/987654/activity")).StatusCode);
    }

    [Fact]
    public async Task People_mentioned_in_a_comment_are_told_once_and_can_turn_the_e_mails_off()
    {
        var (_, _, ids) = await StoreAsync("logo");
        var issue = ids[0];

        var response = await member.PostAsync($"/api/issues/{issue}/comments", new
        {
            body = "@other@example.org and @ADMIN@example.org, please check. Not a mention: me@other@example.org; unknown: @nobody@example.org; myself: @member@example.org.",
        });
        var comment = (await response.Content.ReadFromJsonAsync<Comment>(Json))!;
        var mention = Assert.Single(queue.Mentioned);
        Assert.Equal(comment.Id, mention.Comment);
        Assert.Equal([ownerId, otherMemberId], mention.Recipients.Order());

        // An edit tells only the people it adds.
        await member.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}/comments/{comment.Id}", new { body = comment.Body + " Also @viewer@example.org." });
        Assert.Equal([viewerId], queue.Mentioned.Last().Recipients);
        await member.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}/comments/{comment.Id}", new { body = "@viewer@example.org only" });
        Assert.Equal(2, queue.Mentioned.Count);

        // The settings of one's own account.
        var settings = await otherMember.Http.GetFromJsonAsync<Settings>("/api/account/notifications", Json);
        Assert.Equal(new Settings(true, "en"), settings);
        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.PutAsync("/api/account/notifications", new { issues = true, language = "es" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.PutAsync("/api/account/notifications", new { })).StatusCode);
        response = await otherMember.PutAsync("/api/account/notifications", new { issues = false });
        Assert.Equal(new Settings(false, "en"), await response.Content.ReadFromJsonAsync<Settings>(Json));
        response = await viewer.PutAsync("/api/account/notifications", new { issues = true, language = "tr" });
        Assert.Equal(new Settings(true, "tr"), await response.Content.ReadFromJsonAsync<Settings>(Json));

        // The job: no mail server, nothing sent.
        await using var scope = app.Services.CreateAsyncScope();
        var notifications = scope.ServiceProvider.GetRequiredService<IssueNotifications>();
        await notifications.MentionedAsync(comment.Id, [ownerId, otherMemberId, viewerId], CancellationToken.None);
        Assert.Empty(mail.Sent);

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/mail", new { host = "127.0.0.1", port = 2525, security = "none", fromAddress = "eqlio@example.org" })).StatusCode);
        await member.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}/comments/{comment.Id}", new { body = "<b>Bold?</b> @viewer@example.org" });
        await notifications.MentionedAsync(comment.Id, [ownerId, otherMemberId, viewerId, memberId], CancellationToken.None);

        // The person who turned them off and the author get nothing; the viewer gets theirs in Turkish.
        Assert.Equal([EqlioApp.AdminEmail, "viewer@example.org"], mail.Sent.Select(m => m.To.Single()).Order(StringComparer.Ordinal));
        var turkish = mail.Sent.Single(m => m.To.Single() == "viewer@example.org");
        Assert.Equal("tr", turkish.Language);
        Assert.Contains("bir yorumda adınız geçti", turkish.Subject);
        Assert.Contains("&lt;b&gt;Bold?&lt;/b&gt;", turkish.Html);
        Assert.DoesNotContain("<b>Bold?</b>", turkish.Html);
        Assert.Contains("<b>Bold?</b>", turkish.Text);

        // Assignments: only issues still assigned to the person, and not to someone who turned the e-mails off.
        mail.Sent.Clear();
        var adminId = (await admin.StartSessionAsync()).User!.Id;
        await owner.SendAsync(HttpMethod.Patch, $"/api/issues/{issue}", new { assignee = adminId.ToString() });
        await notifications.AssignedAsync([issue], memberId, ownerId, CancellationToken.None);
        Assert.Empty(mail.Sent);
        await notifications.AssignedAsync([issue], adminId, ownerId, CancellationToken.None);
        var assigned = Assert.Single(mail.Sent);
        Assert.Equal("second-admin@example.org", assigned.To.Single());
        Assert.Contains("an issue was assigned to you", assigned.Subject);
        Assert.Contains("Images must have alternative text", assigned.Text);
    }

    private async Task<(TestClient, Guid)> JoinAsync(string email, string role)
    {
        var client = await AcceptAsync(await InviteAsync(email, role));
        return (client, (await client.StartSessionAsync()).User!.Id);
    }

    private async Task<InvitationDto> InviteAsync(string email, string role)
    {
        var response = await owner.PostAsync("/api/users", new { email, role });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<InvitationDto>(Json))!;
    }

    private async Task<TestClient> AcceptAsync(InvitationDto invitation)
    {
        var client = app.NewClient();
        await client.StartSessionAsync();
        var secret = invitation.Link![(invitation.Link.IndexOf('#') + 1)..];
        var response = await client.PostAsync("/api/invitations/accept", new { token = secret, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private async Task<(Guid ScanId, Guid ProjectId, List<long> Ids)> StoreAsync(params string[] elements)
    {
        var created = await owner.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var queued = await owner.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var page = new ScanPage { ScanId = scanId, Url = "https://example.com/", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        await db.SaveChangesAsync();

        var ids = new List<long>();
        foreach (var element in elements)
        {
            var fingerprint = IssueFingerprint.Compute("image-alt", element, null);
            var issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                RuleId = "image-alt",
                FirstSeenAt = DateTimeOffset.UtcNow,
                LastSeenAt = DateTimeOffset.UtcNow,
                LastScanId = scanId,
            };
            db.Issues.Add(issue);
            await db.SaveChangesAsync();
            db.ScanIssues.Add(new ScanIssue
            {
                ScanId = scanId,
                PageId = page.Id,
                IssueId = issue.Id,
                RuleId = "image-alt",
                Impact = "critical",
                Help = "Images must have alternative text",
                Tags = ["wcag2a", "wcag111"],
                Viewports = ["desktop"],
                Selector = element,
            });
            ids.Add(issue.Id);
        }

        await db.SaveChangesAsync();
        return (scanId, projectId, ids);
    }

    private sealed class RecordingQueue : IIssueNotificationQueue
    {
        public List<(IReadOnlyCollection<long> Issues, Guid Recipient, Guid Actor)> Assigned { get; } = [];

        public List<(long Comment, IReadOnlyCollection<Guid> Recipients)> Mentioned { get; } = [];

        void IIssueNotificationQueue.Assigned(IReadOnlyCollection<long> issueIds, Guid recipient, Guid actorId) =>
            Assigned.Add(([.. issueIds], recipient, actorId));

        void IIssueNotificationQueue.Mentioned(long commentId, IReadOnlyCollection<Guid> recipients) =>
            Mentioned.Add((commentId, [.. recipients]));
    }

    private sealed class RecordingMail : IMailSender
    {
        public ConcurrentBag<MailMessage> Sent { get; } = [];

        public Task SendAsync(MailSettings settings, string? password, MailMessage message, CancellationToken cancellationToken)
        {
            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed record IdOnly(Guid Id);

    private sealed record User(Guid Id, string Email);

    private sealed record Change(
        string FromStatus, string ToStatus, string Cause, string? ChangedBy, bool AssignmentChanged, string? FromAssignee, string? ToAssignee);

    private sealed record State(DateTimeOffset? StatusChangedAt, List<Change> History, User? Assignee);

    private sealed record Detail(State State);

    private sealed record Item(long Id, User? Assignee);

    private sealed record List(List<Item> Items, int Total);

    private sealed record Bulk(int Changed);

    private sealed record Filtered(int Matched, int Changed);

    private sealed record Comment(long Id, string Body, string? Author, DateTimeOffset? EditedAt, bool CanChange);

    private sealed record Entry(string Type, DateTimeOffset At, Change? Change, Comment? Comment);

    private sealed record Activity(List<Entry> Items, int Total, bool CanComment);

    private sealed record Settings(bool Issues, string Language);
}
