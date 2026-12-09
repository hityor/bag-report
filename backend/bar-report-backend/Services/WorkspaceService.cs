using System.ComponentModel.DataAnnotations;
using bar_report_backend.Data.Entities;
using bar_report_backend.Data.Notifications;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Models;
using bar_report_backend.Models.Filters;

namespace bar_report_backend.Services;

public sealed class WorkspaceService(AccessPolicy policy, SoftwareRepository software, TicketRepository tickets,
    NotificationGateway notifications)
{
    public async Task<ProfileView> GetProfile(Guid actorId)
    {
        var actor = await policy.GetEmployee(actorId);
        return new ProfileView
        {
            EmployeeId = actor.Id, FirstName = actor.FirstName, LastName = actor.LastName, Email = actor.Email,
            Roles = [actor.GetType().Name], SoftwareIds = (await software.ListFor(actorId)).Select(s => s.Id).ToList(),
            TeamIds = actor switch { Developer dev => dev.TeamIds, TeamLead lead => lead.TeamIds, _ => [] }
        };
    }

    public async Task UpdateProfile(Guid actorId, ProfileRequest input)
    {
        var actor = await policy.GetEmployee(actorId);
        var firstName = Input.Text(input.FirstName, "Имя");
        var lastName = Input.Text(input.LastName, "Фамилия");
        var email = Input.Text(input.Email, "Электронная почта");
        if (!new EmailAddressAttribute().IsValid(email)) throw ServiceException.Invalid("Некорректный адрес почты.");
        actor.FirstName = firstName;
        actor.LastName = lastName;
        actor.Email = email;
        await software.SaveEmployee(actor);
    }

    public async Task<IReadOnlyList<TicketDto>> ListTickets(Guid actorId, TicketFilter filter)
    {
        Input.Page(filter.Page, filter.PageSize);
        if (filter.SoftwareId is Guid id) await policy.RequireSoftwareMember(actorId, id);
        return (await tickets.ListForMember(actorId, filter)).Select(TicketDto.From).ToList();
    }

    public async Task<IReadOnlyList<Notification>> ListNotifications(Guid actorId, NotificationFilter filter)
    {
        Input.Page(filter.Page, filter.PageSize);
        var actor = await policy.GetEmployee(actorId);
        var result = await notifications.ListFor(actorId, filter);
        foreach (var notification in result) AccessPolicy.RequireRecipient(actor, notification);
        return result;
    }

    public Task MarkNotificationRead(Guid id, Guid actorId) => notifications.MarkRead(id, actorId);

    public Task MarkAllNotificationsRead(Guid actorId) => notifications.MarkAllRead(actorId);
}
