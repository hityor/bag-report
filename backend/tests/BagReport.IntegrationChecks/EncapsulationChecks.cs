using System.Reflection;
using System.Text.Json;
using bar_report_backend.Data;
using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

internal static class EncapsulationChecks
{
    public static void Run()
    {
        var privateFields = new Dictionary<Type, string[]>
        {
            [typeof(BugTicket)] = ["id", "number", "title", "softwareId", "reporter", "teamId", "deadline", "status", "outcomeReason", "fixOrder", "createdAt", "updatedAt", "version", "currentReview", "assignees"],
            [typeof(WorkReport)] = ["id", "submittedBy", "summary", "releaseVersion", "submittedAt", "commitLinks"],
            [typeof(Verification)] = ["id", "tester", "passed", "details", "checkedAt", "attachments"],
            [typeof(Software)] = ["id", "name", "description", "timeZone", "manager", "testerIds", "teamIds"],
            [typeof(Team)] = ["id", "name", "lead", "developers"],
            [typeof(Employee)] = ["id", "firstName", "lastName", "email", "canRegisterSoftware"],
            [typeof(SoftwareManager)] = ["managedSoftwareIds"], [typeof(Tester)] = ["softwareIds"],
            [typeof(Developer)] = ["teamIds"], [typeof(TeamLead)] = ["teamIds"],
            [typeof(ExtensionRequest)] = ["id", "lead", "reason", "proposedDate", "requestedAt"],
            [typeof(Comment)] = ["id", "author", "recipient", "replyToId", "body", "createdAt", "attachments"],
            [typeof(Notification)] = ["id", "recipientId", "ticketId", "targetCommentId", "targetEventId", "type", "title", "body", "createdAt", "readAt"],
            [typeof(TicketEvent)] = ["id", "type", "actorId", "occurredAt", "changes"]
        };
        foreach (var (type, fields) in privateFields)
        foreach (var field in fields)
        {
            var member = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Checks.That(member is { IsPrivate: true }, $"{type.Name}.{field} must be a private field");
            var property = type.GetProperty(char.ToUpperInvariant(field[0]) + field[1..]);
            Checks.That(property?.SetMethod?.IsPublic != true, $"{type.Name}.{field} has a public setter");
        }

        var teamId = Guid.NewGuid();
        var developer = new Developer(Guid.NewGuid(), "D", "D", "d@test", teamIds: [teamId]);
        var lead = new TeamLead(Guid.NewGuid(), "L", "L", "l@test", teamIds: [teamId]);
        var tester = new Tester(Guid.NewGuid(), "T", "T", "t@test");
        var team = new Team(teamId, "Team", lead, [developer]);
        var ticket = new BugTicket(Guid.NewGuid(), "BUG-1", "Test", Guid.NewGuid(), tester,
            new BugDetails { Description = "D", ExpectedResult = "E", ActualResult = "A" }, DateTime.UtcNow);
        ticket.AssignTeam(team);
        var selection = new List<Developer> { developer };
        ticket.AssignDevelopers(selection);
        selection.Clear();
        Checks.That(ticket.Assignees.Count == 1 && ticket.Status == BugStatus.IN_PROGRESS, "Assignment was not isolated");
        Checks.That(ticket.Assignees is not List<Developer>, "Assignees expose the backing list");
        var links = new List<Uri> { new("https://example.test/commit") };
        var report = new WorkReport(Guid.NewGuid(), lead, "Fixed", "1", DateTime.UtcNow, links);
        links.Clear();
        Checks.That(report.CommitLinks.Count == 1 && report.CommitLinks is not List<Uri>, "Commit links were not isolated");
        ticket.ReadyForVerification(report);
        ticket.ApplyVerification(new Verification(Guid.NewGuid(), tester, true, null, DateTime.UtcNow, []));
        Checks.That(ticket.Status == BugStatus.CLOSED && ticket.CurrentReview is null, "Verification transition failed");
        var changes = new Dictionary<string, JsonElement> { ["old"] = JsonSerializer.SerializeToElement(1) };
        var ticketEvent = new TicketEvent(Guid.NewGuid(), EventType.TEAM_ASSIGNED, tester.Id, DateTime.UtcNow, changes);
        changes.Clear();
        Checks.That(ticketEvent.Changes.Count == 1 && ticketEvent.Changes is not Dictionary<string, JsonElement>, "Event changes were not isolated");
        var options = new DbContextOptionsBuilder<BugTrackerDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused").Options;
        using var db = new BugTrackerDbContext(options);
        Checks.That(!db.Database.HasPendingModelChanges(), "EF model differs from the existing migration snapshot");
        Console.WriteLine("PASS: private fields, protected collections, ticket transitions and EF model snapshot.");
    }
}
