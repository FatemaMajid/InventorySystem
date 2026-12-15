using InventorySystem.Domain.Enums;
using MediatR;

namespace InventorySystem.Application.Features.InventorySessions.Commands.UpdateInventorySession;

public sealed record UpdateInventorySessionCommand(int Id, InventoryType InventoryType, DateTime InventoryDate) : IRequest<bool>;
