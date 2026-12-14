using Capstone.Identity.API.Models;
using Capstone.Identity.API.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.Identity.Client;

namespace Capstone.Identity.API.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IDataProtectionKeyContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<Discipline> Disciplines { get; set; }
        public DbSet<Skill> Skills { get; set; }
        public DbSet<ParticipantSkillProgress> ParticipantSkillProgresses { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<EventStaffAssignment> EventsStaffAssignments { get; set; } 
        public DbSet<EventSkill> EventSkills { get; set; }
        public DbSet<EventEnrollment> EventEnrollments { get; set; }

        // Required by IDataProtectionKeyContext; EF creates a DataProtectionKeys table for it
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Emails must be unique, but walk-ups without one (null) are allowed
            // This is done because Identity has a RequireUniqueEmail option that would break the
            // functionality of walk-up registrants (who don't provide an email address)
            // placeholder account is created without email (null), which would break the requirement
            // for a unique email address and break walkup functionality almost entirely
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.NormalizedEmail)
                .IsUnique()
                .HasFilter("[NormalizedEmail] IS NOT NULL");

            builder.Entity<UserProfile>()
                .Property(p => p.DisplayName).HasMaxLength(100);

            builder.Entity<UserProfile>()
                .HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<UserProfile>(p => p.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserProfile>()
                .Property(p => p.DisplayNameSalutation)
                .HasConversion<string>().HasMaxLength(50);

            builder.Entity<UserProfile>()
                .Property(p => p.DisplayNameModifier)
                .HasConversion<string>()
                .HasMaxLength(50);

            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.NormalizedEmail)
                .HasDatabaseName("EmailIndex")
                .IsUnique()
                .HasFilter("[NormalizedEmail] IS NOT NULL");

            // Discipline and Skill related configurations
            
            // Defined in the model - leaving for reference
            //builder.Entity<Discipline>()
            //    .HasIndex(d => d.Name)
            //    .IsUnique();

            builder.Entity<Skill>()
                .HasOne<Discipline>()
                .WithMany()
                .HasForeignKey(d => d.DisciplineId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ParticipantSkillProgress>()
                .HasOne<UserProfile>()
                .WithMany()
                .HasForeignKey(p => p.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ParticipantSkillProgress>()
                .HasOne<Skill>()
                .WithMany()
                .HasForeignKey(k => k.SkillId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ParticipantSkillProgress>()
                .HasOne<Event>().WithMany().HasForeignKey(p => p.EventId)
                .OnDelete(DeleteBehavior.SetNull);

            // Defined in the model, leaving for reference
            //builder.Entity<ParticipantSkillProgress>()
            //    .HasIndex(p => new { p.UserProfileId, p.SkillId })
            //    .IsUnique();

            builder.Entity<ParticipantSkillProgress>()
                .Property(p => p.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Entity<ParticipantSkillProgress>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_ParticipantSkillProgresses_Status_NotLocked",
                    "[Status] <> 'Locked'"));

            builder.Entity<Event>()
                .Property(e => e.RegistrationType)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Entity<EventStaffAssignment>()
                .HasOne<Event>().WithMany().HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EventStaffAssignment>()
                .HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventSkill>()
                .HasOne<Event>()
                .WithMany()
                .HasForeignKey(es => es.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventSkill>()
                .HasOne<Skill>()
                .WithMany()
                .HasForeignKey(es => es.SkillId)
                .OnDelete(DeleteBehavior.Cascade);

            // EventEnrollmet Conditions
            builder.Entity<EventEnrollment>()
                .HasOne<Event>().WithMany().HasForeignKey(e => e.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<EventEnrollment>()
                .HasOne<UserProfile>().WithMany().HasForeignKey(e => e.UserProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<EventEnrollment>()
                .HasIndex(e => new { e.EventId, e.UserProfileId })
                .IsUnique();
        }
    }
}
