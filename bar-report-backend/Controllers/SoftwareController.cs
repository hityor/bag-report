using bar_report_backend.Models;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace bar_report_backend.Controllers;

[Route("api/software")]
public sealed class SoftwareController(SoftwareService software) : ApiControllerBase
{
    [HttpPost]
    public Task<SoftwareDto> AddSoftware(SoftwareRequest request) => software.AddSoftware(request, ActorId);

    [HttpGet]
    public Task<IReadOnlyList<SoftwareDto>> ListSoftware() => software.ListFor(ActorId);
}
