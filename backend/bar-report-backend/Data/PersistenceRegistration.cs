using bar_report_backend.Data.Notifications;
using bar_report_backend.Data.Authentication;
using bar_report_backend.Data.Repositories;
using bar_report_backend.Data.Repositories.Ef;
using bar_report_backend.Data.Storage;
using bar_report_backend.Data.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace bar_report_backend.Data;

public static class PersistenceRegistration
{
    public static IServiceCollection AddBugTrackerPersistence(this IServiceCollection services,
        IConfiguration configuration, string contentRoot)
    {
        var connectionString = configuration.GetConnectionString("BugTracker")
            ?? throw new InvalidOperationException("Задайте ConnectionStrings:BugTracker для PostgreSQL.");
        services.AddDbContext<BugTrackerDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<TicketRepository, EfTicketRepository>();
        services.AddScoped<UserAccountRepository, EfUserAccountRepository>();
        services.AddScoped<SoftwareRepository, EfSoftwareRepository>();
        services.AddScoped<TeamRepository, EfTeamRepository>();
        services.AddScoped<CommentRepository, EfCommentRepository>();
        services.AddScoped<UnitOfWork, EfUnitOfWork>();
        services.AddScoped<NotificationGateway, EfNotificationGateway>();
        var attachments = configuration["Storage:AttachmentsPath"] ?? "App_Data/attachments";
        var root = Path.GetFullPath(attachments, contentRoot);
        var quota = configuration.GetValue("Storage:AttachmentsQuotaBytes", AttachmentStorageSettings.DefaultQuotaBytes);
        var lifetime = configuration.GetValue("Storage:AttachmentUploadLifetimeHours", AttachmentStorageSettings.DefaultLifetimeHours);
        if (quota <= 0 || lifetime <= 0)
            throw new InvalidOperationException("Квота вложений и срок хранения временных загрузок должны быть положительными.");
        services.AddSingleton(new AttachmentStorageSettings(quota, TimeSpan.FromHours(lifetime)));
        services.AddSingleton<AttachmentStore>(_ => new FileAttachmentStore(root, quota));
        return services;
    }
}
