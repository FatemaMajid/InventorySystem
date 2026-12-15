using System.Text.Json;
using InventorySystem.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Commands.DeleteInventorySession;

public sealed class DeleteInventorySessionCommandHandler : IRequestHandler<DeleteInventorySessionCommand, bool>
{
    private readonly IApplicationDbContext _context;
    private readonly IAuditLogService _auditLogService;

    public DeleteInventorySessionCommandHandler(IApplicationDbContext context, IAuditLogService auditLogService){
        _context = context;
        _auditLogService = auditLogService;
    }

    public async Task<bool> Handle(DeleteInventorySessionCommand request, CancellationToken cancellationToken){
        if (request.Id <= 0) return false;
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var session = await _context.InventorySessions.FirstOrDefaultAsync(x => x.Id == request.Id && !x.IsDeleted, cancellationToken);
        if (session == null) return false;
        var details = JsonSerializer.Serialize(new {
            sessionNumber = session.SessionNumber,
            branchId = session.BranchId,
            storeId = session.StoreId,
            inventoryDate = session.InventoryDate,
            inventoryType = session.InventoryType.ToString()
        });
        session.IsDeleted = true;
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(action: "SoftDelete", entity: "InventorySession", entityId: session.Id.ToString(), details: details, cancellationToken: cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
