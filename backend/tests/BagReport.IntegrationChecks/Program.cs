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
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

EncapsulationChecks.Run();
if (args.Contains("--encapsulation-only")) return;

var configuration = new ConfigurationBuilder().AddUserSecrets<BugTrackerDbContextFactory>(optional: true)
    .AddEnvironmentVariables().Build();
var baseConnection = configuration.GetConnectionString("BugTracker")
    ?? throw new InvalidOperationException("Настройте ConnectionStrings:BugTracker или запустите scripts/Start-Database.ps1.");
var databaseName = "bag_report_test_" + Guid.NewGuid().ToString("N");
var adminConnection = new NpgsqlConnectionStringBuilder(baseConnection) { Pooling = false }.ConnectionString;
var connection = new NpgsqlConnectionStringBuilder(baseConnection) { Database = databaseName }.ConnectionString;
var temporaryParent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "bag-report-checks"));
var files = Path.GetFullPath(Path.Combine(temporaryParent, Guid.NewGuid().ToString("N")));
var created = false;
try
{
    await using (var admin = new NpgsqlConnection(adminConnection))
    {
        await admin.OpenAsync();
        await new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin).ExecuteNonQueryAsync();
        created = true;
    }
    var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:BugTracker"] = connection,
        ["Storage:AttachmentsPath"] = files
    }).Build();
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddSingleton<TimeProvider>(new CheckClock());
    services.AddBugTrackerPersistence(settings, AppContext.BaseDirectory).AddBugTrackerApplication();
    await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    await Checks.Run(provider);
    await AuthenticationChecks.Run(provider, connection, files);
    Console.WriteLine("PASS: PostgreSQL repositories, filters, access, transactions, concurrency, notifications, attachments and service lifecycle.");
}
finally
{
    NpgsqlConnection.ClearAllPools();
    if (created && databaseName.StartsWith("bag_report_test_", StringComparison.Ordinal)
        && Guid.TryParseExact(databaseName["bag_report_test_".Length..], "N", out _))
    {
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await new NpgsqlCommand($"DROP DATABASE \"{databaseName}\" WITH (FORCE)", admin).ExecuteNonQueryAsync();
    }
    if (files.StartsWith(temporaryParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
        && Guid.TryParseExact(Path.GetFileName(files), "N", out _) && Directory.Exists(files)) Directory.Delete(files, recursive: true);
}

internal static class Checks
{
    public static void That(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static async Task<TException> Throws<TException>(Func<Task> action) where TException : Exception
    {
        try { await action(); }
        catch (TException error) { return error; }
        throw new Exception($"Expected {typeof(TException).Name}");
    }

    public static async Task<T> InScope<T>(ServiceProvider provider, Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = provider.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public static async Task InScope(ServiceProvider provider, Func<IServiceProvider, Task> action)
    {
        await using var scope = provider.CreateAsyncScope();
        await action(scope.ServiceProvider);
    }

    public static async Task Run(ServiceProvider provider)
    {
        var fixture = await InScope(provider, async services =>
        {
            var db = services.GetRequiredService<BugTrackerDbContext>();
            await db.Database.MigrateAsync();
            var fixture = new CheckData();
            db.AddRange(fixture.Project, fixture.HiddenProject, fixture.Team, fixture.SecondTeam, fixture.HiddenTeam);
            db.Employees.AddRange(fixture.Tester, fixture.Outsider);
            await db.SaveChangesAsync();
            return fixture;
        });
        await InScope(provider, async services =>
        {
            var software = services.GetRequiredService<SoftwareRepository>();
            foreach (var employee in new Employee[] { fixture.Manager, fixture.Tester, fixture.Lead, fixture.Developer })
            {
                var accessible = await software.ListFor(employee.Id);
                That(accessible.Count == 1 && accessible[0].Id == fixture.Project.Id, $"Incorrect software membership: {employee.GetType().Name}");
                That((await software.FindMember(fixture.Project.Id, employee.Id))?.Id == employee.Id, "Member not found");
            }
            That(await software.FindMember(fixture.Project.Id, fixture.Outsider.Id) is null, "Outsider gained project access");
            var teams = services.GetRequiredService<TeamRepository>();
            That(await teams.BelongsToSoftware(fixture.Team.Id, fixture.Project.Id), "Team membership missing");
            That(!await teams.BelongsToSoftware(fixture.HiddenTeam.Id, fixture.Project.Id), "Foreign team accepted");
            That(await teams.HasDeveloper(fixture.Team.Id, fixture.Developer.Id), "Developer membership missing");
        });
        var numbers = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(() =>
            InScope(provider, services => services.GetRequiredService<TicketRepository>().NextNumber()))));
        That(numbers.Distinct().Count() == numbers.Length, "Parallel number reservation produced duplicates");
        var attachment = await InScope(provider, async services =>
        {
            var attachments = services.GetRequiredService<AttachmentService>();
            await using var source = new MemoryStream("file contents"u8.ToArray());
            var file = await attachments.Upload(fixture.Project.Id, fixture.Tester.Id, source, "screen.txt", "text/plain", default);
            That(AttachmentUpload.TryGetId(file.Uri, out var id), "Attachment ID missing");
            var downloaded = await attachments.Download(id, fixture.Tester.Id);
            await using var loaded = downloaded.Content;
            That(loaded.Length == file.SizeBytes, "Attachment round trip failed");
            That((await Throws<ServiceException>(() => attachments.Download(id, fixture.Manager.Id))).StatusCode == 404,
                "Another project member could access the pending upload");
            await Throws<ServiceException>(() => attachments.Resolve([file], fixture.Project.Id, fixture.Manager.Id));
            await Throws<ServiceException>(() => attachments.Resolve(
                [file with { Uri = new Uri("attachments/../../outside", UriKind.Relative) }], fixture.Project.Id, fixture.Tester.Id));
            await Throws<ServiceException>(() => attachments.Resolve([file with { Uri = new Uri("file:///outside") }],
                fixture.Project.Id, fixture.Tester.Id));
            return file;
        });
        var ticketId = await InScope(provider, async services =>
        {
            var request = new CreateBugRequest(fixture.Project.Id, "Ошибка 50%_ в форме", new BugDetailsRequest(
                "Description", "Expected", "Actual", Priority.HIGH, ["Open", "Click"],
                [attachment with { FileName = "ignored.txt", SizeBytes = 123 }]));
            var ticket = await services.GetRequiredService<BugReportService>().CreateBug(request, fixture.Tester.Id);
            That(ticket.Events.Count == 0, "Creation invented an event");
            return ticket.Id;
        });
        await InScope(provider, async services =>
        {
            var planner = services.GetRequiredService<PlanningService>();
            await planner.AssignTeam(ticketId, fixture.Team.Id, fixture.Manager.Id);
            await planner.AssignDevelopers(ticketId, [fixture.Developer.Id], fixture.Lead.Id);
            await planner.SetDeadline(ticketId, new DateOnly(2026, 12, 20), fixture.Manager.Id);
            await planner.SetFixOrder(ticketId, 2, "Queue", fixture.Manager.Id);
        });
        await InScope(provider, async services =>
        {
            var repository = services.GetRequiredService<TicketRepository>();
            var ticket = (await repository.FindById(ticketId))!;
            That(ticket.Status == BugStatus.IN_PROGRESS && ticket.Assignees.Single().Id == fixture.Developer.Id, "Ticket assignments did not persist");
            That(ticket.Details.Attachments.Single().Uri == attachment.Uri && ticket.Events.Count == 3, "Details or events lost");
            That(ticket.Details.Attachments.Single().FileName == attachment.FileName, "Untrusted attachment metadata was stored");
            That((await repository.ListForMember(fixture.Developer.Id, new TicketFilter { Search = "ошибка 50%_" })).Single().Id == ticketId, "Case-insensitive literal search failed");
            That((await repository.ListForMember(fixture.Tester.Id, new TicketFilter { Status = BugStatus.IN_PROGRESS, Priority = Priority.HIGH, TeamId = fixture.Team.Id })).Count == 1, "Ticket filters failed");
            That((await repository.ListForMember(fixture.Outsider.Id, new TicketFilter())).Count == 0, "Foreign tickets leaked");
            That((await repository.ListForMember(fixture.Tester.Id, new TicketFilter { Page = 2, PageSize = 1 })).Count == 0, "Paging failed");
        });
        var reportAttachment = await InScope(provider, async services =>
        {
            var attachments = services.GetRequiredService<AttachmentService>();
            await using var source = new MemoryStream("report file"u8.ToArray());
            var file = await attachments.Upload(fixture.Project.Id, fixture.Developer.Id, source, "report.txt", "text/plain", default);
            var work = services.GetRequiredService<WorkService>();
            var comment = await work.SubmitReport(ticketId, new CommentDraft("Progress", Attachments: [file]), fixture.Developer.Id);
            That(comment.Recipient?.Id == fixture.Lead.Id, "Developer report recipient incorrect");
            var notification = (await services.GetRequiredService<NotificationGateway>().ListFor(fixture.Lead.Id,
                new NotificationFilter { Type = EventType.COMMENT_ADDRESSED })).Single();
            That(notification.TargetCommentId == comment.Id && notification.TicketId == ticketId, "Missing report notification link");
            await work.MarkDelay(ticketId, "Need time", new DateOnly(2026, 12, 22), fixture.Lead.Id);
            await work.MarkFailed(ticketId, "Blocked", fixture.Lead.Id);
            return file;
        });
        var reportId = await InScope(provider, async services =>
        {
            var ticket = (await services.GetRequiredService<TicketRepository>().FindById(ticketId))!;
            That(ticket.ExtensionRequests.Single().ProposedDate == new DateOnly(2026, 12, 22)
                && ticket.Deadline == new DateOnly(2026, 12, 20) && ticket.Events.Count == 3, "Delay or failure history incorrect");
            var comments = await services.GetRequiredService<CommentRepository>().ListByTicket(ticketId);
            That(comments.Single().Attachments.Single().Uri == reportAttachment.Uri, "Comment attachment lost");
            return (await services.GetRequiredService<WorkService>().ReadyForVerification(ticketId,
                new HandoffRequest("Fixed", "1.0", [new Uri("https://example.test/commit/1")]), fixture.Lead.Id)).Id;
        });
        await InScope(provider, async services =>
        {
            await using var source = new MemoryStream("verification file"u8.ToArray());
            var file = await services.GetRequiredService<AttachmentService>().Upload(
                fixture.Project.Id, fixture.Tester.Id, source, "check.txt", "text/plain", default);
            await services.GetRequiredService<WorkService>().RecordVerification(ticketId,
                new VerificationRequest(reportId, false, "Still broken", [file]), fixture.Tester.Id);
        });
        var report2 = await InScope(provider, async services =>
        {
            var ticket = (await services.GetRequiredService<TicketRepository>().FindById(ticketId))!;
            That(ticket.Status == BugStatus.REWORK && ticket.CurrentReview is null
                && ticket.Reports.Single().Verification is { Passed: false }, "Failed verification did not persist");
            return await services.GetRequiredService<WorkService>().ReadyForVerification(ticketId,
                new HandoffRequest("Fixed again", "2.0", [new Uri("https://example.test/commit/2")]), fixture.Lead.Id);
        });
        await InScope(provider, services => services.GetRequiredService<WorkService>().RecordVerification(ticketId,
            new VerificationRequest(report2.Id, true, "Verified"), fixture.Tester.Id));
        await InScope(provider, async services =>
        {
            var ticket = (await services.GetRequiredService<TicketRepository>().FindById(ticketId))!;
            That(ticket.Status == BugStatus.CLOSED && ticket.Reports.Count == 2 && ticket.CurrentReview is null, "Final lifecycle state incorrect");
            That(ticket.Reports.All(report => report.SubmittedBy.Id == fixture.Lead.Id && report.Verification?.Tester.Id == fixture.Tester.Id), "Report role links lost");
            var gateway = services.GetRequiredService<NotificationGateway>();
            var mine = await gateway.ListFor(fixture.Tester.Id, new NotificationFilter());
            That(mine.Count > 0 && mine.All(note => note.RecipientId == fixture.Tester.Id && note.TargetEventId is not null), "Notification publishing failed");
            var recipientOnly = await Throws<KeyNotFoundException>(() => gateway.MarkRead(mine[0].Id, fixture.Outsider.Id));
            await gateway.MarkRead(mine[0].Id, fixture.Tester.Id);
            That((await gateway.ListFor(fixture.Tester.Id, new NotificationFilter { IsRead = true })).Count == 1, "Read flag did not persist");
            await gateway.MarkAllRead(fixture.Tester.Id);
            That((await gateway.ListFor(fixture.Tester.Id, new NotificationFilter { IsRead = false })).Count == 0, "Mark-all failed");
        });
        await Concurrency(provider, ticketId);
        await Detached(provider, ticketId);
        await Rollback(provider, fixture);
        await Sorting(provider, fixture);
        await CheckAttachmentsAndReplies(provider, fixture, ticketId, attachment);
        await InScope(provider, async services =>
        {
            var createdProject = await services.GetRequiredService<SoftwareService>().AddSoftware(
                new SoftwareRequest("New project", "Description", "UTC"), fixture.Manager.Id);
            That((await services.GetRequiredService<SoftwareRepository>().GetEmployee(fixture.Manager.Id) as SoftwareManager)!
                .ManagedSoftwareIds.Contains(createdProject.Id), "Manager membership did not save");
        });
        var employee = new Developer(Guid.NewGuid(), "New", "Employee", "new@example.test");
        await InScope(provider, services => services.GetRequiredService<SoftwareRepository>().SaveEmployee(employee));
        employee.UpdateProfile("Detached edit", employee.LastName, employee.Email);
        await InScope(provider, services => services.GetRequiredService<SoftwareRepository>().SaveEmployee(employee));
        await InScope(provider, async services =>
        {
            var repository = services.GetRequiredService<SoftwareRepository>();
            That((await repository.GetEmployee(employee.Id))?.FirstName == "Detached edit", "Employee insert/update failed");
            var tester = (await repository.GetEmployee(fixture.Tester.Id))!;
            tester.UpdateProfile(tester.FirstName, tester.LastName, fixture.Manager.Email);
            var duplicate = await Throws<DbUpdateException>(() => repository.SaveEmployee(tester));
            That(duplicate.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }, "Email uniqueness missing");
        });
    }

    private static Task CheckAttachmentsAndReplies(ServiceProvider provider, CheckData fixture, Guid ticketId, AttachmentRef attachment) =>
        InScope(provider, async services =>
        {
            var software = services.GetRequiredService<SoftwareService>();
            var teams = await software.ListTeams(fixture.Project.Id, fixture.Lead.Id);
            That(teams.Count == 2 && teams.All(team => team.Lead.Id == fixture.Lead.Id
                && team.Developers.Single().Id == fixture.Developer.Id), "Incorrect team roster");
            That((await Throws<ServiceException>(() => software.ListTeams(fixture.Project.Id, fixture.Outsider.Id))).StatusCode == 403,
                "Foreign team roster leaked");

            var attachments = services.GetRequiredService<AttachmentService>();
            That(AttachmentUpload.TryGetId(attachment.Uri, out var linkedId), "Linked attachment ID missing");
            await using var linked = (await attachments.Download(linkedId, fixture.Manager.Id)).Content;
            await Throws<ServiceException>(() => attachments.Download(linkedId, fixture.Outsider.Id));
            await Throws<ServiceException>(() => attachments.Resolve([attachment], fixture.Project.Id, fixture.Tester.Id));
            await using var oversized = new MemoryStream(new byte[AttachmentStorageSettings.MaxFileBytes + 1]);
            That((await Throws<ServiceException>(() => attachments.Upload(fixture.Project.Id, fixture.Tester.Id,
                oversized, "big.log", null, default))).StatusCode == 413, "File size limit failed");

            await using var abandoned = new MemoryStream("abandoned"u8.ToArray());
            var pending = await attachments.Upload(fixture.Project.Id, fixture.Tester.Id, abandoned, "draft.txt", null, default);
            That(AttachmentUpload.TryGetId(pending.Uri, out var pendingId), "Pending attachment ID missing");
            var db = services.GetRequiredService<BugTrackerDbContext>();
            var clock = services.GetRequiredService<TimeProvider>();
            await db.AttachmentUploads.Where(upload => upload.Id == pendingId || upload.Id == linkedId)
                .ExecuteUpdateAsync(update => update.SetProperty(upload => upload.ExpiresAt, clock.GetUtcNow().AddHours(-1)));
            await attachments.RemoveExpired(default);
            var files = services.GetRequiredService<AttachmentStore>();
            That(files.Open(pendingId) is null && !await db.AttachmentUploads.AnyAsync(upload => upload.Id == pendingId),
                "Expired temporary upload survived cleanup");
            await using var persisted = (await attachments.Download(linkedId, fixture.Manager.Id)).Content;

            var legacyId = Guid.NewGuid();
            That(await files.TrySave(legacyId, "legacy"u8.ToArray(), default), "Could not prepare a legacy file");
            var legacy = new AttachmentRef
            {
                Uri = AttachmentUpload.ReferenceUri(legacyId), FileName = "legacy.txt", MediaType = "text/plain", SizeBytes = 6
            };
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "BugTickets_Attachments" ("Id", "BugTicketId", "Uri", "FileName", "MediaType", "SizeBytes")
                VALUES ({Guid.NewGuid()}, {ticketId}, {legacy.Uri.OriginalString}, {legacy.FileName}, {legacy.MediaType}, {legacy.SizeBytes})
                """);
            var legacyDownload = await attachments.Download(legacyId, fixture.Manager.Id);
            await using var legacyStream = legacyDownload.Content;
            That(legacyStream.Length == legacy.SizeBytes && legacyDownload.Reference.FileName == legacy.FileName,
                "Existing attachment no longer downloads");
            await Throws<ServiceException>(() => attachments.Download(legacyId, fixture.Outsider.Id));

            var discussion = services.GetRequiredService<DiscussionService>();
            var parent = await discussion.AddComment(ticketId, new CommentDraft("Directed comment", fixture.Manager.Id), fixture.Tester.Id);
            var reply = await discussion.AddComment(ticketId, new CommentDraft("Reply", fixture.Manager.Id, parent.Id), fixture.Manager.Id);
            await discussion.AddComment(ticketId, new CommentDraft("Public comment"), fixture.Manager.Id);
            var notifications = services.GetRequiredService<NotificationGateway>();
            var note = (await notifications.ListFor(fixture.Manager.Id,
                new NotificationFilter { Type = EventType.COMMENT_ADDRESSED })).Single();
            That(note.TargetCommentId == parent.Id && note.TargetEventId is null, "Incorrect addressed comment target");
            note = (await notifications.ListFor(fixture.Tester.Id,
                new NotificationFilter { Type = EventType.COMMENT_REPLIED })).Single();
            That(note.TargetCommentId == reply.Id && note.TargetEventId is null && reply.Recipient?.Id == fixture.Tester.Id,
                "Reply notification did not target the parent author");
        });

    private static async Task Concurrency(ServiceProvider provider, Guid ticketId)
    {
        await using var scope1 = provider.CreateAsyncScope();
        await using var scope2 = provider.CreateAsyncScope();
        var first = scope1.ServiceProvider.GetRequiredService<TicketRepository>();
        var second = scope2.ServiceProvider.GetRequiredService<TicketRepository>();
        var ticket1 = (await first.FindById(ticketId))!; var ticket2 = (await second.FindById(ticketId))!;
        var version = ticket1.Version;
        scope1.ServiceProvider.GetRequiredService<BugTrackerDbContext>().Entry(ticket1).Property(x => x.Deadline).CurrentValue = new DateOnly(2027, 1, 1);
        scope1.ServiceProvider.GetRequiredService<BugTrackerDbContext>().Entry(ticket1).Property(x => x.Version).CurrentValue++;
        await first.Save(ticket1, version);
        scope2.ServiceProvider.GetRequiredService<BugTrackerDbContext>().Entry(ticket2).Property(x => x.Deadline).CurrentValue = new DateOnly(2027, 1, 2);
        scope2.ServiceProvider.GetRequiredService<BugTrackerDbContext>().Entry(ticket2).Property(x => x.Version).CurrentValue++;
        await Throws<DbUpdateConcurrencyException>(() => second.Save(ticket2, version));
    }

    private static async Task Rollback(ServiceProvider provider, CheckData fixture)
    {
        var id = await InScope(provider, async services => (await services.GetRequiredService<BugReportService>().CreateBug(
            new CreateBugRequest(fixture.Project.Id, "Rollback", new BugDetailsRequest("D", "E", "A", Priority.LOW, ["Step"])), fixture.Tester.Id)).Id);
        await InScope(provider, async services =>
        {
            var db = services.GetRequiredService<BugTrackerDbContext>();
            var changes = new TicketChanges(services.GetRequiredService<TicketRepository>(), new FailingNotifications(),
                services.GetRequiredService<CommentRepository>(), services.GetRequiredService<TimeProvider>(),
                services.GetRequiredService<UnitOfWork>(), services.GetRequiredService<AttachmentService>());
            var ticket = await changes.Get(id);
            ticket.AssignTeam((await services.GetRequiredService<TeamRepository>().FindById(fixture.Team.Id))!);
            await Throws<CheckFailure>(() => changes.Save(ticket, fixture.Manager.Id, EventType.TEAM_ASSIGNED, new { teamId = fixture.Team.Id }));
            var cleanTicket = await changes.Get(id);
            var comment = new Comment(Guid.NewGuid(), (await db.Employees.FindAsync(fixture.Manager.Id))!,
                cleanTicket.Reporter, null, "Rollback comment",
                services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime, []);
            await Throws<CheckFailure>(() => changes.Save(cleanTicket, fixture.Manager.Id, comment: comment));
            That(!(await services.GetRequiredService<CommentRepository>().ListByTicket(id)).Any(), "Notification failure committed the comment");
        });
        await InScope(provider, async services =>
        {
            var ticket = (await services.GetRequiredService<TicketRepository>().FindById(id))!;
            That(ticket.Status == BugStatus.NEW && ticket.TeamId is null && ticket.Version == 1 && ticket.Events.Count == 0, "Failed notification did not roll back ticket/event");
        });
    }

    private static async Task Detached(ServiceProvider provider, Guid id)
    {
        var ticket = await InScope(provider, async services =>
        {
            var value = (await services.GetRequiredService<TicketRepository>().FindById(id))!;
            services.GetRequiredService<BugTrackerDbContext>().Entry(value).Property(x => x.Version).CurrentValue++;
            return value;
        });
        var version = ticket.Version - 1;
        ticket.Details = ticket.Details with { Description = "Updated details" };
        await InScope(provider, services => services.GetRequiredService<TicketRepository>().Save(ticket, version));
        await InScope(provider, async services =>
        {
            var saved = (await services.GetRequiredService<TicketRepository>().FindById(id))!;
            That(saved.Assignees.Select(x => x.Id).SequenceEqual(ticket.Assignees.Select(x => x.Id)) && saved.Reports.Count == 2,
                "Detached aggregate relationships were not merged");
            That(saved.Details.Description == "Updated details" && saved.Details.Attachments.Count == 1
                && saved.Comments.Single().Attachments.Count == 1, "Detached owned values were duplicated or lost");
        });
    }

    private static async Task Sorting(ServiceProvider provider, CheckData fixture)
    {
        var ids = new List<Guid>();
        foreach (var (name, priority, rank) in new (string, Priority, int?)[]
        {
            ("Sort high", Priority.HIGH, 1), ("Sort low", Priority.LOW, 1),
            ("Sort medium", Priority.MEDIUM, 1), ("Sort critical", Priority.CRITICAL, 1), ("Sort unranked", Priority.CRITICAL, null)
        })
        {
            var id = await InScope(provider, async services =>
            {
                var ticket = await services.GetRequiredService<BugReportService>().CreateBug(new CreateBugRequest(fixture.Project.Id,
                    name, new BugDetailsRequest("D", "E", "A", priority, ["Step"])), fixture.Tester.Id);
                if (rank is int value) await services.GetRequiredService<PlanningService>().SetFixOrder(ticket.Id, value, "Test", fixture.Manager.Id);
                return ticket.Id;
            });
            ids.Add(id);
        }
        await InScope(provider, async services =>
        {
            var ordered = await services.GetRequiredService<TicketRepository>().ListForMember(fixture.Manager.Id, new TicketFilter { Search = "Sort" });
            That(ordered.Select(ticket => ticket.Id).SequenceEqual(new[] { ids[3], ids[0], ids[2], ids[1], ids[4] }), "Rank/priority sorting incorrect");
        });
    }
}

internal sealed class CheckClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
}

internal sealed class CheckData
{
    public SoftwareManager Manager { get; }
    public Tester Tester { get; }
    public Tester Outsider { get; }
    public TeamLead Lead { get; }
    public Developer Developer { get; }
    public Team Team { get; }
    public Team SecondTeam { get; }
    public Team HiddenTeam { get; }
    public Software Project { get; }
    public Software HiddenProject { get; }
    public CheckData()
    {
        var teamId = Guid.NewGuid();
        var secondTeamId = Guid.NewGuid();
        var hiddenTeamId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var hiddenProjectId = Guid.NewGuid();
        Manager = new(Guid.NewGuid(), "M", "Manager", "m@example.test", true, [projectId]);
        Tester = new(Guid.NewGuid(), "T", "Tester", "t@example.test", softwareIds: [projectId]);
        Outsider = new(Guid.NewGuid(), "O", "Outside", "o@example.test", softwareIds: [hiddenProjectId]);
        Lead = new(Guid.NewGuid(), "L", "Lead", "l@example.test", teamIds: [teamId, secondTeamId]);
        Developer = new(Guid.NewGuid(), "D", "Developer", "d@example.test", teamIds: [teamId, secondTeamId]);
        var hiddenLead = new TeamLead(Guid.NewGuid(), "L2", "Lead", "l2@example.test", teamIds: [hiddenTeamId]);
        var hiddenDev = new Developer(Guid.NewGuid(), "D2", "Developer", "d2@example.test", teamIds: [hiddenTeamId]);
        var hiddenManager = new SoftwareManager(Guid.NewGuid(), "M2", "Manager", "m2@example.test", managedSoftwareIds: [hiddenProjectId]);
        Team = new(teamId, "Team", Lead, [Developer]);
        SecondTeam = new(secondTeamId, "Second", Lead, [Developer]);
        HiddenTeam = new(hiddenTeamId, "Foreign team", hiddenLead, [hiddenDev]);
        Project = new(projectId, "Project", "Main", "UTC", Manager, [Tester.Id], [Team.Id, SecondTeam.Id]);
        HiddenProject = new(hiddenProjectId, "Foreign", "Hidden", "UTC", hiddenManager, [Outsider.Id], [HiddenTeam.Id]);
    }
}

internal sealed class CheckFailure : Exception;
internal sealed class FailingNotifications : NotificationGateway
{
    public Task Publish(Guid ticketId, TicketEvent ticketEvent) => throw new CheckFailure();
    public Task Notify(Notification notification) => throw new CheckFailure();
    public Task<IReadOnlyList<Notification>> ListFor(Guid recipientId, NotificationFilter filter) => throw new CheckFailure();
    public Task MarkRead(Guid id, Guid recipientId) => throw new CheckFailure();
    public Task MarkAllRead(Guid recipientId) => throw new CheckFailure();
}
