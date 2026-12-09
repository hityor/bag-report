using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using bar_report_backend.Data;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Notifications;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Storage;
using bar_report_backend.Data.Transactions;
using bar_report_backend.Models;
using bar_report_backend.Models.Filters;
using bar_report_backend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

internal static class FeatureChecks
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task Run(ServiceProvider provider, HttpClient client, LoginResponse login, string files)
    {
        var data = await Checks.InScope(provider, async services =>
        {
            var db = services.GetRequiredService<BugTrackerDbContext>();
            var fixture = new CheckData();
            var tester = (await db.Testers.FindAsync(login.EmployeeId))!;
            fixture.Project.TesterIds.Add(tester.Id);
            tester.SoftwareIds.Add(fixture.Project.Id);
            db.AddRange(fixture.Project, fixture.HiddenProject, fixture.Team, fixture.SecondTeam, fixture.HiddenTeam,
                fixture.Tester, fixture.Outsider);
            foreach (var entry in db.ChangeTracker.Entries<Employee>().Where(entry => entry.State == EntityState.Added))
                entry.Entity.Email = $"{entry.Entity.Id:N}@features.example.test";
            await db.SaveChangesAsync();
            return fixture;
        });
        var teams = (await client.GetFromJsonAsync<List<TeamDto>>($"/api/software/{data.Project.Id}/teams", Json))!;
        Checks.That(teams.Select(team => team.Id).ToHashSet().SetEquals([data.Team.Id, data.SecondTeam.Id]),
            "Project team endpoint returned missing or foreign teams");
        Checks.That(teams.All(team => team.Lead.Id == data.Lead.Id && team.Lead.FirstName == data.Lead.FirstName
            && team.Developers.Single().Id == data.Developer.Id && team.Developers[0].LastName == data.Developer.LastName),
            "Team members or names missing from DTO");
        foreach (var actor in new[] { data.Manager.Id, data.Lead.Id })
            await Checks.InScope(provider, async services => Checks.That(
                (await services.GetRequiredService<SoftwareService>().ListTeams(data.Project.Id, actor)).Count == 2,
                "Manager or team lead could not list teams"));
        using var foreign = await client.GetAsync($"/api/software/{data.HiddenProject.Id}/teams");
        using var missing = await client.GetAsync($"/api/software/{Guid.NewGuid()}/teams");
        Checks.That(foreign.StatusCode == HttpStatusCode.Forbidden && missing.StatusCode == HttpStatusCode.NotFound,
            "Team endpoint access or missing project checks failed");
        using (var anonymous = new HttpClient { BaseAddress = client.BaseAddress })
        {
            using var denied = await anonymous.GetAsync($"/api/software/{data.Project.Id}/teams");
            Checks.That(denied.StatusCode == HttpStatusCode.Unauthorized, "Anonymous team access accepted");
        }

        var bytes = "attachment contents"u8.ToArray();
        using (var denied = await Upload(client, bytes, "missing-csrf.log", null))
            Checks.That(denied.StatusCode == HttpStatusCode.BadRequest, "Upload accepted without CSRF");
        var attachment = await Uploaded(client, bytes, "../../screen.log", login.Csrf);
        Checks.That(attachment.FileName == "screen.log" && attachment.MediaType == "text/plain"
            && attachment.SizeBytes == bytes.Length && attachment.Uri.OriginalString.StartsWith("/api/attachments/", StringComparison.Ordinal),
            "Upload did not return a safe AttachmentRef");
        using (var download = await client.GetAsync(attachment.Uri))
        {
            Checks.That(download.StatusCode == HttpStatusCode.OK && (await download.Content.ReadAsByteArrayAsync()).SequenceEqual(bytes),
                "Uploaded file could not be downloaded by owner");
            Checks.That(download.Content.Headers.ContentDisposition?.DispositionType == "attachment"
                && download.Content.Headers.ContentType?.MediaType == "text/plain", "Download headers incorrect");
        }
        using (var request = new HttpRequestMessage(HttpMethod.Get, attachment.Uri))
        {
            request.Headers.Range = new RangeHeaderValue(0, 3);
            using var partial = await client.SendAsync(request);
            Checks.That(partial.StatusCode == HttpStatusCode.PartialContent
                && (await partial.Content.ReadAsByteArrayAsync()).SequenceEqual(bytes[..4]), "Attachment range download failed");
        }
        var attachmentId = Id(attachment);
        await Checks.InScope(provider, async services =>
        {
            var error = await Checks.Throws<ServiceException>(() => services.GetRequiredService<AttachmentService>()
                .Download(attachmentId, data.Manager.Id));
            Checks.That(error.StatusCode == 403, "Unattached upload leaked to another employee");
        });
        using (var created = await Send(client, "/api/tickets", Bug(data.Project.Id, attachment), login.Csrf))
        {
            Checks.That(created.StatusCode == HttpStatusCode.Created, "Ticket with upload failed: " + await created.Content.ReadAsStringAsync());
            var ticket = (await created.Content.ReadFromJsonAsync<TicketDto>(Json))!;
            await TicketScenarios(provider, client, login, data, ticket.Id, attachment);
        }
        foreach (var changed in new[]
        {
            attachment with { FileName = "forged.html" }, attachment with { MediaType = "text/html" },
            attachment with { SizeBytes = attachment.SizeBytes + 1 },
            attachment with { Uri = new Uri("attachments/../../outside", UriKind.Relative) },
            attachment with { Uri = AttachmentUris.For(Guid.NewGuid()) }
        })
        {
            using var forged = await Send(client, "/api/tickets", Bug(data.Project.Id, changed), login.Csrf);
            Checks.That(forged.StatusCode == HttpStatusCode.BadRequest, "Forged attachment reference accepted");
        }
        var privateFile = await Checks.InScope(provider, async services =>
        {
            await using var source = new MemoryStream(bytes);
            return await services.GetRequiredService<AttachmentService>().Upload(source, "private.log", "text/plain", data.Manager.Id);
        });
        using (var denied = await client.GetAsync(privateFile.Uri))
            Checks.That(denied.StatusCode == HttpStatusCode.Forbidden, "Another user's private upload leaked over HTTP");
        using (var denied = await Send(client, "/api/tickets", Bug(data.Project.Id, privateFile), login.Csrf))
            Checks.That(denied.StatusCode == HttpStatusCode.Forbidden, "Another user's private upload could be attached");
        using (var oversized = await Upload(client, new byte[AttachmentLimits.MaxFileSize + 1], "large.log", login.Csrf))
            Checks.That(oversized.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge,
                "Oversized attachment accepted");
        await Checks.InScope(provider, async services =>
        {
            var count = Directory.GetFiles(files).Length;
            var service = new AttachmentService(services.GetRequiredService<AttachmentStore>(), new FailingAttachmentRepository(),
                services.GetRequiredService<TicketRepository>(), services.GetRequiredService<AccessPolicy>());
            await using var source = new MemoryStream(bytes);
            await Checks.Throws<CheckFailure>(() => service.Upload(source, "rollback.log", "text/plain", login.EmployeeId));
            Checks.That(Directory.GetFiles(files).Length == count, "Metadata failure left an orphaned file");
        });
        Console.WriteLine("PASS: project teams and member names, attachment HTTP upload/download/ranges/permissions, ticket/comment/verification references, directed/reply notifications and transactional rollback.");
    }

    private static async Task TicketScenarios(ServiceProvider provider, HttpClient client, LoginResponse login,
        CheckData data, Guid ticketId, AttachmentRef attachment)
    {
        await Checks.InScope(provider, async services =>
        {
            var planner = services.GetRequiredService<PlanningService>();
            await planner.AssignTeam(ticketId, data.Team.Id, data.Manager.Id);
            await planner.AssignDevelopers(ticketId, [data.Developer.Id], data.Lead.Id);
            foreach (var actor in new[] { data.Manager.Id, data.Lead.Id, data.Tester.Id })
            {
                var (_, content) = await services.GetRequiredService<AttachmentService>().Download(Id(attachment), actor);
                await content.DisposeAsync();
            }
            var error = await Checks.Throws<ServiceException>(() => services.GetRequiredService<AttachmentService>()
                .Download(Id(attachment), data.Outsider.Id));
            Checks.That(error.StatusCode == 403, "Foreign project could download ticket attachment");
        });
        var parent = await Checks.InScope(provider, async services =>
        {
            await using var source = new MemoryStream("comment file"u8.ToArray());
            var file = await services.GetRequiredService<AttachmentService>().Upload(source, "comment.log", "text/plain", data.Manager.Id);
            var comment = await services.GetRequiredService<DiscussionService>().AddComment(ticketId,
                new CommentDraft("Addressed to tester", login.EmployeeId, Attachments: [file]), data.Manager.Id);
            return (Comment: comment, File: file);
        });
        var notifications = (await client.GetFromJsonAsync<List<Notification>>("/api/notifications?Type=COMMENT_ADDED", Json))!;
        Checks.That(notifications.Any(note => note.TicketId == ticketId && note.TargetCommentId == parent.Comment.Id
            && note.TargetEventId is null && note.Type == EventType.COMMENT_ADDED), "Directed comment missing from notification feed");
        using (var download = await client.GetAsync(parent.File.Uri))
            Checks.That(download.StatusCode == HttpStatusCode.OK, "Comment participant could not download attachment");
        await Checks.InScope(provider, async services =>
        {
            var error = await Checks.Throws<ServiceException>(() => services.GetRequiredService<AttachmentService>()
                .Download(Id(parent.File), data.Tester.Id));
            Checks.That(error.StatusCode == 403, "Comment attachment leaked to a project member outside the discussion");
        });
        using (var directed = await Send(client, $"/api/tickets/{ticketId}/comments",
            new CommentDraft("Question for lead", data.Lead.Id, Attachments: [attachment]), login.Csrf))
        {
            Checks.That(directed.StatusCode == HttpStatusCode.OK, "Addressed comment API failed");
            var comment = (await directed.Content.ReadFromJsonAsync<CommentDto>(Json))!;
            await HasNotification(provider, data.Lead.Id, ticketId, comment.Id);
        }
        using (var reply = await Send(client, $"/api/tickets/{ticketId}/comments",
            new CommentDraft("Reply to manager", data.Developer.Id, parent.Comment.Id), login.Csrf))
        {
            Checks.That(reply.StatusCode == HttpStatusCode.OK, "Reply API failed");
            var comment = (await reply.Content.ReadFromJsonAsync<CommentDto>(Json))!;
            Checks.That(comment.RecipientId == data.Manager.Id, "Reply did not select original author as recipient");
            await HasNotification(provider, data.Manager.Id, ticketId, comment.Id);
            await Checks.InScope(provider, async services => Checks.That(!await services.GetRequiredService<BugTrackerDbContext>()
                .Notifications.AnyAsync(note => note.TargetCommentId == comment.Id && note.RecipientId == data.Developer.Id),
                "Reply notified the overridden recipient"));
        }
        var before = await Checks.InScope(provider, services => services.GetRequiredService<BugTrackerDbContext>()
            .Notifications.CountAsync(note => note.TicketId == ticketId));
        using (var general = await Send(client, $"/api/tickets/{ticketId}/comments", new CommentDraft("General comment"), login.Csrf))
            Checks.That(general.StatusCode == HttpStatusCode.OK, "General comment failed");
        await Checks.InScope(provider, async services => Checks.That(await services.GetRequiredService<BugTrackerDbContext>()
            .Notifications.CountAsync(note => note.TicketId == ticketId) == before, "General comment created a directed notification"));
        await Rollback(provider, ticketId, data.Manager.Id);
        var verificationFile = await Uploaded(client, "verification file"u8.ToArray(), "verification.log", login.Csrf);
        var report = await Checks.InScope(provider, services => services.GetRequiredService<WorkService>().ReadyForVerification(ticketId,
            new HandoffRequest("Fixed", "1.0", [new Uri("https://example.test/commit/features")]), data.Lead.Id));
        using (var verification = await Send(client, $"/api/tickets/{ticketId}/work/verifications",
            new VerificationRequest(report.Id, true, "Confirmed", [verificationFile]), login.Csrf))
            Checks.That(verification.StatusCode == HttpStatusCode.NoContent, "Verification with uploaded file failed");
        await Checks.InScope(provider, async services =>
        {
            var (_, content) = await services.GetRequiredService<AttachmentService>().Download(Id(verificationFile), data.Tester.Id);
            await content.DisposeAsync();
            var ticket = (await services.GetRequiredService<TicketRepository>().FindById(ticketId))!;
            Checks.That(ticket.Events.Count == 4 && ticket.Events.All(item => item.Type != EventType.COMMENT_ADDED),
                "Comments introduced TicketEvent records");
        });
    }

    private static async Task Rollback(ServiceProvider provider, Guid ticketId, Guid recipientId)
    {
        var version = await Checks.InScope(provider, async services =>
        {
            var changes = new TicketChanges(services.GetRequiredService<TicketRepository>(), new FailingNotifications(),
                services.GetRequiredService<CommentRepository>(), services.GetRequiredService<TimeProvider>(), services.GetRequiredService<UnitOfWork>());
            var ticket = await changes.Get(ticketId);
            var original = ticket.Version;
            var comment = new Comment
            {
                Id = Guid.NewGuid(), Author = ticket.Reporter, Body = "notification rollback",
                Recipient = (await services.GetRequiredService<SoftwareRepository>().GetEmployee(recipientId))!,
                CreatedAt = DateTime.UtcNow
            };
            await Checks.Throws<CheckFailure>(() => changes.Save(ticket, ticket.Reporter.Id, comment: comment));
            return original;
        });
        await Checks.InScope(provider, async services =>
        {
            var ticket = (await services.GetRequiredService<TicketRepository>().FindById(ticketId))!;
            Checks.That(ticket.Version == version && ticket.Comments.All(comment => comment.Body != "notification rollback"),
                "Notification failure did not roll back comment and ticket version");
        });
    }

    private static Task HasNotification(ServiceProvider provider, Guid recipientId, Guid ticketId, Guid commentId) =>
        Checks.InScope(provider, async services =>
        {
            var notes = await services.GetRequiredService<NotificationGateway>().ListFor(recipientId,
                new NotificationFilter { Type = EventType.COMMENT_ADDED });
            Checks.That(notes.Count(note => note.TicketId == ticketId && note.TargetCommentId == commentId
                && note.TargetEventId is null) == 1, "Comment notification missing or duplicated");
        });

    private static CreateBugRequest Bug(Guid softwareId, AttachmentRef attachment) => new(softwareId, "Attachment API",
        new BugDetailsRequest("Description", "Expected", "Actual", Priority.HIGH, ["Step"], [attachment]));

    private static Guid Id(AttachmentRef attachment) => AttachmentUris.TryGetId(attachment.Uri, out var id) ? id
        : throw new Exception("Invalid attachment URI");

    private static async Task<AttachmentRef> Uploaded(HttpClient client, byte[] bytes, string name, CsrfTokenResponse csrf)
    {
        using var response = await Upload(client, bytes, name, csrf);
        Checks.That(response.StatusCode == HttpStatusCode.Created, "Upload failed: " + await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AttachmentRef>(Json))!;
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient client, byte[] bytes, string name, CsrfTokenResponse? csrf)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/attachments");
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(file, "file", name);
        request.Content = form;
        if (csrf is not null) request.Headers.Add(csrf.HeaderName, csrf.Token);
        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, string path, object body, CsrfTokenResponse csrf)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: Json) };
        request.Headers.Add(csrf.HeaderName, csrf.Token);
        return await client.SendAsync(request);
    }
}

internal sealed class FailingAttachmentRepository : AttachmentRepository
{
    public Task<UploadedAttachment?> FindById(Guid id) => throw new CheckFailure();
    public Task Save(UploadedAttachment attachment) => throw new CheckFailure();
    public Task<IReadOnlyList<AttachmentUse>> FindUses(Guid id) => throw new CheckFailure();
}
