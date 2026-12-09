using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;

namespace bar_report_backend.Services;

public sealed class PlanningService(TicketChanges changes, AccessPolicy policy, TeamRepository teams,
    TimeProvider clock)
{
    public async Task AssignTeam(Guid ticketId, Guid teamId, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        await policy.RequireManager(actorId, ticket.SoftwareId);
        TicketChanges.RequireOpen(ticket);
        var team = await teams.FindById(teamId) ?? throw ServiceException.Missing("Команда не найдена.");
        if (!await teams.BelongsToSoftware(teamId, ticket.SoftwareId))
            throw ServiceException.Invalid("Команда должна входить в состав ПО.");
        if (ticket.TeamId == teamId) return;
        var previousTeamId = ticket.TeamId;
        ticket.AssignTeam(team);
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
        ticket.ChangeDeadline(deadline);
        await changes.Save(ticket, actorId, EventType.DEADLINE_SET, new { previousDeadline, deadline });
    }

    public async Task SetFixOrder(Guid ticketId, int rank, string reason, Guid actorId)
    {
        var ticket = await changes.Get(ticketId);
        await policy.RequireManager(actorId, ticket.SoftwareId);
        TicketChanges.RequireOpen(ticket);
        if (rank < 1) throw ServiceException.Invalid("Ранг должен быть положительным.");
        var order = new FixOrder { Rank = rank, Reason = Input.Text(reason, "Основание") };
        var previousOrder = ticket.FixOrder;
        if (order == previousOrder) return;
        ticket.SetFixOrder(order.Rank, order.Reason);
        await changes.Save(ticket, actorId);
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
        ticket.AssignDevelopers(developers);
        await changes.Save(ticket, actorId, EventType.DEVELOPER_ASSIGNED, new { previousIds, developerIds = ids });
    }
}
