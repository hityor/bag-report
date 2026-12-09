using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace bar_report_backend.Data;

public sealed class BugTrackerDbContextFactory : IDesignTimeDbContextFactory<BugTrackerDbContext>
{
    public BugTrackerDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Path.GetDirectoryName(typeof(BugTrackerDbContextFactory).Assembly.Location)!)
            .AddJsonFile("appsettings.json", optional: true)
            .AddUserSecrets<BugTrackerDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args)
            .Build();
        var connectionString = configuration.GetConnectionString("BugTracker")
            ?? throw new InvalidOperationException("Задайте ConnectionStrings:BugTracker для PostgreSQL.");
        return new BugTrackerDbContext(new DbContextOptionsBuilder<BugTrackerDbContext>()
            .UseNpgsql(connectionString).Options);
    }
}
