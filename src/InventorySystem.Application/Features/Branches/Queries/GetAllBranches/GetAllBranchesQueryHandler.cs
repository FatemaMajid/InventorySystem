using InventorySystem.Application.Features.Branches.Mappings;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.DTOs.Branch;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.Branches.Queries.GetAllBranches;

public class GetAllBranchesQueryHandler
    : IRequestHandler<GetAllBranchesQuery, List<BranchDto>>
{
    private readonly IApplicationDbContext _context;

    public GetAllBranchesQueryHandler(
        IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<BranchDto>> Handle(
        GetAllBranchesQuery request,
        CancellationToken cancellationToken)
    {
        var branches = await _context.Branches
            .ToListAsync(cancellationToken);

        return branches.Select(BranchMapper.ToDto).ToList();
    }
}