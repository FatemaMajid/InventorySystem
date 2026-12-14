using System.Text.Json;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Commands.UpdateInventorySession;

public sealed class UpdateInventorySessionCommandHandler : IRequestHandler<UpdateInventorySessionCommand, bool>{
    private readonly IApplicationDbContext _context;
    private readonly IAuditLogService _auditLogService;
    public UpdateInventorySessionCommandHandler(IApplicationDbContext context, IAuditLogService auditLogService){
        _context = context;
        _auditLogService = auditLogService;
    }
    public async Task<bool> Handle(UpdateInventorySessionCommand request, CancellationToken cancellationToken){
        if (request.Id <= 0 || request.InventoryDate == default ||
            (request.InventoryType != InventoryType.SemiAnnual && request.InventoryType != InventoryType.Annual)) return false;
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var session = await _context.InventorySessions.FirstOrDefaultAsync(x => x.Id == request.Id && !x.IsDeleted, cancellationToken);
        if (session == null) return false;
        var details = JsonSerializer.Serialize(new {
            previousInventoryType = session.InventoryType.ToString(),
            previousInventoryDate = session.InventoryDate,
            newInventoryType = request.InventoryType.ToString(),
            newInventoryDate = request.InventoryDate
        });
        session.InventoryType = request.InventoryType;
        session.InventoryDate = request.InventoryDate;
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(action: "Update", entity: "InventorySession", entityId: session.Id.ToString(), details: details, cancellationToken: cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
