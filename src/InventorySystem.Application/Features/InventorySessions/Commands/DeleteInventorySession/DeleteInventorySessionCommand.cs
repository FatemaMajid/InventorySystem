using MediatR;

namespace InventorySystem.Application.Features.InventorySessions.Commands.DeleteInventorySession;

public record DeleteInventorySessionCommand(int Id) : IRequest<bool>;
