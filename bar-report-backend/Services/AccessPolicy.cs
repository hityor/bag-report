using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;

namespace bar_report_backend.Services;

public sealed class AccessPolicy(SoftwareRepository software, TeamRepository teams)
{
    public async Task<Employee> RequireSoftwareMember(Guid actorId, Guid softwareId) =>
        await software.FindMember(softwareId, actorId) ?? throw ServiceException.Forbidden();

    public async Task<T> RequireRole<T>(Guid actorId, Guid softwareId) where T : Employee =>
        (T)await RequireRole(actorId, softwareId, typeof(T));

    public async Task<Employee> RequireRole(Guid actorId, Guid softwareId, Type role)
    {
        var actor = await RequireSoftwareMember(actorId, softwareId);
        if (!role.IsInstanceOfType(actor)) throw ServiceException.Forbidden();
        return actor;
    }

    public async Task<Software> GetSoftware(Guid id) =>
        await software.FindById(id) ?? throw ServiceException.Missing("ПО не найдено.");

    public async Task<Software> RequireManager(Guid actorId, Guid softwareId)
    {
        var project = await GetSoftware(softwareId);
        if (project.Manager.Id != actorId) throw ServiceException.Forbidden();
        return project;
    }

    public async Task<Team> RequireTeamLead(Guid actorId, BugTicket ticket)
    {
        var actor = await RequireRole<TeamLead>(actorId, ticket.SoftwareId);
        if (ticket.TeamId is not Guid id || await teams.FindById(id) is not Team team)
            throw ServiceException.Forbidden();
        RequireTeamLead(actor, team);
        return team;
    }

    public static void RequireTeamLead(Employee actor, Team team)
    {
        if (actor is not TeamLead || team.Lead.Id != actor.Id) throw ServiceException.Forbidden();
    }

    public async Task<bool> CanReadTicket(Guid actorId, BugTicket ticket) =>
        await software.FindMember(ticket.SoftwareId, actorId) is not null;

    public async Task<Employee> RequireParticipant(Guid actorId, BugTicket ticket) =>
        await FindParticipant(actorId, ticket) ?? throw ServiceException.Forbidden();

    public async Task<Employee?> FindParticipant(Guid actorId, BugTicket ticket)
    {
        var member = await software.FindMember(ticket.SoftwareId, actorId);
        if (member is null) return null;
        if (ticket.Reporter.Id == actorId || ticket.Assignees.Any(d => d.Id == actorId))
            return member;
        if (member is SoftwareManager && (await GetSoftware(ticket.SoftwareId)).Manager.Id == actorId)
            return member;
        if (member is TeamLead && ticket.TeamId is Guid id && (await teams.FindById(id))?.Lead.Id == actorId)
            return member;
        return null;
    }

    public async Task<Employee> GetEmployee(Guid actorId) =>
        await software.GetEmployee(actorId) ?? throw ServiceException.Forbidden();

    public static void RequireRecipient(Employee actor, Notification notification)
    {
        if (notification.RecipientId != actor.Id) throw ServiceException.Forbidden();
    }

    public static void RequireSoftwareRegistration(Employee actor)
    {
        if (!actor.CanRegisterSoftware) throw ServiceException.Forbidden();
    }
}
