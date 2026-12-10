using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using bar_report_backend.Controllers;
using bar_report_backend.Data;
using bar_report_backend.Services;
using bar_report_backend.Services.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var allowedOrigins = builder.Configuration.GetSection("Web:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddOpenApi();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = AuthenticationSettings.CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;
        options.EventsType = typeof(ApplicationCookieEvents);
    });
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthenticationSettings.LoginLimiter, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
        }));
    options.AddConcurrencyLimiter(AttachmentController.UploadLimiter, limit =>
    {
        limit.PermitLimit = 4;
        limit.QueueLimit = 0;
    });
});
builder.Services.AddAuthorization();
builder.Services.AddBugTrackerPersistence(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddBugTrackerApplication();
builder.Services.AddHostedService<AttachmentCleanup>();

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<BugTrackerDbContext>().Database.MigrateAsync();
}
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    var origin = context.Request.Headers.Origin;
    if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
        || (origin.Count == 1 && allowedOrigins.Contains(origin[0], StringComparer.Ordinal)))
    {
        await next(context);
        return;
    }

    await Results.Problem(statusCode: StatusCodes.Status403Forbidden,
        detail: "Изменяющий запрос разрешён только с адреса баг-трекера.").ExecuteAsync(context);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (ServiceException error)
    {
        await Results.Problem(statusCode: error.StatusCode, detail: error.Message).ExecuteAsync(context);
    }
    catch (DbUpdateConcurrencyException)
    {
        await Results.Problem(statusCode: 409, detail: "Тикет изменился. Обновите карточку.")
            .ExecuteAsync(context);
    }
    catch (KeyNotFoundException error)
    {
        await Results.Problem(statusCode: 404, detail: error.Message).ExecuteAsync(context);
    }
    catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
    {
        await Results.Problem(statusCode: 409, detail: "Запись с такими уникальными данными уже существует.")
            .ExecuteAsync(context);
    }
});
app.MapControllers();
app.Run();
