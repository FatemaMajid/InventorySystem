using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Domain.Inventory.Catalog;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Infrastructure.Persistence.ItemAnalysis;

public sealed class CatalogContext(DbContextOptions<CatalogContext> options)
    : DbContext(options), ICatalogContext
{
    public DbSet<MainCategory> Main => Set<MainCategory>();
    public DbSet<SubCategory> Sub => Set<SubCategory>();
    public DbSet<PrefixRule> Rules => Set<PrefixRule>();
    public DbSet<GuideItem> Entries => Set<GuideItem>();
    public DbSet<InventoryLink> Links => Set<InventoryLink>();
    public DbSet<ReviewDecision> Reviews => Set<ReviewDecision>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var requiresSync = ChangeTracker.Entries().Any(e =>
            (e.Entity is PrefixRule or GuideItem) &&
            (e.State is EntityState.Added or EntityState.Deleted));

        if (!requiresSync || !Database.IsSqlServer())
            return await base.SaveChangesAsync(cancellationToken);

        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        var affected = await base.SaveChangesAsync(false, cancellationToken);
        await Database.ExecuteSqlRawAsync(
            "EXEC ItemAnalysis.SyncInventoryLinks", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        ChangeTracker.AcceptAllChanges();
        return affected;
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("ItemAnalysis");
        var main = model.Entity<MainCategory>();
        main.ToTable("ItemMainCategories").HasKey(c => c.Code);
        main.Property(c => c.Name).IsConcurrencyToken();

        var sub = model.Entity<SubCategory>();
        sub.ToTable("ItemSubCategories").HasKey(c => c.Code);
        sub.Property(c => c.Name).IsConcurrencyToken();
        sub.HasOne<MainCategory>().WithMany().HasForeignKey(c => c.MainCode);

        var rules = model.Entity<PrefixRule>();
        rules.ToTable("ItemClassificationRules").HasKey(r => r.Prefix);
        rules.HasOne<MainCategory>().WithMany().HasForeignKey(r => r.MainCode);
        rules.HasOne<SubCategory>().WithMany().HasForeignKey(r => r.SubCode);

        var items = model.Entity<GuideItem>();
        items.ToTable("ItemCatalog").HasKey(i => i.Code);
        items.HasOne<SubCategory>().WithMany().HasForeignKey(i => i.SubCode);
        items.Property(i => i.Name).IsConcurrencyToken();
        items.Property(i => i.Alias).IsConcurrencyToken();
        items.Property(i => i.Category).IsConcurrencyToken();
        items.Property(i => i.Unit).IsConcurrencyToken();

        var links = model.Entity<InventoryLink>();
        links.ToView("vInventoryByLocation", "ItemAnalysis");
        links.HasKey(l => l.DetailId);
        links.Property(l => l.DetailId).ValueGeneratedNever();

        var reviews = model.Entity<ReviewDecision>();
        reviews.ToTable("ItemClassificationReviews").HasKey(r => r.Id);
        reviews.HasIndex(r => new { r.DetailId, r.Signature }).IsUnique();
    }
}
