using System.Reflection;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Commands.ApproveFinancialPeriod;
using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Queries.GetMissingFinancialFiles;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using InventorySystem.Domain.FinancialAnalysis.Enums;
using InventorySystem.Infrastructure.Persistence.Contexts;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventorySystem.Application.Tests.FinancialAnalysis;

public class FinancialPeriodApprovalTransactionTests {
    private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=InventorySystem_ConcurrencyTests;Integrated Security=True;TrustServerCertificate=True;";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Approval_CommitOrAuditFailure_PreservesCorrectDatabaseState(bool auditFailure){
        await VerifyDatabaseAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        int? periodId = null;

        try {
            await using (var setup = new ApplicationDbContext(options)){
                var branchCount = await setup.Branches.CountAsync(x =>
                    !x.IsDeleted && x.IsActive &&
                    x.BranchCode != "0" &&
                    x.BranchCode != "001" &&
                    x.BranchCode != "002");

                Assert.Equal(0, branchCount);

                var period = new FinancialPeriod {
                    StartDate = new DateTime(2099, 10, 1),
                    EndDate = new DateTime(2099, 10, 7),
                    Status = FinancialPeriodStatus.Ready,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                setup.FinancialPeriods.Add(period);
                await setup.SaveChangesAsync();
                periodId = period.Id;

                foreach (var gender in new[] { FinancialGender.Male, FinancialGender.Female }){
                    setup.FinancialUploads.Add(new FinancialUpload {
                        FinancialPeriodId = period.Id,
                        FileType = FinancialFileType.Transfer,
                        Scope = FinancialFileScope.AllBranches,
                        Gender = gender,
                        OriginalFileName = "approval-test.xlsx",
                        StoredFileName = Guid.NewGuid().ToString("N") + ".xlsx",
                        StoragePath = "integration-test-only",
                        FileHash = Guid.NewGuid().ToString("N"),
                        FileSize = 100,
                        Version = 1,
                        Status = FinancialUploadStatus.Valid,
                        IsActive = true,
                        IsDeleted = false,
                        UploadedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await setup.SaveChangesAsync();
            }

            var audit = new TestAuditService(auditFailure);

            await using (var context = new ApplicationDbContext(options)){
                var mediator = DispatchProxy.Create<IMediator, MissingFilesMediatorProxy>();
                ((MissingFilesMediatorProxy)(object)mediator).Context = context;

                var handler = new ApproveFinancialPeriodCommandHandler(
                    context,
                    new TestCurrentUserService(),
                    audit,
                    mediator);

                var command = new ApproveFinancialPeriodCommand {
                    Id = periodId.Value
                };

                if (auditFailure){
                    await Assert.ThrowsAsync<InvalidOperationException>(
                        () => handler.Handle(command, CancellationToken.None));
                }
                else {
                    Assert.True(await handler.Handle(command, CancellationToken.None));
                }
            }

            Assert.Equal(1, audit.CallCount);

            // Fresh DbContext verifies committed database state, not tracked objects.
            await using (var verify = new ApplicationDbContext(options)){
                var persisted = await verify.FinancialPeriods
                    .AsNoTracking()
                    .SingleAsync(x => x.Id == periodId.Value);

                if (auditFailure){
                    Assert.Equal(FinancialPeriodStatus.Ready, persisted.Status);
                    Assert.Null(persisted.ApprovedAt);
                    Assert.Null(persisted.ApprovedBy);
                }
                else {
                    Assert.Equal(FinancialPeriodStatus.Approved, persisted.Status);
                    Assert.NotNull(persisted.ApprovedAt);
                    Assert.Equal("integration-test", persisted.ApprovedBy);
                }
            }
        }
        finally {
            if (periodId.HasValue){
                await using var cleanup = new ApplicationDbContext(options);

                await cleanup.FinancialUploads
                    .Where(x => x.FinancialPeriodId == periodId.Value)
                    .ExecuteDeleteAsync();

                await cleanup.FinancialPeriods
                    .Where(x => x.Id == periodId.Value)
                    .ExecuteDeleteAsync();
            }
        }
    }

    private static async Task VerifyDatabaseAsync(){
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CASE WHEN DB_NAME() = N'InventorySystem_ConcurrencyTests' AND CONVERT(int,SERVERPROPERTY('IsLocalDB')) = 1 THEN 1 ELSE 0 END";
        Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync()));
    }

    private sealed class TestCurrentUserService : ICurrentUserService {
        public int? UserId => null;
        public string? Username => "integration-test";
        public IReadOnlyCollection<string> Roles => Array.Empty<string>();
        public bool IsManager => false;
        public bool IsAdmin => false;
    }

    private sealed class TestAuditService : IAuditLogService {
        private readonly bool _fail;
        public int CallCount { get; private set; }

        public TestAuditService(bool fail){
            _fail = fail;
        }

        public Task LogAsync(
            string action,
            string entity,
            string? entityId = null,
            string? details = null,
            string status = "Success",
            CancellationToken cancellationToken = default){
            Assert.Equal("Approve", action);
            Assert.Equal("FinancialPeriod", entity);
            CallCount++;

            if (_fail){
                throw new InvalidOperationException("Simulated audit failure.");
            }

            return Task.CompletedTask;
        }
    }

    public class MissingFilesMediatorProxy : DispatchProxy {
        public ApplicationDbContext Context { get; set; } = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args){
            if (method?.Name == "Send" &&
                args is { Length: >= 2 } &&
                args[0] is GetMissingFinancialFilesQuery query){
                var cancellationToken = args[1] is CancellationToken token
                    ? token
                    : CancellationToken.None;

                return new GetMissingFinancialFilesQueryHandler(Context)
                    .Handle(query, cancellationToken);
            }

            throw new NotSupportedException(
                "Only GetMissingFinancialFilesQuery is supported by this test mediator.");
        }
    }
}