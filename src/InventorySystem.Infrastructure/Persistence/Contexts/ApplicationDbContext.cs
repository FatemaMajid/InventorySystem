using InventorySystem.Domain.Entities;
using InventorySystem.Domain.Entities.Authorization;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using Microsoft.EntityFrameworkCore;
using InventorySystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace InventorySystem.Infrastructure.Persistence.Contexts;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Store> Stores => Set<Store>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Item> Items => Set<Item>();

    public DbSet<ItemLocation> ItemLocations => Set<ItemLocation>();

    public DbSet<ItemPrice> ItemPrices => Set<ItemPrice>();

    public DbSet<ItemPriceHistory> ItemPriceHistories
        => Set<ItemPriceHistory>();

    public DbSet<InventorySession> InventorySessions
        => Set<InventorySession>();

    public DbSet<InventoryDetail> InventoryDetails
        => Set<InventoryDetail>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<FinancialPeriod> FinancialPeriods
        => Set<FinancialPeriod>();

    public DbSet<FinancialPeriodRequest> FinancialPeriodRequests
        => Set<FinancialPeriodRequest>();

    public DbSet<FinancialUpload> FinancialUploads
        => Set<FinancialUpload>();

    public DbSet<FinancialAccountRow> FinancialAccountRows
        => Set<FinancialAccountRow>();

    public DbSet<TransferRecord> TransferRecords
        => Set<TransferRecord>();

    public DbSet<SettlementSummary> SettlementSummaries
        => Set<SettlementSummary>();

    public DbSet<SettlementRow> SettlementRows
        => Set<SettlementRow>();

    // Preserve intentionally inconsistent legacy rows used by regression tests; protect real transitions.
    private void ProtectFinancialUploadSoftDeleteTransitions(){
        foreach (var entry in ChangeTracker.Entries<FinancialUpload>()){
            if (entry.State == EntityState.Modified && entry.Entity.IsDeleted &&
                !entry.Property(x => x.IsDeleted).OriginalValue){
                entry.Entity.IsActive = false;
            }
        }
    }
    public override int SaveChanges(){
        ProtectFinancialUploadSoftDeleteTransitions();
        return base.SaveChanges();
    }
    public override int SaveChanges(bool acceptAllChangesOnSuccess){
        ProtectFinancialUploadSoftDeleteTransitions();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default){
        ProtectFinancialUploadSoftDeleteTransitions();
        return base.SaveChangesAsync(cancellationToken);
    }
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default){
        ProtectFinancialUploadSoftDeleteTransitions();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
    public new DatabaseFacade Database
        => base.Database;

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
