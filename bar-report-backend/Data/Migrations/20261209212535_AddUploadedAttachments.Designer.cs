using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using bar_report_backend.Data;

#nullable disable

namespace bar_report_backend.Data.Migrations
{
    [DbContext(typeof(BugTrackerDbContext))]
    [Migration("20261209212535_AddUploadedAttachments")]
    partial class AddUploadedAttachments
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "9.0.4")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.HasSequence("TicketNumbers");

            modelBuilder.Entity("TeamDevelopers", b =>
                {
                    b.Property<Guid>("TeamId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("EmployeeId")
                        .HasColumnType("uuid");

                    b.HasKey("TeamId", "EmployeeId");

                    b.HasIndex("EmployeeId");

                    b.ToTable("TeamDevelopers");
                });

            modelBuilder.Entity("TicketAssignees", b =>
                {
                    b.Property<Guid>("BugTicketId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("EmployeeId")
                        .HasColumnType("uuid");

                    b.HasKey("BugTicketId", "EmployeeId");

                    b.HasIndex("EmployeeId");

                    b.ToTable("TicketAssignees");
                });

            modelBuilder.Entity("bar_report_backend.Data.Authentication.UserAccount", b =>
                {
                    b.Property<Guid>("EmployeeId")
                        .HasColumnType("uuid");

                    b.Property<string>("Login")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("NormalizedLogin")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<Guid>("SecurityStamp")
                        .IsConcurrencyToken()
                        .HasColumnType("uuid");

                    b.HasKey("EmployeeId");

                    b.HasIndex("NormalizedLogin")
                        .IsUnique();

                    b.ToTable("UserAccounts");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.BugTicket", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("CurrentReviewId")
                        .HasColumnType("uuid");

                    b.Property<DateOnly?>("Deadline")
                        .HasColumnType("date");

                    b.Property<string>("Number")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("OutcomeReason")
                        .HasColumnType("text");

                    b.Property<Guid>("ReporterId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("SoftwareId")
                        .HasColumnType("uuid");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<Guid?>("TeamId")
                        .HasColumnType("uuid");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<int>("Version")
                        .IsConcurrencyToken()
                        .HasColumnType("integer");

                    b.HasKey("Id");

                    b.HasIndex("CurrentReviewId");

                    b.HasIndex("Number")
                        .IsUnique();

                    b.HasIndex("ReporterId");

                    b.HasIndex("SoftwareId");

                    b.HasIndex("TeamId");

                    b.ToTable("BugTickets");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Comment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("AuthorId")
                        .HasColumnType("uuid");

                    b.Property<string>("Body")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<Guid>("BugTicketId")
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid?>("RecipientId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("ReplyToId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("AuthorId");

                    b.HasIndex("BugTicketId");

                    b.HasIndex("RecipientId");

                    b.HasIndex("ReplyToId");

                    b.ToTable("Comments");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Employee", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<bool>("CanRegisterSoftware")
                        .HasColumnType("boolean");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("FirstName")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("LastName")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("Role")
                        .IsRequired()
                        .HasMaxLength(21)
                        .HasColumnType("character varying(21)");

                    b.HasKey("Id");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.ToTable("Employees");

                    b.HasDiscriminator<string>("Role").HasValue("Employee");

                    b.UseTphMappingStrategy();
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.ExtensionRequest", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("BugTicketId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("LeadId")
                        .HasColumnType("uuid");

                    b.Property<DateOnly>("ProposedDate")
                        .HasColumnType("date");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<DateTime>("RequestedAt")
                        .HasColumnType("timestamp with time zone");

                    b.HasKey("Id");

                    b.HasIndex("BugTicketId");

                    b.HasIndex("LeadId");

                    b.ToTable("ExtensionRequests");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Notification", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Body")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<DateTime?>("ReadAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("RecipientId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("TargetCommentId")
                        .HasColumnType("uuid");

                    b.Property<Guid?>("TargetEventId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("TicketId")
                        .HasColumnType("uuid");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("Type")
                        .IsRequired()
                        .HasColumnType("text");

                    b.HasKey("Id");

                    b.HasIndex("RecipientId");

                    b.HasIndex("TargetCommentId");

                    b.HasIndex("TargetEventId");

                    b.HasIndex("TicketId");

                    b.ToTable("Notifications");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Software", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<Guid>("ManagerId")
                        .HasColumnType("uuid");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasColumnType("text");

                    b.PrimitiveCollection<List<Guid>>("TeamIds")
                        .IsRequired()
                        .HasColumnType("uuid[]");

                    b.PrimitiveCollection<List<Guid>>("TesterIds")
                        .IsRequired()
                        .HasColumnType("uuid[]");

                    b.Property<string>("TimeZone")
                        .IsRequired()
                        .HasColumnType("text");

                    b.HasKey("Id");

                    b.HasIndex("ManagerId");

                    b.ToTable("Software");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Team", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("LeadId")
                        .HasColumnType("uuid");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasColumnType("text");

                    b.HasKey("Id");

                    b.HasIndex("LeadId");

                    b.ToTable("Teams");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.TicketEvent", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("ActorId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("BugTicketId")
                        .HasColumnType("uuid");

                    b.Property<string>("Changes")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<DateTime>("OccurredAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Type")
                        .IsRequired()
                        .HasColumnType("text");

                    b.HasKey("Id");

                    b.HasIndex("ActorId");

                    b.HasIndex("BugTicketId");

                    b.ToTable("TicketEvents");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Verification", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<DateTime>("CheckedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<string>("Details")
                        .HasColumnType("text");

                    b.Property<bool>("Passed")
                        .HasColumnType("boolean");

                    b.Property<Guid>("TesterId")
                        .HasColumnType("uuid");

                    b.Property<Guid>("WorkReportId")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("TesterId");

                    b.HasIndex("WorkReportId")
                        .IsUnique();

                    b.ToTable("Verifications");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.WorkReport", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<Guid>("BugTicketId")
                        .HasColumnType("uuid");

                    b.PrimitiveCollection<string[]>("CommitLinks")
                        .IsRequired()
                        .HasColumnType("text[]");

                    b.Property<string>("ReleaseVersion")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<DateTime>("SubmittedAt")
                        .HasColumnType("timestamp with time zone");

                    b.Property<Guid>("SubmittedById")
                        .HasColumnType("uuid");

                    b.Property<string>("Summary")
                        .IsRequired()
                        .HasColumnType("text");

                    b.HasKey("Id");

                    b.HasIndex("BugTicketId");

                    b.HasIndex("SubmittedById");

                    b.ToTable("WorkReports");
                });

            modelBuilder.Entity("bar_report_backend.Data.Storage.UploadedAttachment", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uuid");

                    b.Property<string>("FileName")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<string>("MediaType")
                        .IsRequired()
                        .HasColumnType("text");

                    b.Property<int>("SizeBytes")
                        .HasColumnType("integer");

                    b.Property<Guid>("UploadedById")
                        .HasColumnType("uuid");

                    b.HasKey("Id");

                    b.HasIndex("UploadedById");

                    b.ToTable("UploadedAttachments");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Developer", b =>
                {
                    b.HasBaseType("bar_report_backend.Data.Entities.Employee");

                    b.PrimitiveCollection<List<Guid>>("TeamIds")
                        .IsRequired()
                        .HasColumnType("uuid[]");

                    b.HasDiscriminator().HasValue("Developer");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.SoftwareManager", b =>
                {
                    b.HasBaseType("bar_report_backend.Data.Entities.Employee");

                    b.PrimitiveCollection<List<Guid>>("ManagedSoftwareIds")
                        .IsRequired()
                        .HasColumnType("uuid[]");

                    b.HasDiscriminator().HasValue("SoftwareManager");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.TeamLead", b =>
                {
                    b.HasBaseType("bar_report_backend.Data.Entities.Employee");

                    b.PrimitiveCollection<List<Guid>>("TeamIds")
                        .IsRequired()
                        .HasColumnType("uuid[]");

                    b.ToTable("Employees", t =>
                        {
                            t.Property("TeamIds")
                                .HasColumnName("TeamLead_TeamIds");
                        });

                    b.HasDiscriminator().HasValue("TeamLead");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Tester", b =>
                {
                    b.HasBaseType("bar_report_backend.Data.Entities.Employee");

                    b.PrimitiveCollection<List<Guid>>("SoftwareIds")
                        .IsRequired()
                        .HasColumnType("uuid[]");

                    b.HasDiscriminator().HasValue("Tester");
                });

            modelBuilder.Entity("TeamDevelopers", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Developer", null)
                        .WithMany()
                        .HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.Team", null)
                        .WithMany()
                        .HasForeignKey("TeamId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("TicketAssignees", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.BugTicket", null)
                        .WithMany()
                        .HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.Developer", null)
                        .WithMany()
                        .HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("bar_report_backend.Data.Authentication.UserAccount", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Employee", "Employee")
                        .WithOne()
                        .HasForeignKey("bar_report_backend.Data.Authentication.UserAccount", "EmployeeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Employee");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.BugTicket", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.WorkReport", "CurrentReview")
                        .WithMany()
                        .HasForeignKey("CurrentReviewId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("bar_report_backend.Data.Entities.Tester", "Reporter")
                        .WithMany()
                        .HasForeignKey("ReporterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.Software", null)
                        .WithMany()
                        .HasForeignKey("SoftwareId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.Team", null)
                        .WithMany()
                        .HasForeignKey("TeamId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.OwnsOne("bar_report_backend.Data.Entities.BugDetails", "Details", b1 =>
                        {
                            b1.Property<Guid>("BugTicketId")
                                .HasColumnType("uuid");

                            b1.Property<string>("ActualResult")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<string>("Description")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<string>("ExpectedResult")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<string>("Priority")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.PrimitiveCollection<string[]>("ReproductionSteps")
                                .IsRequired()
                                .HasColumnType("text[]");

                            b1.HasKey("BugTicketId");

                            b1.ToTable("BugTickets");

                            b1.WithOwner()
                                .HasForeignKey("BugTicketId");

                            b1.OwnsMany("bar_report_backend.Data.Entities.AttachmentRef", "Attachments", b2 =>
                                {
                                    b2.Property<Guid>("BugTicketId")
                                        .HasColumnType("uuid");

                                    b2.Property<Guid>("Id")
                                        .ValueGeneratedOnAdd()
                                        .HasColumnType("uuid");

                                    b2.Property<string>("FileName")
                                        .IsRequired()
                                        .HasColumnType("text");

                                    b2.Property<string>("MediaType")
                                        .IsRequired()
                                        .HasColumnType("text");

                                    b2.Property<int>("SizeBytes")
                                        .HasColumnType("integer");

                                    b2.Property<string>("Uri")
                                        .IsRequired()
                                        .HasColumnType("text");

                                    b2.HasKey("BugTicketId", "Id");

                                    b2.ToTable("BugTickets_Attachments");

                                    b2.WithOwner()
                                        .HasForeignKey("BugTicketId");
                                });

                            b1.Navigation("Attachments");
                        });

                    b.OwnsOne("bar_report_backend.Data.Entities.FixOrder", "FixOrder", b1 =>
                        {
                            b1.Property<Guid>("BugTicketId")
                                .HasColumnType("uuid");

                            b1.Property<int>("Rank")
                                .HasColumnType("integer");

                            b1.Property<string>("Reason")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.HasKey("BugTicketId");

                            b1.ToTable("BugTickets");

                            b1.WithOwner()
                                .HasForeignKey("BugTicketId");
                        });

                    b.Navigation("CurrentReview");

                    b.Navigation("Details")
                        .IsRequired();

                    b.Navigation("FixOrder");

                    b.Navigation("Reporter");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Comment", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Employee", "Author")
                        .WithMany()
                        .HasForeignKey("AuthorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.BugTicket", null)
                        .WithMany("Comments")
                        .HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.Employee", "Recipient")
                        .WithMany()
                        .HasForeignKey("RecipientId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("bar_report_backend.Data.Entities.Comment", null)
                        .WithMany()
                        .HasForeignKey("ReplyToId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.OwnsMany("bar_report_backend.Data.Entities.AttachmentRef", "Attachments", b1 =>
                        {
                            b1.Property<Guid>("CommentId")
                                .HasColumnType("uuid");

                            b1.Property<Guid>("Id")
                                .ValueGeneratedOnAdd()
                                .HasColumnType("uuid");

                            b1.Property<string>("FileName")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<string>("MediaType")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<int>("SizeBytes")
                                .HasColumnType("integer");

                            b1.Property<string>("Uri")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.HasKey("CommentId", "Id");

                            b1.ToTable("Comments_Attachments");

                            b1.WithOwner()
                                .HasForeignKey("CommentId");
                        });

                    b.Navigation("Attachments");

                    b.Navigation("Author");

                    b.Navigation("Recipient");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.ExtensionRequest", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.BugTicket", null)
                        .WithMany("ExtensionRequests")
                        .HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.TeamLead", "Lead")
                        .WithMany()
                        .HasForeignKey("LeadId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Lead");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Notification", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Employee", null)
                        .WithMany()
                        .HasForeignKey("RecipientId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.Comment", null)
                        .WithMany()
                        .HasForeignKey("TargetCommentId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("bar_report_backend.Data.Entities.TicketEvent", null)
                        .WithMany()
                        .HasForeignKey("TargetEventId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("bar_report_backend.Data.Entities.BugTicket", null)
                        .WithMany()
                        .HasForeignKey("TicketId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Software", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.SoftwareManager", "Manager")
                        .WithMany()
                        .HasForeignKey("ManagerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Manager");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Team", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.TeamLead", "Lead")
                        .WithMany()
                        .HasForeignKey("LeadId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Lead");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.TicketEvent", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Employee", null)
                        .WithMany()
                        .HasForeignKey("ActorId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.BugTicket", null)
                        .WithMany("Events")
                        .HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.Verification", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Tester", "Tester")
                        .WithMany()
                        .HasForeignKey("TesterId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.WorkReport", null)
                        .WithOne("Verification")
                        .HasForeignKey("bar_report_backend.Data.Entities.Verification", "WorkReportId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.OwnsMany("bar_report_backend.Data.Entities.AttachmentRef", "Attachments", b1 =>
                        {
                            b1.Property<Guid>("VerificationId")
                                .HasColumnType("uuid");

                            b1.Property<Guid>("Id")
                                .ValueGeneratedOnAdd()
                                .HasColumnType("uuid");

                            b1.Property<string>("FileName")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<string>("MediaType")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.Property<int>("SizeBytes")
                                .HasColumnType("integer");

                            b1.Property<string>("Uri")
                                .IsRequired()
                                .HasColumnType("text");

                            b1.HasKey("VerificationId", "Id");

                            b1.ToTable("Verifications_Attachments");

                            b1.WithOwner()
                                .HasForeignKey("VerificationId");
                        });

                    b.Navigation("Attachments");

                    b.Navigation("Tester");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.WorkReport", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.BugTicket", null)
                        .WithMany("Reports")
                        .HasForeignKey("BugTicketId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("bar_report_backend.Data.Entities.TeamLead", "SubmittedBy")
                        .WithMany()
                        .HasForeignKey("SubmittedById")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("SubmittedBy");
                });

            modelBuilder.Entity("bar_report_backend.Data.Storage.UploadedAttachment", b =>
                {
                    b.HasOne("bar_report_backend.Data.Entities.Employee", null)
                        .WithMany()
                        .HasForeignKey("UploadedById")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.BugTicket", b =>
                {
                    b.Navigation("Comments");

                    b.Navigation("Events");

                    b.Navigation("ExtensionRequests");

                    b.Navigation("Reports");
                });

            modelBuilder.Entity("bar_report_backend.Data.Entities.WorkReport", b =>
                {
                    b.Navigation("Verification");
                });
#pragma warning restore 612, 618
        }
    }
}
