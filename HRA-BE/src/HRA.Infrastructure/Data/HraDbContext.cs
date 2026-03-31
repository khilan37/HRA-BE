using HRA.Domain.Entities;
using HRA.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HRA.Infrastructure.Data;

/// <summary>
/// Main database context for the HRA platform.
/// Uses separate schemas for domain separation.
/// </summary>
public class HraDbContext : IdentityDbContext<ApplicationUser>
{
    public HraDbContext(DbContextOptions<HraDbContext> options) : base(options) { }

    // Core entities
    public DbSet<Employer> Employers => Set<Employer>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Dependent> Dependents => Set<Dependent>();
    public DbSet<HraPlan> HraPlans => Set<HraPlan>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<HraLedgerEntry> HraLedgerEntries => Set<HraLedgerEntry>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<StateConfig> StateConfigs => Set<StateConfig>();
    public DbSet<HraBalance> HraBalances => Set<HraBalance>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<ClaimActivityLog> ClaimActivityLogs => Set<ClaimActivityLog>();
    public DbSet<EmailLog> EmailLogs => Set<EmailLog>();
    public DbSet<OtpToken> OtpTokens => Set<OtpToken>();
    public DbSet<OcrResult> OcrResults => Set<OcrResult>();
    public DbSet<ChatbotLog> ChatbotLogs => Set<ChatbotLog>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<EmployeeInsuranceEnrollment> EmployeeInsuranceEnrollments => Set<EmployeeInsuranceEnrollment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identity tables → "auth" schema
        builder.Entity<ApplicationUser>().ToTable("Users", "auth");

