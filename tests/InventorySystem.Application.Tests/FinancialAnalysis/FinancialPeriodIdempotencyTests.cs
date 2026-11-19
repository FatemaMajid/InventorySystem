using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Common.Transactions;
using InventorySystem.Application.DTOs.FinancialAnalysis.FinancialPeriod;
using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Commands.CreateFinancialPeriod;
using InventorySystem.Infrastructure.AuditLogs;
using InventorySystem.Infrastructure.Persistence.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InventorySystem.Application.Tests.FinancialAnalysis;

public class FinancialPeriodIdempotencyTests{
    [Fact]
    public async Task Create_SameKeyReplayed_DoesNotDuplicate_AndDifferentPayloadConflicts(){
        await using(var sql = new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=True;TrustServerCertificate=True;")){
            await sql.OpenAsync();
            await using var cmd = sql.CreateCommand();
            cmd.CommandText = "SELECT CONVERT(int,SERVERPROPERTY('IsLocalDB'))";
            Assert.Equal(1,Convert.ToInt32(await cmd.ExecuteScalarAsync()));
        }
        // A unique LocalDB database avoids leftovers from a previous interrupted test run.
        var databaseName = "InventorySystem_IdempotencyTests_" + Guid.NewGuid().ToString("N");
        var connectionString = $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Integrated Security=True;TrustServerCertificate=True;";
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options;
        using var services = new ServiceCollection()
            .AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(connectionString))
            .AddScoped<IApplicationDbContext>(p=>p.GetRequiredService<ApplicationDbContext>())
            .BuildServiceProvider();
        var key = Guid.NewGuid().ToString("N");
        int id = 0;
        try{
            await using(var init = new ApplicationDbContext(options)) await init.Database.MigrateAsync();
            async Task<int> RunAsync(DateTime start,DateTime end){
                await using var db = new ApplicationDbContext(options);
                return await new CreateFinancialPeriodCommandHandler(db,new CurrentUser(),
                    new AuditLogService(db,new CurrentUser()),services.GetRequiredService<IServiceScopeFactory>())
                    .Handle(new CreateFinancialPeriodCommand{IdempotencyKey=key,
                        FinancialPeriod=new CreateFinancialPeriodDto{StartDate=start,EndDate=end}},CancellationToken.None);
            }
            id=await RunAsync(new DateTime(2097,1,1),new DateTime(2097,1,7));
            Assert.Equal(id,await RunAsync(new DateTime(2097,1,1),new DateTime(2097,1,7)));
            await Assert.ThrowsAsync<FinancialIdempotencyConflictException>(async()=>
                await RunAsync(new DateTime(2097,2,1),new DateTime(2097,2,7)));
            await using var verify = new ApplicationDbContext(options);
            Assert.Single(await verify.FinancialPeriodRequests.AsNoTracking().Where(x=>x.RequestKey==key).ToListAsync());
            Assert.Single(await verify.FinancialPeriods.AsNoTracking().Where(x=>x.Id==id).ToListAsync());
            Assert.Single(await verify.AuditLogs.AsNoTracking().Where(x=>x.Entity=="FinancialPeriod" && x.EntityId==id.ToString() && x.Action=="Create").ToListAsync());
        }
        finally{
            // Only the GUID-named database created by this test can be deleted.
            Assert.StartsWith("InventorySystem_IdempotencyTests_",databaseName);
            await using var cleanup = new ApplicationDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
    private sealed class CurrentUser : ICurrentUserService{
        public int? UserId=>null;
        public string? Username=>"batch28-test-user";
        public IReadOnlyCollection<string> Roles=>Array.Empty<string>();
        public bool IsManager=>false;
        public bool IsAdmin=>false;
    }
}
