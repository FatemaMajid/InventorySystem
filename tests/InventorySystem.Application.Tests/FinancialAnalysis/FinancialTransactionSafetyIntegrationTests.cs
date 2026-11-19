using System.Data.Common;
using System.IO;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.DTOs.FinancialAnalysis.FinancialPeriod;
using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Commands.CreateFinancialPeriod;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using InventorySystem.Domain.FinancialAnalysis.Enums;
using InventorySystem.Infrastructure.AuditLogs;
using InventorySystem.Infrastructure.Persistence.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InventorySystem.Application.Tests.FinancialAnalysis;

public class FinancialTransactionSafetyIntegrationTests{
    private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=InventorySystem_ConcurrencyTests;Integrated Security=True;TrustServerCertificate=True;";

    [Fact]
    public async Task Create_CommitSucceededButAcknowledgmentLost_ReturnsSuccessWithOneAudit(){
        await EnsureIsolatedLocalDbAsync();
        var interceptor = new LoseCommitAcknowledgmentInterceptor();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString).AddInterceptors(interceptor).Options;
        using var services = new ServiceCollection()
            .AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(ConnectionString))
            .AddScoped<IApplicationDbContext>(p => p.GetRequiredService<ApplicationDbContext>())
            .BuildServiceProvider();
        var currentUser = new TestCurrentUser();
        int? createdId = null;
        try{
            await using var context = new ApplicationDbContext(options);
            var handler = new CreateFinancialPeriodCommandHandler(
                context, currentUser, new AuditLogService(context,currentUser),
                services.GetRequiredService<IServiceScopeFactory>());
            try{
                createdId = await handler.Handle(new CreateFinancialPeriodCommand{
                    FinancialPeriod = new CreateFinancialPeriodDto{
                        StartDate = new DateTime(2098, 2, 1),
                        EndDate = new DateTime(2098, 2, 7)
                    }
                }, CancellationToken.None);
            }
            catch{
                // Preserve cleanup ability even when the handler throws after a real commit.
                createdId = context.ChangeTracker.Entries<FinancialPeriod>()
                    .Select(e=>e.Entity.Id).FirstOrDefault();
                throw;
            }
            Assert.True(interceptor.Injected);
            await using var verify = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options);
            Assert.Equal(1,await verify.FinancialPeriods.AsNoTracking().CountAsync(x=>x.Id==createdId));
            var audits = await verify.AuditLogs.AsNoTracking()
                .Where(x=>x.Entity=="FinancialPeriod" && x.EntityId==createdId.ToString() && x.Action=="Create")
                .ToListAsync();
            Assert.Single(audits);
            Assert.Contains("CommitMarker=",audits[0].Details ?? "");
        }
        finally{
            if (createdId is > 0){
                await using var cleanup = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options);
                await cleanup.AuditLogs.Where(x=>x.Entity=="FinancialPeriod" && x.EntityId==createdId.Value.ToString() && x.Action=="Create").ExecuteDeleteAsync();
                await cleanup.FinancialPeriods.Where(x=>x.Id==createdId.Value).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task FinancialUpload_TransitionToDeleted_DeactivatesAndAllowsReplacement(){
        await EnsureIsolatedLocalDbAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options;
        int? periodId = null;
        try{
            await using(var setup = new ApplicationDbContext(options)){
                var period = new FinancialPeriod{
                    StartDate = new DateTime(2098, 3, 1),EndDate = new DateTime(2098, 3, 7),
                    Status = FinancialPeriodStatus.Draft,CreatedAt = DateTime.UtcNow
                };
                setup.FinancialPeriods.Add(period);
                await setup.SaveChangesAsync();
                periodId=period.Id;
                setup.FinancialUploads.Add(MakeUpload(period.Id,1));
                await setup.SaveChangesAsync();
            }
            await using(var deletion = new ApplicationDbContext(options)){
                var original = await deletion.FinancialUploads.SingleAsync(x=>x.FinancialPeriodId==periodId);
                original.IsDeleted=true;
                await deletion.SaveChangesAsync();
            }
            await using(var replacement = new ApplicationDbContext(options)){
                var old = await replacement.FinancialUploads.AsNoTracking().SingleAsync(x=>x.FinancialPeriodId==periodId);
                Assert.True(old.IsDeleted);
                Assert.False(old.IsActive);
                replacement.FinancialUploads.Add(MakeUpload(periodId.Value,2));
                await replacement.SaveChangesAsync();
                Assert.Equal(1,await replacement.FinancialUploads.CountAsync(x=>x.FinancialPeriodId==periodId && x.IsActive && !x.IsDeleted));
            }
        }
        finally{
            if(periodId.HasValue){
                await using var cleanup = new ApplicationDbContext(options);
                await cleanup.FinancialUploads.Where(x=>x.FinancialPeriodId==periodId.Value).ExecuteDeleteAsync();
                await cleanup.FinancialPeriods.Where(x=>x.Id==periodId.Value).ExecuteDeleteAsync();
            }
        }
    }

    private static FinancialUpload MakeUpload(int periodId,int version)=>new(){
        FinancialPeriodId=periodId,FileType=FinancialFileType.Transfer,
        Scope=FinancialFileScope.AllBranches,Gender=FinancialGender.Male,
        OriginalFileName="safety-test.xlsx",StoredFileName=Guid.NewGuid().ToString("N")+".xlsx",
        StoragePath="isolated-integration-test-only",FileHash=Guid.NewGuid().ToString("N"),
        FileSize=100,Version=version,Status=FinancialUploadStatus.Valid,
        IsActive=true,IsDeleted=false,UploadedAt=DateTime.UtcNow,CreatedAt=DateTime.UtcNow
    };

    private static async Task EnsureIsolatedLocalDbAsync(){
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command=connection.CreateCommand();
        command.CommandText="SELECT CASE WHEN DB_NAME() = N'InventorySystem_ConcurrencyTests' AND CONVERT(int,SERVERPROPERTY('IsLocalDB')) = 1 THEN 1 ELSE 0 END";
        Assert.Equal(1,Convert.ToInt32(await command.ExecuteScalarAsync()));
    }

    private sealed class TestCurrentUser : ICurrentUserService{
        public int? UserId=>null;
        public string? Username=>"transaction-safety-test";
        public IReadOnlyCollection<string> Roles=>Array.Empty<string>();
        public bool IsManager=>false;
        public bool IsAdmin=>false;
    }

    private sealed class LoseCommitAcknowledgmentInterceptor:DbTransactionInterceptor{
        private int _triggered;
        public bool Injected=>_triggered==1;
        public override Task TransactionCommittedAsync(DbTransaction transaction,TransactionEndEventData eventData,CancellationToken cancellationToken=default){
            if (Interlocked.Exchange(ref _triggered,1)==0){
                throw new IOException("Simulated lost acknowledgment AFTER transaction committed.");
            }
            return Task.CompletedTask;
        }
    }
}
