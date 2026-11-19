using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Queries.GetMissingFinancialFiles;
using InventorySystem.Domain.Entities;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using InventorySystem.Domain.FinancialAnalysis.Enums;
using InventorySystem.Infrastructure.Persistence.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventorySystem.Application.Tests.FinancialAnalysis;

public class FinancialPeriodRulesRegressionTests {
    private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=InventorySystem_ConcurrencyTests;Integrated Security=True;TrustServerCertificate=True;";

    private static async Task VerifyDatabaseAsync(){
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CASE WHEN CONVERT(int, SERVERPROPERTY('IsLocalDB')) = 1 AND DB_NAME() = N'InventorySystem_ConcurrencyTests' THEN 1 ELSE 0 END";
        Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
    }

    private static ApplicationDbContext CreateContext(){
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task BranchActivation_ChangesRequiredFinancialFiles(){
        await VerifyDatabaseAsync();
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();

        try {
            var used = await context.Branches.Select(x => x.BranchCode).ToListAsync();
            var code = Enumerable.Range(900, 100)
                .Select(x => x.ToString())
                .FirstOrDefault(x => !used.Contains(x));

            Assert.False(string.IsNullOrEmpty(code));

            var branch = new Branch {
                BranchCode = code!,
                BranchNameArabic = "Integration Test Branch",
                IsActive = false,
                IsDeleted = false
            };
            var period = new FinancialPeriod {
                StartDate = new DateTime(2099, 6, 1),
                EndDate = new DateTime(2099, 6, 7),
                Status = FinancialPeriodStatus.Draft,
                CreatedAt = DateTime.UtcNow
            };

            context.Branches.Add(branch);
            context.FinancialPeriods.Add(period);
            await context.SaveChangesAsync();

            var handler = new GetMissingFinancialFilesQueryHandler(context);
            var query = new GetMissingFinancialFilesQuery(period.Id);

            var inactive = await handler.Handle(query, CancellationToken.None);
            Assert.NotNull(inactive);
            Assert.Equal(2, inactive!.Count);

            branch.IsActive = true;
            await context.SaveChangesAsync();

            var active = await handler.Handle(query, CancellationToken.None);
            Assert.NotNull(active);
            Assert.Equal(6, active!.Count);
            Assert.Equal(4, active.Count(x => x.BranchId == branch.Id));

            branch.IsActive = false;
            await context.SaveChangesAsync();

            var inactiveAgain = await handler.Handle(query, CancellationToken.None);
            Assert.NotNull(inactiveAgain);
            Assert.Equal(2, inactiveAgain!.Count);
        }
        finally {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public async Task DeletedActiveUpload_IsNotCountedAsValidFile(){
        await VerifyDatabaseAsync();
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();

        try {
            var period = new FinancialPeriod {
                StartDate = new DateTime(2099, 7, 1),
                EndDate = new DateTime(2099, 7, 7),
                Status = FinancialPeriodStatus.Draft,
                CreatedAt = DateTime.UtcNow
            };
            context.FinancialPeriods.Add(period);
            await context.SaveChangesAsync();

            var upload = new FinancialUpload {
                FinancialPeriodId = period.Id,
                FileType = FinancialFileType.Transfer,
                Scope = FinancialFileScope.AllBranches,
                Gender = FinancialGender.Male,
                OriginalFileName = "regression.xlsx",
                StoredFileName = "regression.xlsx",
                StoragePath = "integration-test-only",
                FileHash = Guid.NewGuid().ToString("N"),
                FileSize = 100,
                Version = 1,
                Status = FinancialUploadStatus.Valid,
                IsActive = true,
                IsDeleted = true,
                UploadedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            context.FinancialUploads.Add(upload);
            await context.SaveChangesAsync();

            var handler = new GetMissingFinancialFilesQueryHandler(context);
            var query = new GetMissingFinancialFilesQuery(period.Id);

            var missing = await handler.Handle(query, CancellationToken.None);
            Assert.NotNull(missing);
            Assert.Contains(missing!, x =>
                x.FileType == FinancialFileType.Transfer &&
                x.Gender == FinancialGender.Male);

            upload.IsDeleted = false;
            await context.SaveChangesAsync();

            var afterRestore = await handler.Handle(query, CancellationToken.None);
            Assert.NotNull(afterRestore);
            Assert.DoesNotContain(afterRestore!, x =>
                x.FileType == FinancialFileType.Transfer &&
                x.Gender == FinancialGender.Male);
        }
        finally {
            await transaction.RollbackAsync();
        }
    }
}