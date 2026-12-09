using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Models;

namespace bar_report_backend.Services;

public sealed class PlanningService(TicketChanges changes, AccessPolicy policy, TeamRepository teams,
    TimeProvider clock)
{
    public async Task AssignTeam(Guid ticketId, Guid teamId, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        await policy.RequireManager(actorId, ticket.SoftwareId);
        TicketChanges.RequireOpen(ticket);
        if (!await teams.BelongsToSoftware(teamId, ticket.SoftwareId))
            throw ServiceException.Invalid("Команда должна входить в состав ПО.");
        if (ticket.TeamId == teamId) return;
        var previousTeamId = ticket.TeamId;
        ticket.TeamId = teamId;
        ticket.Assignees.Clear();
        ticket.CurrentReview = null;
        ticket.OutcomeReason = null;
        ticket.Status = BugStatus.TEAM_ASSIGNED;
        await changes.Save(ticket, actorId, EventType.TEAM_ASSIGNED, new { previousTeamId, teamId });
    }

    public async Task SetDeadline(Guid ticketId, DateOnly deadline, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        var project = await policy.RequireManager(actorId, ticket.SoftwareId);
        TicketChanges.RequireOpen(ticket);
        if (deadline < Input.Today(project, clock))
            throw ServiceException.Invalid("Дедлайн должен быть сегодня или позже.");
        if (ticket.Deadline == deadline) return;
        var previousDeadline = ticket.Deadline;
        ticket.Deadline = deadline;
        await changes.Save(ticket, actorId, EventType.DEADLINE_CHANGED, new { previousDeadline, deadline });
    }

    public async Task SetFixOrder(Guid ticketId, FixOrderRequest input, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        await policy.RequireManager(actorId, ticket.SoftwareId);
        TicketChanges.RequireOpen(ticket);
        if (input.Rank < 1) throw ServiceException.Invalid("Ранг должен быть положительным.");
        var order = new FixOrder { Rank = input.Rank, Reason = Input.Text(input.Reason, "Основание") };
        var previousOrder = ticket.FixOrder;
        if (order == previousOrder) return;
        ticket.FixOrder = order;
        await changes.Save(ticket, actorId, EventType.FIX_ORDER_CHANGED, new { previousOrder, order });
    }

    public async Task AssignDevelopers(Guid ticketId, IReadOnlyList<Guid> developerIds, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        var team = await policy.RequireTeamLead(actorId, ticket);
        TicketChanges.RequireTeamWork(ticket);
        if (developerIds is not { Count: > 0 }) throw ServiceException.Invalid("Выберите исполнителей.");
        var ids = developerIds.ToHashSet();
        var developers = team.Developers.Where(d => ids.Contains(d.Id)).ToList();
        if (developers.Count != ids.Count) throw ServiceException.Invalid("Все исполнители должны входить в команду.");
        var previousIds = ticket.Assignees.Select(d => d.Id).ToArray();
        if (ids.SetEquals(previousIds)) return;
        ticket.Assignees.Clear();
        ticket.Assignees.AddRange(developers);
        if (ticket.Status == BugStatus.TEAM_ASSIGNED) ticket.Status = BugStatus.IN_PROGRESS;
        await changes.Save(ticket, actorId, EventType.DEVELOPERS_ASSIGNED, new { previousIds, developerIds = ids });
    }
}