        // ── Employer ──
        builder.Entity<Employer>(entity =>
        {
            entity.ToTable("Employers", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CompanyName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.EIN).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.EIN).IsUnique();
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── HRA Plan ──
        builder.Entity<HraPlan>(entity =>
        {
            entity.ToTable("HraPlans", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlanName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.MonthlyContributionSingle).HasPrecision(18, 2);
            entity.Property(e => e.MonthlyContributionFamily).HasPrecision(18, 2);
            entity.Property(e => e.AnnualCapSingle).HasPrecision(18, 2);
            entity.Property(e => e.AnnualCapFamily).HasPrecision(18, 2);
            entity.Property(e => e.MaxRolloverAmount).HasPrecision(18, 2);
            entity.HasOne(e => e.Employer)
                  .WithMany(emp => emp.HraPlans)
                  .HasForeignKey(e => e.EmployerId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Employee ──
        builder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.WorkEmail).HasMaxLength(256);
            entity.Property(e => e.PersonalEmail).HasMaxLength(256);
            entity.Property(e => e.HraBalance).HasPrecision(18, 2);
            entity.Property(e => e.SSNLastFour).HasMaxLength(4);
            entity.Property(e => e.Department).HasMaxLength(100);
            entity.Property(e => e.JobTitle).HasMaxLength(150);
            entity.Property(e => e.InvitedBy).HasMaxLength(450);
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.WorkEmail);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.EmployerId);
            entity.HasOne(e => e.Employer)
                  .WithMany(emp => emp.Employees)
                  .HasForeignKey(e => e.EmployerId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.HraPlan)
                  .WithMany(p => p.Employees)
                  .HasForeignKey(e => e.HraPlanId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Invitation)
                  .WithOne()
                  .HasForeignKey<Employee>(e => e.InvitationId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        builder.Entity<EmployeeInsuranceEnrollment>(entity =>
        {
            entity.ToTable("EmployeeInsuranceEnrollments", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MarketplacePlanId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CarrierName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.PlanName).IsRequired().HasMaxLength(300);
            entity.Property(e => e.MetalLevel).HasMaxLength(50);
            entity.Property(e => e.MonthlyPremium).HasPrecision(18, 2);
            entity.Property(e => e.HouseholdIncome).HasPrecision(18, 2);
            entity.Property(e => e.ProofDocumentUrl).HasMaxLength(1000);
            entity.Property(e => e.ProofFileName).HasMaxLength(260);
            entity.HasIndex(e => e.EmployeeId);
            entity.HasIndex(e => new { e.EmployeeId, e.Status });
            entity.HasOne(e => e.Employee)
                  .WithMany(emp => emp.InsuranceEnrollments)
                  .HasForeignKey(e => e.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Dependent ──
        builder.Entity<Dependent>(entity =>
        {
            entity.ToTable("Dependents", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SSNLastFour).HasMaxLength(4);
            entity.HasOne(e => e.Employee)
                  .WithMany(emp => emp.Dependents)
                  .HasForeignKey(e => e.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Claim ──
        builder.Entity<Claim>(entity =>
        {
            entity.ToTable("Claims", "claims");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ClaimNumber).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.ClaimNumber).IsUnique();
            entity.HasIndex(e => e.EmployerId);
            entity.Property(e => e.ClaimedAmount).HasPrecision(18, 2);
            entity.Property(e => e.ApprovedAmount).HasPrecision(18, 2);
            entity.Property(e => e.PaidAmount).HasPrecision(18, 2);
            entity.Property(e => e.ProviderName).HasMaxLength(200);
            entity.Property(e => e.ProviderNPI).HasMaxLength(20);
            entity.Property(e => e.OcrConfidenceScore).HasPrecision(5, 4);
            entity.Property(e => e.FraudScore).HasPrecision(5, 4);
            entity.HasOne(e => e.Employee)
                  .WithMany(emp => emp.Claims)
                  .HasForeignKey(e => e.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Employer)
                  .WithMany()
                  .HasForeignKey(e => e.EmployerId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── HRA Balance ──
        builder.Entity<HraBalance>(entity =>
        {
            entity.ToTable("HraBalances", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AnnualLimit).HasPrecision(18, 2);
            entity.Property(e => e.AmountUsed).HasPrecision(18, 2);
            entity.Property(e => e.AmountPending).HasPrecision(18, 2);
            entity.Property(e => e.AmountAvailable).HasPrecision(18, 2);
            entity.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Employer).WithMany().HasForeignKey(e => e.EmployerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Claim Document ──
        builder.Entity<ClaimDocument>(entity =>
        {
            entity.ToTable("ClaimDocuments", "claims");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DocumentUrl).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.DocumentType).HasMaxLength(100);
            entity.HasOne(e => e.Claim).WithMany(c => c.Documents).HasForeignKey(e => e.ClaimId).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Claim Activity Log ──
        builder.Entity<ClaimActivityLog>(entity =>
        {
            entity.ToTable("ClaimActivityLogs", "claims");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PerformedBy).IsRequired().HasMaxLength(100);
            entity.HasOne(e => e.Claim).WithMany(c => c.ActivityLogs).HasForeignKey(e => e.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });

        // ── Payment ──
        builder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments", "payments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.PaymentReference).HasMaxLength(100);
            entity.Property(e => e.IdempotencyKey).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.IdempotencyKey).IsUnique();
            entity.HasOne(e => e.Claim)
                  .WithOne(c => c.Payment)
                  .HasForeignKey<Payment>(e => e.ClaimId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── HRA Ledger ──
        builder.Entity<HraLedgerEntry>(entity =>
        {
            entity.ToTable("HraLedgerEntries", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.RunningBalance).HasPrecision(18, 2);
            entity.Property(e => e.TransactionType).IsRequired().HasMaxLength(50);
            entity.HasOne(e => e.Employee)
                  .WithMany(emp => emp.LedgerEntries)
                  .HasForeignKey(e => e.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Audit Log ──
        builder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs", "audit");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(50);
            entity.Property(e => e.EntityType).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Timestamp);
            // No soft-delete filter — audit logs are immutable
        });

        // ── Notification ──
        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.NotificationType).HasMaxLength(50);
            entity.HasIndex(e => e.UserId);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── Appointment ──
        builder.Entity<Appointment>(entity =>
        {
            entity.ToTable("Appointments", "appointments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProviderExternalId).HasMaxLength(100);
            entity.Property(e => e.ProviderName).HasMaxLength(200);
            entity.Property(e => e.Specialty).HasMaxLength(150);
            entity.Property(e => e.Location).HasMaxLength(300);
            entity.Property(e => e.TimeZone).HasMaxLength(100);
            entity.Property(e => e.BookingReference).HasMaxLength(200);
            entity.HasIndex(e => e.EmployeeId);
            entity.HasIndex(e => e.BookingReference);
            entity.HasOne(e => e.Employee)
                  .WithMany(emp => emp.Appointments)
                  .HasForeignKey(e => e.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        // ── State Config ──
        builder.Entity<StateConfig>(entity =>
        {
            entity.ToTable("StateConfigs", "compliance");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StateCode).IsRequired().HasMaxLength(2);
            entity.Property(e => e.Version).HasMaxLength(20);
            entity.HasIndex(e => new { e.StateCode, e.IsActive });
        });

        // ── Email Log ──
        builder.Entity<EmailLog>(entity =>
        {
            entity.ToTable("EmailLogs", "auth");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ToEmail).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
        });

        // ── OTP Tokens ──
        builder.Entity<OtpToken>(entity =>
        {
            entity.ToTable("OtpTokens", "auth");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.Purpose).IsRequired().HasMaxLength(100);
            entity.Property(e => e.TokenHash).IsRequired();
            entity.Property(e => e.NewEmail).HasMaxLength(256);
            entity.HasIndex(e => new { e.UserId, e.Purpose, e.IsUsed }).HasDatabaseName("IX_OtpTokens_ActiveLookup");
        });

        // ── OCR Result ──
        builder.Entity<OcrResult>(entity =>
        {
            entity.ToTable("OcrResults", "claims");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EngineUsed).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RawResponse).HasColumnType("text");
            entity.HasOne<Domain.Entities.Claim>()
                  .WithMany()
                  .HasForeignKey(e => e.ClaimId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Chatbot Log (HIPAA append-only, no soft-delete) ──
        builder.Entity<ChatbotLog>(entity =>
        {
            entity.ToTable("ChatbotLogs", "chatbot");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.UserRole).IsRequired().HasMaxLength(50);
            entity.Property(e => e.MessageIn).HasColumnType("text");
            entity.Property(e => e.MessageOut).HasColumnType("text");
            entity.Property(e => e.TopicClassified).HasMaxLength(200);
            entity.Property(e => e.BlockReason).HasMaxLength(500);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Timestamp);
            // No query filter — chatbot logs are immutable / append-only
        });

        builder.Entity<Invitation>(entity =>
        {
            entity.ToTable("Invitations", "hra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.InvitedByUserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.EmployeeName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.EmployeeEmail).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Department).HasMaxLength(100);
            entity.Property(e => e.JobTitle).HasMaxLength(150);
            entity.Property(e => e.HraPlanTier).HasMaxLength(100);
            entity.Property(e => e.Token).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => new { e.EmployerId, e.Status });
            entity.HasIndex(e => new { e.EmployeeEmail, e.Status });
            entity.HasOne(e => e.Employer)
                  .WithMany()
                  .HasForeignKey(e => e.EmployerId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(e => !e.IsDeleted);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Domain.Common.BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
