using System.ComponentModel.DataAnnotations;

namespace bar_report_backend.Models;

public sealed record LoginRequest(
    [Required, MaxLength(256)] string Login,
    [Required, MaxLength(1024)] string Password);

public sealed record CsrfTokenResponse(string HeaderName, string Token);
public sealed record LoginResponse(Guid EmployeeId, CsrfTokenResponse Csrf);
