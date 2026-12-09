using bar_report_backend.Data.Entities;
using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/software")]
public sealed class SoftwareController(SoftwareService software) : ApiControllerBase
{
    [HttpPost]
    public Task<Software> AddSoftware(SoftwareRequest request) => software.AddSoftware(request, ActorId);

    [HttpGet]
    public Task<IReadOnlyList<Software>> ListSoftware() => software.ListFor(ActorId);

    [HttpGet("{softwareId:guid}/teams")]
    public Task<IReadOnlyList<TeamDto>> ListTeams(Guid softwareId) => software.ListTeams(softwareId, ActorId);
}
