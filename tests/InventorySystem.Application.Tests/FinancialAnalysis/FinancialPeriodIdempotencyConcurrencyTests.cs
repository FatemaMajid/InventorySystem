using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.DTOs.FinancialAnalysis.FinancialPeriod;
using InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Commands.CreateFinancialPeriod;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using InventorySystem.Infrastructure.AuditLogs;
using InventorySystem.Infrastructure.Persistence.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InventorySystem.Application.Tests.FinancialAnalysis;

public class FinancialPeriodIdempotencyConcurrencyTests{
    [Fact]
    public async Task ConcurrentSameKeyCreatesExactlyOnePeriodAndOneAudit(){
        await WithDatabaseAsync(async (connectionString,services)=>{
            var key=Guid.NewGuid().ToString("N");
            var start=new DateTime(2096,4,1);
            var end=new DateTime(2096,4,7);
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(40));
            var ready=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<int> RunAsync(){
                await ready.Task.WaitAsync(timeout.Token);
                await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
                var currentUser=new CurrentUser();
                var handler=new CreateFinancialPeriodCommandHandler(db,currentUser,new AuditLogService(db,currentUser),services.GetRequiredService<IServiceScopeFactory>());
                return await handler.Handle(new CreateFinancialPeriodCommand{
                    IdempotencyKey=key,
                    FinancialPeriod=new CreateFinancialPeriodDto{StartDate=start,EndDate=end}
                },timeout.Token);
            }
            var first=Task.Run(RunAsync);
            var second=Task.Run(RunAsync);
            ready.SetResult();
            var ids=await Task.WhenAll(first,second).WaitAsync(timeout.Token);
            Assert.Equal(ids[0],ids[1]);
            await using var verify=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
            Assert.Equal(1,await verify.FinancialPeriodRequests.AsNoTracking().CountAsync(x=>x.Owner=="batch29-test-user" && x.RequestKey==key));
            Assert.Equal(1,await verify.FinancialPeriods.AsNoTracking().CountAsync(x=>x.Id==ids[0]));
            Assert.Equal(1,await verify.AuditLogs.AsNoTracking().CountAsync(x=>x.Entity=="FinancialPeriod" && x.EntityId==ids[0].ToString() && x.Action=="Create"));
        });
    }
    [Fact]
    public async Task DistinctKeysMayCreatePeriodsWithIdenticalDates(){
        await WithDatabaseAsync(async (connectionString,services)=>{
            async Task<int> CreateAsync(string key){
                await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
                var currentUser=new CurrentUser();
                return await new CreateFinancialPeriodCommandHandler(db,currentUser,new AuditLogService(db,currentUser),services.GetRequiredService<IServiceScopeFactory>())
                    .Handle(new CreateFinancialPeriodCommand{IdempotencyKey=key,
                        FinancialPeriod=new CreateFinancialPeriodDto{StartDate=new DateTime(2096,5,1),EndDate=new DateTime(2096,5,7)}},CancellationToken.None);
            }
            var id1=await CreateAsync(Guid.NewGuid().ToString("N"));
            var id2=await CreateAsync(Guid.NewGuid().ToString("N"));
            Assert.NotEqual(id1,id2);
            await using var verify=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options);
            Assert.Equal(2,await verify.FinancialPeriods.AsNoTracking().CountAsync(x=>x.StartDate==new DateTime(2096,5,1) && x.EndDate==new DateTime(2096,5,7)));
        });
    }
    private static async Task WithDatabaseAsync(Func<string,ServiceProvider,Task> run){
        const string master=@"Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=True;TrustServerCertificate=True;";
        await using(var connection=new SqlConnection(master)){
            await connection.OpenAsync();
            await using var command=connection.CreateCommand();
            command.CommandText="SELECT CONVERT(int,SERVERPROPERTY('IsLocalDB'))";
            Assert.Equal(1,Convert.ToInt32(await command.ExecuteScalarAsync()));
        }
        var name="InventorySystem_Batch29Tests_"+Guid.NewGuid().ToString("N");
        var connectionString=$@"Server=(localdb)\MSSQLLocalDB;Database={name};Integrated Security=True;TrustServerCertificate=True;";
        var options=new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options;
        using var services=new ServiceCollection()
            .AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(connectionString))
            .AddScoped<IApplicationDbContext>(p=>p.GetRequiredService<ApplicationDbContext>())
            .BuildServiceProvider();
        try{
            await using(var db=new ApplicationDbContext(options)) await db.Database.MigrateAsync();
            await run(connectionString,services);
        }
        finally{
            Assert.StartsWith("InventorySystem_Batch29Tests_",name);
            await using var cleanup=new ApplicationDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
    private sealed class CurrentUser:ICurrentUserService{
        public int? UserId=>null;
        public string? Username=>"batch29-test-user";
        public IReadOnlyCollection<string> Roles=>Array.Empty<string>();
        public bool IsManager=>false;
        public bool IsAdmin=>false;
    }
}