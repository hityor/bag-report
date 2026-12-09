using bar_report_backend.Data.Entities;

namespace bar_report_backend.Models;

public sealed record TeamDto(Guid Id, string Name, MemberDto Lead, IReadOnlyList<MemberDto> Developers)
{
    public static TeamDto From(Team team) => new(team.Id, team.Name, MemberDto.From(team.Lead),
        team.Developers.OrderBy(member => member.LastName).ThenBy(member => member.FirstName)
            .ThenBy(member => member.Id).Select(MemberDto.From).ToList());
}
