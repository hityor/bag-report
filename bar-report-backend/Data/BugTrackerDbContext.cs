using System.Text.Json;
using bar_report_backend.Data.Authentication;
using bar_report_backend.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace bar_report_backend.Data;

public class BugTrackerDbContext(DbContextOptions<BugTrackerDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Tester> Testers => Set<Tester>();
    public DbSet<SoftwareManager> SoftwareManagers => Set<SoftwareManager>();
    public DbSet<TeamLead> TeamLeads => Set<TeamLead>();
    public DbSet<Developer> Developers => Set<Developer>();
    public DbSet<Software> Software => Set<Software>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<BugTicket> BugTickets => Set<BugTicket>();
    public DbSet<ExtensionRequest> ExtensionRequests => Set<ExtensionRequest>();
    public DbSet<WorkReport> WorkReports => Set<WorkReport>();
    public DbSet<Verification> Verifications => Set<Verification>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AttachmentUpload> AttachmentUploads => Set<AttachmentUpload>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>("TicketNumbers");

        modelBuilder.Entity<AttachmentUpload>(entity =>
        {
            entity.HasKey(upload => upload.Id);
            entity.Property(upload => upload.FileName).HasMaxLength(255);
            entity.Property(upload => upload.MediaType).HasMaxLength(127);
            entity.HasIndex(upload => upload.ExpiresAt).HasFilter("\"TicketId\" IS NULL");
            entity.HasOne<Employee>().WithMany().HasForeignKey(upload => upload.UploaderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Software>().WithMany().HasForeignKey(upload => upload.SoftwareId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BugTicket>().WithMany().HasForeignKey(upload => upload.TicketId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(account => account.EmployeeId);
            entity.HasIndex(account => account.NormalizedLogin).IsUnique();
            entity.Property(account => account.SecurityStamp).IsConcurrencyToken();
            entity.HasOne(account => account.Employee).WithOne().HasForeignKey<UserAccount>(account => account.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasDiscriminator<string>("Role")
                .HasValue<Tester>(nameof(Tester))
                .HasValue<SoftwareManager>(nameof(SoftwareManager))
                .HasValue<TeamLead>(nameof(TeamLead))
                .HasValue<Developer>(nameof(Developer));
        });

        modelBuilder.Entity<Tester>().PrimitiveCollection(x => x.SoftwareIds);
        modelBuilder.Entity<SoftwareManager>().PrimitiveCollection(x => x.ManagedSoftwareIds);
        modelBuilder.Entity<TeamLead>().PrimitiveCollection(x => x.TeamIds);
        modelBuilder.Entity<Developer>().PrimitiveCollection(x => x.TeamIds);

        modelBuilder.Entity<Software>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Manager).WithMany().HasForeignKey("ManagerId")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.PrimitiveCollection(x => x.TesterIds);
            entity.PrimitiveCollection(x => x.TeamIds);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Lead).WithMany().HasForeignKey("LeadId")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Developers).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "TeamDevelopers",
                    right => right.HasOne<Developer>().WithMany().HasForeignKey("EmployeeId")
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
            entity.HasOne<Software>().WithMany()
                .HasForeignKey(x => x.SoftwareId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Reporter).WithMany().HasForeignKey("ReporterId")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CurrentReview).WithMany()
                .HasForeignKey("CurrentReviewId").IsRequired(false).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Assignees).WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "TicketAssignees",
                    right => right.HasOne<Developer>().WithMany().HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<BugTicket>().WithMany().HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict),
                    join => join.HasKey("BugTicketId", "EmployeeId"));
            entity.OwnsOne(x => x.FixOrder, fixOrder =>
            {
                fixOrder.WithOwner().HasForeignKey("BugTicketId");
            });
            entity.Navigation(x => x.FixOrder).IsRequired(false);
            entity.OwnsOne(x => x.Details, details =>
            {
                details.WithOwner().HasForeignKey("BugTicketId");
                details.Property(x => x.Priority).HasConversion<string>();
                details.OwnsMany(x => x.Attachments, attachments =>
                {
                    attachments.WithOwner().HasForeignKey("BugTicketId");
                    attachments.Property<Guid>("Id").ValueGeneratedOnAdd();
                    attachments.HasKey("BugTicketId", "Id");
                    attachments.Property(x => x.Uri).HasConversion<string>();
                });
            });
            entity.Navigation(x => x.Details).IsRequired();
        });

        modelBuilder.Entity<ExtensionRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne<BugTicket>().WithMany(x => x.ExtensionRequests)
                .HasForeignKey("BugTicketId").IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Lead).WithMany().HasForeignKey("LeadId")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkReport>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne<BugTicket>().WithMany(x => x.Reports)
                .HasForeignKey("BugTicketId").IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SubmittedBy).WithMany().HasForeignKey("SubmittedById")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Verification>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne<WorkReport>().WithOne(x => x.Verification)
                .HasForeignKey<Verification>("WorkReportId").IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Tester).WithMany().HasForeignKey("TesterId")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.OwnsMany(x => x.Attachments, attachments =>
            {
                attachments.WithOwner().HasForeignKey("VerificationId");
                attachments.Property<Guid>("Id").ValueGeneratedOnAdd();
                attachments.HasKey("VerificationId", "Id");
                attachments.Property(x => x.Uri).HasConversion<string>();
            });
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne<BugTicket>().WithMany(x => x.Comments)
                .HasForeignKey("BugTicketId").IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Author).WithMany().HasForeignKey("AuthorId")
                .IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Recipient).WithMany().HasForeignKey("RecipientId")
                .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Comment>().WithMany().HasForeignKey(x => x.ReplyToId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.OwnsMany(x => x.Attachments, attachments =>
            {
                attachments.WithOwner().HasForeignKey("CommentId");
                attachments.Property<Guid>("Id").ValueGeneratedOnAdd();
                attachments.HasKey("CommentId", "Id");
                attachments.Property(x => x.Uri).HasConversion<string>();
            });
        });

        modelBuilder.Entity<TicketEvent>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Type).HasConversion<string>();
            entity.HasOne<BugTicket>().WithMany(x => x.Events)
                .HasForeignKey("BugTicketId").IsRequired().OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.Changes)
                .HasConversion(
                    value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    value => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                        value, (JsonSerializerOptions?)null)!)
                .Metadata.SetValueComparer(new ValueComparer<IReadOnlyDictionary<string, JsonElement>>(
                    (left, right) => JsonSerializer.Serialize(left, (JsonSerializerOptions?)null)
                        == JsonSerializer.Serialize(right, (JsonSerializerOptions?)null),
                    value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null).GetHashCode(),
                    value => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                        JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                        (JsonSerializerOptions?)null)!));
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Type).HasConversion<string>();
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.RecipientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BugTicket>().WithMany().HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Comment>().WithMany().HasForeignKey(x => x.TargetCommentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TicketEvent>().WithMany().HasForeignKey(x => x.TargetEventId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
