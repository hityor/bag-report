using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Storage;
using bar_report_backend.Models;

namespace bar_report_backend.Services;

public sealed class BugReportService(TicketRepository tickets, AccessPolicy policy, TicketChanges changes,
    AttachmentStore files, TimeProvider clock)
{
    public async Task<TicketDto> CreateBug(CreateBugRequest input, Guid actorId)
    {
        var reporter = await policy.RequireRole<Tester>(actorId, input.SoftwareId);
        var title = Input.Text(input.Title, "Название");
        var details = input.Details;
        if (details?.ReproductionSteps is not { Count: > 0 } || details.Priority is not Priority priority || !Enum.IsDefined(priority))
            throw ServiceException.Invalid("Укажите шаги воспроизведения и приоритет.");
        var validated = new BugDetails
        {
            Priority = priority,
            Description = Input.Text(details.Description, "Описание"),
            ExpectedResult = Input.Text(details.ExpectedResult, "Ожидаемый результат"),
            ActualResult = Input.Text(details.ActualResult, "Фактический результат"),
            ReproductionSteps = details.ReproductionSteps.Select(step => Input.Text(step, "Шаг воспроизведения")).ToList(),
            Attachments = await Input.Attachments(details.Attachments, files)
        };
        var ticket = new BugTicket
        {
            Id = Guid.NewGuid(), Number = await tickets.NextNumber(), Title = title, Details = validated,
            Reporter = reporter, SoftwareId = input.SoftwareId, CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        await changes.Save(ticket, actorId, EventType.CREATED, new { ticket.Number, ticket.Title });
        return TicketDto.From(ticket);
    }

    public async Task<TicketDto> Get(Guid ticketId, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        await policy.RequireSoftwareMember(actorId, ticket.SoftwareId);
        return TicketDto.From(ticket);
    }
}
