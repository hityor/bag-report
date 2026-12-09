using System.Transactions;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Models;

namespace bar_report_backend.Services;

public sealed class SoftwareService(SoftwareRepository software, AccessPolicy policy)
{
    public async Task<SoftwareDto> AddSoftware(SoftwareRequest input, Guid actorId)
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
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        manager.ManagedSoftwareIds.Add(project.Id);
        await software.Save(project);
        await software.SaveEmployee(manager);
        transaction.Complete();
        return SoftwareDto.From(project);
    }

    public async Task<IReadOnlyList<SoftwareDto>> ListFor(Guid actorId) =>
        (await software.ListFor(actorId)).Select(SoftwareDto.From).ToList();
}
