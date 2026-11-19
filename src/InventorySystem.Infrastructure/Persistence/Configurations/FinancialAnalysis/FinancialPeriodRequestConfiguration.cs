using InventorySystem.Domain.FinancialAnalysis.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InventorySystem.Infrastructure.Persistence.Configurations.FinancialAnalysis;

public class FinancialPeriodRequestConfiguration : IEntityTypeConfiguration<FinancialPeriodRequest>{
    public void Configure(EntityTypeBuilder<FinancialPeriodRequest> builder){
        builder.ToTable("FinancialPeriodRequests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Owner).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RequestKey).HasMaxLength(32).IsRequired();
        builder.Property(x => x.PayloadHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasIndex(x => new {x.Owner, x.RequestKey}).IsUnique();
        builder.HasOne<FinancialPeriod>().WithMany().HasForeignKey(x => x.FinancialPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
