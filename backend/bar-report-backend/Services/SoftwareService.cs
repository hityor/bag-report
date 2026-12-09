using bar_report_backend.Data.Transactions;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Models;

namespace bar_report_backend.Services;

public sealed class SoftwareService(SoftwareRepository software, TeamRepository teams, AccessPolicy policy, UnitOfWork unitOfWork)
{
    public async Task<Software> AddSoftware(SoftwareRequest input, Guid actorId)
    {
        var actor = await policy.GetEmployee(actorId);
        AccessPolicy.RequireSoftwareRegistration(actor);
        var manager = (input.ManagerId is Guid id && id != actorId ? await software.GetEmployee(id) : actor)
            as SoftwareManager ?? throw ServiceException.Invalid("Выберите руководителя ПО.");
        var timeZone = Input.Text(input.TimeZone, "Часовой пояс");
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
            throw ServiceException.Invalid("Неизвестный часовой пояс.");
        var project = new Software
        {
            Id = Guid.NewGuid(), Name = Input.Text(input.Name, "Название ПО"),
            Description = input.Description.Trim(), TimeZone = timeZone, Manager = manager
        };
        await unitOfWork.Execute(async () =>
        {
            manager.ManagedSoftwareIds.Add(project.Id);
            await software.Save(project);
            await software.SaveEmployee(manager);
        });
        return project;
    }

    public Task<IReadOnlyList<Software>> ListFor(Guid actorId) => software.ListFor(actorId);

    public async Task<IReadOnlyList<TeamDto>> ListTeams(Guid softwareId, Guid actorId)
    {
        await policy.RequireSoftwareMember(actorId, softwareId);
        var project = await policy.GetSoftware(softwareId);
        return (await teams.ListByIds(project.TeamIds)).Select(TeamDto.From).ToList();
    }
}
