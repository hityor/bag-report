using System.Text.Json.Serialization;
using bar_report_backend.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AccessPolicy>();
builder.Services.AddScoped<TicketChanges>();
builder.Services.AddScoped<BugReportService>();
builder.Services.AddScoped<PlanningService>();
builder.Services.AddScoped<WorkService>();
builder.Services.AddScoped<DiscussionService>();
builder.Services.AddScoped<SoftwareService>();
builder.Services.AddScoped<WorkspaceService>();

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseHttpsRedirection();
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
});
app.MapControllers();
app.Run();
