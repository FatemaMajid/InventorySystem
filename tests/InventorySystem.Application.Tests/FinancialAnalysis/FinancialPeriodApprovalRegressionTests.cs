using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Commands.ApproveFinancialPeriod;
using InventorySystem.Domain.Entities;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using InventorySystem.Domain.FinancialAnalysis.Enums;
using InventorySystem.Infrastructure.Persistence.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventorySystem.Application.Tests.FinancialAnalysis;

public class FinancialPeriodApprovalRegressionTests {
    private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=InventorySystem_ConcurrencyTests;Integrated Security=True;TrustServerCertificate=True;";

    private static async Task VerifyDatabaseAsync(){
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CASE WHEN DB_NAME() = N'InventorySystem_ConcurrencyTests' AND CONVERT(int, SERVERPROPERTY('IsLocalDB')) = 1 THEN 1 ELSE 0 END";
        Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task Approve_ActivatedBranchWithMissingFiles_IsRejected(){
        await VerifyRejectionAsync(activateBranch: true, deleteUpload: false);
    }

    [Fact]
    public async Task Approve_DeletedActiveUpload_IsRejected(){
        await VerifyRejectionAsync(activateBranch: false, deleteUpload: true);
    }

    private static async Task VerifyRejectionAsync(bool activateBranch, bool deleteUpload){
        await VerifyDatabaseAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await using var transaction = await context.Database.BeginTransactionAsync();

        try {
            var existingActiveBranches = await context.Branches
                .CountAsync(x => !x.IsDeleted && x.IsActive &&
                    x.BranchCode != "0" &&
                    x.BranchCode != "001" &&
                    x.BranchCode != "002");

            Assert.Equal(0, existingActiveBranches);

            var period = new FinancialPeriod {
                StartDate = new DateTime(2099, 8, 1),
                EndDate = new DateTime(2099, 8, 7),
                Status = FinancialPeriodStatus.Ready,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            context.FinancialPeriods.Add(period);

            if (activateBranch){
                var usedCodes = await context.Branches
                    .Select(x => x.BranchCode).ToListAsync();

                var code = Enumerable.Range(900, 100)
                    .Select(x => x.ToString())
                    .FirstOrDefault(x => !usedCodes.Contains(x));

                Assert.False(string.IsNullOrEmpty(code));

                context.Branches.Add(new Branch {
                    BranchCode = code!,
                    BranchNameArabic = "Regression Test Branch",
                    IsActive = true,
                    IsDeleted = false
                });
            }

            await context.SaveChangesAsync();

            foreach (var gender in new[] { FinancialGender.Male, FinancialGender.Female }){
                context.FinancialUploads.Add(new FinancialUpload {
                    FinancialPeriodId = period.Id,
                    FileType = FinancialFileType.Transfer,
                    Scope = FinancialFileScope.AllBranches,
                    Gender = gender,
                    OriginalFileName = "regression.xlsx",
                    StoredFileName = "regression.xlsx",
                    StoragePath = "integration-test-only",
                    FileHash = Guid.NewGuid().ToString("N"),
                    FileSize = 100,
                    Version = 1,
                    Status = FinancialUploadStatus.Valid,
                    IsActive = true,
                    IsDeleted = deleteUpload && gender == FinancialGender.Male,
                    UploadedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await context.SaveChangesAsync();

            // The rejection occurs before these dependencies are used.
            var handler = new ApproveFinancialPeriodCommandHandler(
                context, null!, null!, null!);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => handler.Handle(
                    new ApproveFinancialPeriodCommand { Id = period.Id },
                    CancellationToken.None));

            var persisted = await context.FinancialPeriods
                .AsNoTracking()
                .SingleAsync(x => x.Id == period.Id);

            Assert.Equal(FinancialPeriodStatus.Ready, persisted.Status);
            Assert.Null(persisted.ApprovedAt);
            Assert.Null(persisted.ApprovedBy);
        }
        finally {
            await transaction.RollbackAsync();
        }
    }
}