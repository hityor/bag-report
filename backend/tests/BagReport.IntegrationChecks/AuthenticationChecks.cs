using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using bar_report_backend.Data;
using bar_report_backend.Data.Authentication;
using bar_report_backend.Data.Entities;
using bar_report_backend.Models;
using bar_report_backend.Services.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

internal static class AuthenticationChecks
{
    private const string BrowserOrigin = "http://127.0.0.1:8000";

    public static async Task Run(ServiceProvider provider, string connection, string files)
    {
        var password = "Check-" + Guid.NewGuid().ToString("N");
        var replacement = "Changed-" + Guid.NewGuid().ToString("N");
        var employee = new Tester { Id = Guid.NewGuid(), FirstName = "Auth", LastName = "Tester", Email = "auth@example.test" };
        await Checks.InScope(provider, services => services.GetRequiredService<AccountProvisioner>()
            .CreateEmployee(employee, "check-user", password));
        await Checks.InScope(provider, async services =>
        {
            var accounts = services.GetRequiredService<UserAccountRepository>();
            var account = (await accounts.FindByLogin("CHECK-USER"))!;
            Checks.That(account.PasswordHash != password && account.PasswordHash.Length > 32, "Password stored without hashing");
        });
        var root = RepositoryRoot();
        var configuration = Directory.GetParent(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar))!.Name;
        var backend = Path.Combine(root, "bar-report-backend", "bin", configuration, "net9.0", "bar-report-backend.dll");
        var tool = Path.Combine(root, "tools", "BagReport.Accounts", "bin", configuration, "net9.0", "BagReport.Accounts.dll");
        await ProvisionFromCommandLine(provider, tool, connection, files, password);
        using var process = Process(backend, connection, files);
        process.StartInfo.ArgumentList.Add("--urls=http://127.0.0.1:0");
        var logs = new ConcurrentQueue<string>();
        var started = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        process.OutputDataReceived += (_, line) =>
        {
            if (line.Data is not string text) return;
            logs.Enqueue(text);
            const string marker = "Now listening on: ";
            var index = text.IndexOf(marker, StringComparison.Ordinal);
            if (index >= 0 && Uri.TryCreate(text[(index + marker.Length)..].Trim(), UriKind.Absolute, out var uri))
                started.TrySetResult(uri);
        };
        process.ErrorDataReceived += (_, line) => { if (line.Data is not null) logs.Enqueue(line.Data); };
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            Uri address;
            try { address = await started.Task.WaitAsync(TimeSpan.FromSeconds(30)); }
            catch { throw new Exception("HTTP application did not start: " + string.Join(Environment.NewLine, logs)); }
            var jar = new CookieContainer();
            using var handler = new HttpClientHandler { CookieContainer = jar, AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { BaseAddress = address, Timeout = TimeSpan.FromSeconds(10) };
            using var anonymous = await client.GetAsync("/api/profile");
            Checks.That(anonymous.StatusCode == HttpStatusCode.Unauthorized, "Anonymous profile access accepted");
            using var noOrigin = await Login(client, new LoginRequest("check-user", password), null);
            Checks.That(noOrigin.StatusCode == HttpStatusCode.Forbidden, "Login accepted without Origin");
            using var foreignOrigin = await Login(client, new LoginRequest("check-user", password), "https://foreign.example");
            Checks.That(foreignOrigin.StatusCode == HttpStatusCode.Forbidden, "Login accepted from a foreign origin");
            using var wrong = await Login(client, new LoginRequest("check-user", password + "wrong"));
            using var unknown = await Login(client, new LoginRequest("unknown-user", password));
            Checks.That(wrong.StatusCode == HttpStatusCode.Unauthorized && unknown.StatusCode == HttpStatusCode.Unauthorized,
                "Wrong credentials were not rejected uniformly");
            using var success = await Login(client, new LoginRequest("  CHECK-user  ", password));
            Checks.That(success.StatusCode == HttpStatusCode.OK, "Valid login failed: " + await success.Content.ReadAsStringAsync());
            var login = (await success.Content.ReadFromJsonAsync<LoginResponse>())!;
            Checks.That(login.EmployeeId == employee.Id, "Cookie contains incorrect employee identity");
            Checks.That(success.Headers.GetValues("Set-Cookie").Any(value => value.StartsWith(AuthenticationSettings.CookieName + "=", StringComparison.Ordinal)
                && value.Contains("httponly", StringComparison.OrdinalIgnoreCase)), "Authentication cookie must be HttpOnly");
            var profile = (await client.GetFromJsonAsync<ProfileView>("/api/profile"))!;
            Checks.That(profile.EmployeeId == employee.Id && profile.Roles.SequenceEqual([nameof(Tester)]), "Cookie did not authenticate employee");
            var edit = new ProfileRequest("Changed", "Tester", "auth@example.test");
            using var updateWithoutOrigin = await Send(client, HttpMethod.Put, "/api/profile", edit, null);
            Checks.That(updateWithoutOrigin.StatusCode == HttpStatusCode.Forbidden, "Profile update accepted without Origin");
            using var updateFromNullOrigin = await Send(client, HttpMethod.Put, "/api/profile", edit, "null");
            Checks.That(updateFromNullOrigin.StatusCode == HttpStatusCode.Forbidden, "Profile update accepted with a null Origin");
            using var updateFromWrongPort = await Send(client, HttpMethod.Put, "/api/profile", edit, "http://127.0.0.1:8001");
            Checks.That(updateFromWrongPort.StatusCode == HttpStatusCode.Forbidden, "Profile update accepted from a different port");
            using var update = await Send(client, HttpMethod.Put, "/api/profile", edit);
            Checks.That(update.StatusCode == HttpStatusCode.NoContent, "Profile update from the web app origin failed");
            using var forbidden = await Send(client, HttpMethod.Post, "/api/software",
                new SoftwareRequest("Forbidden", "Description", "UTC"));
            Checks.That(forbidden.StatusCode == HttpStatusCode.Forbidden, "Login granted software registration rights");
            using var registration = await Send(client, HttpMethod.Post, "/api/auth/register", new { Login = "self-register", Password = password });
            Checks.That(registration.StatusCode == HttpStatusCode.NotFound, "Public registration route exists");
            using var logout = await Send(client, HttpMethod.Post, "/api/auth/logout", null);
            Checks.That(logout.StatusCode == HttpStatusCode.NoContent, "Logout failed");
            using var afterLogout = await client.GetAsync("/api/profile");
            Checks.That(afterLogout.StatusCode == HttpStatusCode.Unauthorized, "Logout left browser authenticated");
            using var again = await Login(client, new LoginRequest("check-user", password));
            Checks.That(again.StatusCode == HttpStatusCode.OK, "Login after logout failed");
            await Checks.InScope(provider, services => services.GetRequiredService<AccountProvisioner>().ResetPassword("check-user", replacement));
            using var revoked = await client.GetAsync("/api/profile");
            Checks.That(revoked.StatusCode == HttpStatusCode.Unauthorized, "Password reset did not revoke old cookie");
            using var oldPassword = await Login(client, new LoginRequest("check-user", password));
            Checks.That(oldPassword.StatusCode == HttpStatusCode.Unauthorized, "Old password remained valid");
            using var newPassword = await Login(client, new LoginRequest("check-user", replacement));
            Checks.That(newPassword.StatusCode == HttpStatusCode.OK, "New password did not work");
            await Checks.InScope(provider, async services =>
            {
                var db = services.GetRequiredService<BugTrackerDbContext>();
                db.UserAccounts.Remove((await db.UserAccounts.FindAsync(employee.Id))!);
                await db.SaveChangesAsync();
            });
            using var removed = await client.GetAsync("/api/profile");
            Checks.That(removed.StatusCode == HttpStatusCode.Unauthorized, "Deleted account retained access");
            var limited = false;
            for (var index = 0; index < 10; index++)
            {
                using var attempt = await Login(client, new LoginRequest("unknown-user", password));
                if (attempt.StatusCode == HttpStatusCode.TooManyRequests) { limited = true; break; }
            }
            Checks.That(limited, "Login rate limit not applied");
            Console.WriteLine("PASS: administrative account provisioning, cookie login/logout, password hashing/reset, request origin validation, role checks, account revocation and login rate limiting; no registration endpoint.");
        }
        finally
        {
            if (process.Id != 0 && !process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }

    private static async Task ProvisionFromCommandLine(ServiceProvider provider, string tool, string connection, string files, string password)
    {
        using var process = Process(tool, connection, files);
        process.StartInfo.Environment["BAG_REPORT_ACCOUNT_PASSWORD"] = password;
        foreach (var argument in new[] { "create", "--login", "command-user", "--role", "Developer", "--first-name", "CLI", "--last-name", "Account", "--email", "cli@example.test" })
            process.StartInfo.ArgumentList.Add(argument);
        process.Start();
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        Checks.That(process.ExitCode == 0, "Account command failed: " + await error + await output);
        await Checks.InScope(provider, async services =>
        {
            var account = await services.GetRequiredService<UserAccountRepository>().FindByLogin("COMMAND-USER");
            Checks.That(account?.Employee is Developer && account.PasswordHash != password, "CLI did not create the account safely");
        });
    }

    private static Process Process(string assembly, string connection, string files)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                RedirectStandardInput = true, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(assembly)!
            }
        };
        process.StartInfo.ArgumentList.Add(assembly);
        process.StartInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";
        process.StartInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        process.StartInfo.Environment["ConnectionStrings__BugTracker"] = connection;
        process.StartInfo.Environment["Storage__AttachmentsPath"] = files;
        return process;
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "bar-report-backend", "bar-report-backend.csproj"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, LoginRequest request, string? origin = BrowserOrigin) =>
        Send(client, HttpMethod.Post, "/api/auth/login", request, origin);

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, object? body,
        string? origin = BrowserOrigin)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (origin is not null) request.Headers.Add("Origin", origin);
        return await client.SendAsync(request);
    }
}
