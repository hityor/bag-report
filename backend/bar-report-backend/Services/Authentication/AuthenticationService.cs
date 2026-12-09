using System.Security.Claims;
using bar_report_backend.Data.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Services.Authentication;

public sealed class AuthenticationService(UserAccountRepository accounts, IPasswordHasher<UserAccount> hasher)
{
    private static readonly UserAccount Dummy = new()
    {
        EmployeeId = Guid.Empty, Login = "unused", NormalizedLogin = "UNUSED", PasswordHash = ""
    };
    private static readonly string DummyHash = new PasswordHasher<UserAccount>().HashPassword(Dummy, Guid.NewGuid().ToString("N"));

    public async Task<ClaimsPrincipal?> Authenticate(string login, string password)
    {
        var account = await accounts.FindByLogin(AccountCredentials.NormalizeLogin(login));
        var result = hasher.VerifyHashedPassword(account ?? Dummy, account?.PasswordHash ?? DummyHash, password);
        if (account is null || result == PasswordVerificationResult.Failed) return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = hasher.HashPassword(account, password);
            try { await accounts.Save(account); }
            catch (DbUpdateConcurrencyException) { return null; }
        }
        return new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, account.EmployeeId.ToString()),
            new Claim(ClaimTypes.Name, account.Login),
            new Claim(AuthenticationSettings.StampClaim, account.SecurityStamp.ToString("N"))
        ], CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public async Task<bool> IsCurrent(ClaimsPrincipal principal)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var employeeId)
            || !Guid.TryParseExact(principal.FindFirstValue(AuthenticationSettings.StampClaim), "N", out var stamp)) return false;
        var account = await accounts.FindByEmployeeId(employeeId);
        return account is not null && account.SecurityStamp == stamp;
    }
}
