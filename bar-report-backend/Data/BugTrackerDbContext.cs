using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace bar_report_backend.Data;

public class BugTrackerDbContext(DbContextOptions<BugTrackerDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Software> Software => Set<Software>();
    public DbSet<SoftwareVersion> SoftwareVersions => Set<SoftwareVersion>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<BugTicket> BugTickets => Set<BugTicket>();
    public DbSet<BugDetails> BugDetails => Set<BugDetails>();
    public DbSet<ExtensionRequest> ExtensionRequests => Set<ExtensionRequest>();
    public DbSet<WorkReport> WorkReports => Set<WorkReport>();
    public DbSet<Verification> Verifications => Set<Verification>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<AttachmentRef> AttachmentRefs => Set<AttachmentRef>();
    public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Software>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Manager).WithMany().HasForeignKey(x => x.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Testers).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "SoftwareTesters",
                    right => right.HasOne<Employee>().WithMany().HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<Software>().WithMany().HasForeignKey("SoftwareId")
                        .OnDelete(DeleteBehavior.Restrict),
                    join => join.HasKey("SoftwareId", "EmployeeId"));
            entity.HasMany(x => x.Teams).WithMany(x => x.Software)
                .UsingEntity<Dictionary<string, object>>(
                    "SoftwareTeams",
                    right => right.HasOne<Team>().WithMany().HasForeignKey("TeamId")
                        .OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<Software>().WithMany().HasForeignKey("SoftwareId")
                        .OnDelete(DeleteBehavior.Restrict),
                    join => join.HasKey("SoftwareId", "TeamId"));
        });

        modelBuilder.Entity<SoftwareVersion>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.SoftwareId, x.Designation }).IsUnique();
            entity.HasOne(x => x.Software).WithMany(x => x.Versions)
                .HasForeignKey(x => x.SoftwareId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Developers).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "TeamDevelopers",
                    right => right.HasOne<Employee>().WithMany().HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<Team>().WithMany().HasForeignKey("TeamId")
                        .OnDelete(DeleteBehavior.Restrict),
                    join => join.HasKey("TeamId", "EmployeeId"));
        });

        modelBuilder.Entity<BugTicket>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => x.Number).IsUnique();
            entity.HasOne(x => x.Software).WithMany(x => x.Tickets)
                .HasForeignKey(x => x.SoftwareId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Reporter).WithMany().HasForeignKey(x => x.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CurrentReview).WithMany()
                .HasForeignKey(x => x.CurrentReviewId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Assignees).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "TicketAssignees",
                    right => right.HasOne<Employee>().WithMany().HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<BugTicket>().WithMany().HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict),
                    join => join.HasKey("BugTicketId", "EmployeeId"));
        });

        modelBuilder.Entity<BugDetails>(entity =>
        {
            entity.HasKey(x => x.BugTicketId);
            entity.Property(x => x.Priority).HasConversion<string>();
            entity.HasOne(x => x.BugTicket).WithOne(x => x.Details)
                .HasForeignKey<BugDetails>(x => x.BugTicketId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExtensionRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.BugTicket).WithMany(x => x.ExtensionRequests)
                .HasForeignKey(x => x.BugTicketId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.LeadId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkReport>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.BugTicket).WithMany(x => x.WorkReports)
                .HasForeignKey(x => x.BugTicketId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SubmittedBy).WithMany().HasForeignKey(x => x.SubmittedById)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SoftwareVersion).WithMany()
                .HasForeignKey(x => x.SoftwareVersionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Verification>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.WorkReport).WithOne(x => x.Verification)
                .HasForeignKey<Verification>(x => x.WorkReportId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Tester).WithMany().HasForeignKey(x => x.TesterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.BugTicket).WithMany(x => x.Comments)
                .HasForeignKey(x => x.BugTicketId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ReplyTo).WithMany().HasForeignKey(x => x.ReplyToId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AttachmentRef>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.BugTicket).WithMany(x => x.Attachments)
                .HasForeignKey(x => x.BugTicketId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Comment).WithMany(x => x.Attachments)
                .HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Verification).WithMany(x => x.Attachments)
                .HasForeignKey(x => x.VerificationId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TicketEvent>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Type).HasConversion<string>();
            entity.HasOne(x => x.BugTicket).WithMany(x => x.Events)
                .HasForeignKey(x => x.BugTicketId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Type).HasConversion<string>();
            entity.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.BugTicket).WithMany().HasForeignKey(x => x.BugTicketId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TargetComment).WithMany().HasForeignKey(x => x.TargetCommentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TargetEvent).WithMany().HasForeignKey(x => x.TargetEventId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
