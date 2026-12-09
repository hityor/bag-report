using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;

namespace bar_report_backend.Services;

public sealed class AccessPolicy(SoftwareRepository software, TeamRepository teams)
{
    public async Task<Employee> RequireSoftwareMember(Guid actorId, Guid softwareId) =>
        await software.FindMember(softwareId, actorId) ?? throw ServiceException.Forbidden();

    public async Task<T> RequireRole<T>(Guid actorId, Guid softwareId) where T : Employee =>
        await RequireSoftwareMember(actorId, softwareId) as T ?? throw ServiceException.Forbidden();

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
        await RequireRole<TeamLead>(actorId, ticket.SoftwareId);
        if (ticket.TeamId is not Guid id || await teams.FindById(id) is not Team team ||
            team.Lead.Id != actorId) throw ServiceException.Forbidden();
        return team;
    }

    public async Task<Employee> RequireParticipant(Guid actorId, BugTicket ticket)
    {
        var member = await RequireSoftwareMember(actorId, ticket.SoftwareId);
        if (ticket.Reporter.Id == actorId || ticket.Assignees.Any(d => d.Id == actorId))
            return member;
        if (member is SoftwareManager && (await GetSoftware(ticket.SoftwareId)).Manager.Id == actorId)
            return member;
        if (member is TeamLead && ticket.TeamId is Guid id && (await teams.FindById(id))?.Lead.Id == actorId)
            return member;
        throw ServiceException.Forbidden();
    }

    public async Task<Employee> GetEmployee(Guid actorId) =>
        await software.GetEmployee(actorId) ?? throw ServiceException.Forbidden();

    public static void RequireSoftwareRegistration(Employee actor)
    {
        if (!actor.CanRegisterSoftware) throw ServiceException.Forbidden();
    }
}
