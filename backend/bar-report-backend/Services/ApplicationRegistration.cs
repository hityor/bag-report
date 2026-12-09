using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using bar_report_backend.Data.Authentication;
using bar_report_backend.Services.Authentication;
using Microsoft.AspNetCore.Identity;

namespace bar_report_backend.Services;

public static class ApplicationRegistration
{
    public static IServiceCollection AddBugTrackerApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions();
        services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<AuthenticationService>();
        services.AddScoped<AccountProvisioner>();
        services.AddScoped<ApplicationCookieEvents>();
        services.AddScoped<AccessPolicy>();
        services.AddScoped<AttachmentService>();
        services.AddScoped<TicketChanges>();
        services.AddScoped<BugReportService>();
        services.AddScoped<PlanningService>();
        services.AddScoped<WorkService>();
        services.AddScoped<DiscussionService>();
        services.AddScoped<SoftwareService>();
        services.AddScoped<WorkspaceService>();
        return services;
    }
}
