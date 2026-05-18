using Microsoft.EntityFrameworkCore;
using CRMKode.Models;

namespace CRMKode.Data
{
    public class ApplicationDbContext : DbContext
    {

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Status> Statuses { get; set; }
        public DbSet<Deal> Deals { get; set; }
        public DbSet<DealStatusHistory> DealStatusHistories { get; set; }
        public DbSet<Meeting> Meetings { get; set; }
        public DbSet<MeetingParticipant> MeetingParticipants { get; set; }
        public DbSet<FollowUpTask> FollowUpTasks { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<EmailMessage> EmailMessages { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<EmailSettings> EmailSettings { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.Role).HasConversion<int>();
            });

            modelBuilder.Entity<Client>(entity =>
            {
                entity.HasIndex(c => c.Email);
                entity.HasIndex(c => c.Inn);
                entity.Property(c => c.Type).HasConversion<int>();
                entity.Property(c => c.Source).HasConversion<int>();
            });

            modelBuilder.Entity<Status>(entity =>
            {
                entity.HasIndex(s => s.Name).IsUnique();
                entity.HasIndex(s => s.OrderNumber);
            });

            modelBuilder.Entity<Deal>(entity =>
            {
                entity.HasIndex(d => d.DealNumber).IsUnique();
                entity.HasIndex(d => new { d.ManagerId, d.StatusId });
                entity.HasIndex(d => d.ClientId);
                entity.HasIndex(d => d.CreatedAt);

                entity.Property(d => d.Source).HasConversion<int>();

                entity.HasOne(d => d.Client)
                    .WithMany(c => c.Deals)
                    .HasForeignKey(d => d.ClientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Manager)
                    .WithMany(u => u.Deals)
                    .HasForeignKey(d => d.ManagerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Status)
                    .WithMany(s => s.Deals)
                    .HasForeignKey(d => d.StatusId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DealStatusHistory>(entity =>
            {
                entity.HasIndex(h => h.DealId);
                entity.HasIndex(h => h.ChangedAt);

                entity.HasOne(h => h.Deal)
                    .WithMany(d => d.StatusHistories)
                    .HasForeignKey(h => h.DealId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(h => h.OldStatus)
                    .WithMany(s => s.StatusHistories)
                    .HasForeignKey(h => h.OldStatusId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(h => h.NewStatus)
                    .WithMany()
                    .HasForeignKey(h => h.NewStatusId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(h => h.ChangedByUser)
                    .WithMany()
                    .HasForeignKey(h => h.ChangedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Meeting>(entity =>
            {
                entity.HasIndex(m => m.DealId);
                entity.HasIndex(m => m.StartTime);
                entity.HasIndex(m => m.OrganizerId);

                entity.Property(m => m.Type).HasConversion<int>();
                entity.Property(m => m.Status).HasConversion<int>();

                entity.HasOne(m => m.Deal)
                    .WithMany(d => d.Meetings)
                    .HasForeignKey(m => m.DealId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.Organizer)
                    .WithMany(u => u.OrganizedMeetings)
                    .HasForeignKey(m => m.OrganizerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MeetingParticipant>(entity =>
            {
                entity.HasKey(mp => new { mp.MeetingId, mp.UserId });

                entity.HasOne(mp => mp.Meeting)
                    .WithMany(m => m.Participants)
                    .HasForeignKey(mp => mp.MeetingId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(mp => mp.User)
                    .WithMany(u => u.MeetingParticipants)
                    .HasForeignKey(mp => mp.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<FollowUpTask>(entity =>
            {
                entity.HasIndex(t => t.DealId);
                entity.HasIndex(t => t.AssignedToUserId);
                entity.HasIndex(t => t.DueDate);
                entity.HasIndex(t => t.Status);
                entity.HasIndex(t => new { t.AssignedToUserId, t.Status, t.DueDate });

                entity.Property(t => t.Priority).HasConversion<int>();
                entity.Property(t => t.Status).HasConversion<int>();

                entity.HasOne(t => t.Deal)
                    .WithMany(d => d.FollowUpTasks)
                    .HasForeignKey(t => t.DealId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(t => t.CreatedByUser)
                    .WithMany(u => u.CreatedTasks)
                    .HasForeignKey(t => t.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.AssignedToUser)
                    .WithMany(u => u.AssignedTasks)
                    .HasForeignKey(t => t.AssignedToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Document>(entity =>
            {
                entity.HasIndex(d => d.DealId);
                entity.HasIndex(d => d.DocumentNumber).IsUnique();
                entity.HasIndex(d => d.CreatedAt);

                entity.Property(d => d.Type).HasConversion<int>();

                entity.HasOne(d => d.Deal)
                    .WithMany(dl => dl.Documents)
                    .HasForeignKey(d => d.DealId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<EmailMessage>(entity =>
            {
                entity.HasIndex(e => e.MessageId).IsUnique();
                entity.HasIndex(e => e.FromAddress);
                entity.HasIndex(e => e.DealId);
                entity.HasIndex(e => e.ProcessingStatus);

                entity.Property(e => e.Direction).HasConversion<int>();
                entity.Property(e => e.ProcessingStatus).HasConversion<int>();

                entity.HasOne(e => e.Deal)
                    .WithMany(d => d.Emails)
                    .HasForeignKey(e => e.DealId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.Client)
                    .WithMany(c => c.Emails)
                    .HasForeignKey(e => e.ClientId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasIndex(a => a.CreatedAt);
                entity.HasIndex(a => a.UserId);
                entity.HasIndex(a => a.ActionType);
                entity.HasIndex(a => new { a.ObjectId, a.ObjectType });

                entity.Property(a => a.ActionType).HasConversion<int>();
                entity.Property(a => a.ObjectType).HasConversion<int>();

                entity.HasOne(a => a.User)
                    .WithMany(u => u.AuditLogs)
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}