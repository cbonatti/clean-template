using MyTemplaceX.Domain.Entities;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql;
using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Infrastructure.Persistence;

/// <summary>Converte DateTime para UTC ao ler/gravar no banco.</summary>
[ExcludeFromCodeCoverage]
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
    }
}

/// <summary>Converte DateTime? para UTC ao ler/gravar no banco.</summary>
[ExcludeFromCodeCoverage]
public sealed class UtcNullableDateTimeConverter : ValueConverter<DateTime?, DateTime?>
{
    public UtcNullableDateTimeConverter()
        : base(
            v => v.HasValue
                ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc))
                : null,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null)
    {
    }
}

[ExcludeFromCodeCoverage]
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder
            .Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();

        configurationBuilder
            .Properties<DateTime?>()
            .HaveConversion<UtcNullableDateTimeConverter>();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx && pgEx.SqlState == "23505")
        {
            throw new UniqueConstraintViolationException(pgEx.ConstraintName, ex);
        }
    }

    public DbSet<Organization> Organizations { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Membership> Memberships { get; set; }
    public DbSet<Invitation> Invitations { get; set; }
    public DbSet<Session> Sessions { get; set; }
    public DbSet<VerificationToken> VerificationTokens { get; set; }
    public DbSet<ResetPasswordRequest> ResetPasswordRequests { get; set; }
    public DbSet<ChangeEmailRequest> ChangeEmailRequests { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Organization
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.ToTable("organization");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(255);
            entity.Property(e => e.Slug).HasColumnName("slug").HasMaxLength(255);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255);
            entity.Property(e => e.Phone).HasColumnName("phone").HasMaxLength(32);
            entity.Property(e => e.Address).HasColumnName("address").HasMaxLength(255);
            entity.Property(e => e.Website).HasColumnName("website").HasMaxLength(2000);
            entity.Property(e => e.Logo).HasColumnName("logo").HasMaxLength(2048);
            entity.Property(e => e.BillingCustomerId).HasColumnName("billingCustomerId").HasMaxLength(255);
            entity.Property(e => e.BillingEmail).HasColumnName("billingEmail").HasMaxLength(255);
            entity.Property(e => e.BillingLine1).HasColumnName("billingLine1").HasMaxLength(255);
            entity.Property(e => e.BillingLine2).HasColumnName("billingLine2").HasMaxLength(255);
            entity.Property(e => e.BillingCountry).HasColumnName("billingCountry").HasMaxLength(3);
            entity.Property(e => e.BillingPostalCode).HasColumnName("billingPostalCode").HasMaxLength(16);
            entity.Property(e => e.BillingCity).HasColumnName("billingCity").HasMaxLength(255);
            entity.Property(e => e.BillingState).HasColumnName("billingState").HasMaxLength(255);
            entity.Property(e => e.FacebookPage).HasColumnName("facebookPage").HasMaxLength(2000);
            entity.Property(e => e.InstagramProfile).HasColumnName("instagramProfile").HasMaxLength(2000);
            entity.Property(e => e.LinkedInProfile).HasColumnName("linkedInProfile").HasMaxLength(2000);
            entity.Property(e => e.TikTokProfile).HasColumnName("tikTokProfile").HasMaxLength(2000);
            entity.Property(e => e.XProfile).HasColumnName("xProfile").HasMaxLength(2000);
            entity.Property(e => e.YouTubeChannel).HasColumnName("youTubeChannel").HasMaxLength(2000);

            entity.HasIndex(e => e.Slug).IsUnique();
            entity.HasIndex(e => e.BillingCustomerId);
        });

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("user");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Email).HasColumnName("email");
            entity.Property(e => e.EmailVerified).HasColumnName("emailVerified");
            entity.Property(e => e.Password).HasColumnName("password").HasMaxLength(60);
            entity.Property(e => e.LastLogin).HasColumnName("lastLogin");
            entity.Property(e => e.Locale).HasColumnName("locale").HasMaxLength(8).HasDefaultValue("en-US");
            entity.Property(e => e.CompletedOnboarding).HasColumnName("completedOnboarding").HasDefaultValue(false);
            entity.Property(e => e.EnabledContactsNotifications).HasColumnName("enabledContactsNotifications").HasDefaultValue(false);
            entity.Property(e => e.EnabledInboxNotifications).HasColumnName("enabledInboxNotifications").HasDefaultValue(false);
            entity.Property(e => e.EnabledNewsletter).HasColumnName("enabledNewsletter").HasDefaultValue(false);
            entity.Property(e => e.EnabledProductUpdates).HasColumnName("enabledProductUpdates").HasDefaultValue(false);
            entity.Property(e => e.EnabledWeeklySummary).HasColumnName("enabledWeeklySummary").HasDefaultValue(false);
            entity.Property(e => e.EnabledTaskAssignedToMe).HasColumnName("enabledTaskAssignedToMe").HasDefaultValue(false);
            entity.Property(e => e.EnabledTaskAssignedToGroup).HasColumnName("enabledTaskAssignedToGroup").HasDefaultValue(false);
            entity.Property(e => e.Image).HasColumnName("image").HasMaxLength(2048);
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(64).IsRequired();
            entity.Property(e => e.Phone).HasColumnName("phone").HasMaxLength(32);
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt");

            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Name);
        });

        // Membership
        modelBuilder.Entity<Membership>(entity =>
        {
            entity.ToTable("membership");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.OrganizationId).HasColumnName("organizationId");
            entity.Property(e => e.UserId).HasColumnName("userId");
            entity.Property(e => e.Role).HasColumnName("role").HasMaxLength(16);
            entity.Property(e => e.IsOwner).HasColumnName("isOwner");
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");

            entity.HasIndex(e => new { e.OrganizationId, e.UserId }).IsUnique();
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.OrganizationId);
            entity.HasIndex(e => new { e.UserId, e.Role });
        });

        // Invitation
        modelBuilder.Entity<Invitation>(entity =>
        {
            entity.ToTable("invitation");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.OrganizationId).HasColumnName("organizationId");
            entity.Property(e => e.Token).HasColumnName("token");
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255);
            entity.Property(e => e.Role).HasColumnName("role").HasMaxLength(16);
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(16);
            entity.Property(e => e.LastSentAt).HasColumnName("lastSentAt");
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt");

            entity.HasOne(e => e.Organization)
                .WithMany()
                .HasForeignKey(e => e.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.OrganizationId);
            entity.HasIndex(e => e.Token);
        });

        // Session
        modelBuilder.Entity<Session>(entity =>
        {
            entity.ToTable("session");
            entity.HasKey(e => e.SessionToken);
            entity.Property(e => e.SessionToken).HasColumnName("sessionToken");
            entity.Property(e => e.UserId).HasColumnName("userId");
            entity.Property(e => e.Expires).HasColumnName("expires");
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt");

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Expires);
        });

        // VerificationToken
        modelBuilder.Entity<VerificationToken>(entity =>
        {
            entity.ToTable("verificationToken");
            entity.HasKey(e => new { e.Identifier, e.Token });
            entity.Property(e => e.Identifier).HasColumnName("identifier");
            entity.Property(e => e.Token).HasColumnName("token");
            entity.Property(e => e.Expires).HasColumnName("expires");

            entity.HasIndex(e => new { e.Identifier, e.Token }).IsUnique();
            entity.HasIndex(e => e.Token);
        });

        // ResetPasswordRequest
        modelBuilder.Entity<ResetPasswordRequest>(entity =>
        {
            entity.ToTable("resetPasswordRequest");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Email).HasColumnName("email");
            entity.Property(e => e.Expires).HasColumnName("expires");
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt");

            entity.HasIndex(e => e.Email);
        });

        // ChangeEmailRequest
        modelBuilder.Entity<ChangeEmailRequest>(entity =>
        {
            entity.ToTable("changeEmailRequest");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("userId");
            entity.Property(e => e.Email).HasColumnName("email");
            entity.Property(e => e.Expires).HasColumnName("expires");
            entity.Property(e => e.Valid).HasColumnName("valid").HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt");

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.UserId);
        });
    }
}

