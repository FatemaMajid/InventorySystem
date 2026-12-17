using InventorySystem.Application.DTOs.Branch;
using InventorySystem.Domain.Entities;

namespace InventorySystem.Application.Features.Branches.Mappings;

internal static class BranchMapper
{
    public static Branch ToEntity(CreateBranchDto dto)
        => new()
        {
            BranchCode = dto.BranchCode,
            BranchNameArabic = dto.BranchNameArabic,
            BranchNameEnglish = dto.BranchNameEnglish,
            Address = dto.Address,
            Phone = dto.Phone,
            IsActive = dto.IsActive
        };

    public static void ApplyUpdate(
        Branch branch,
        UpdateBranchDto dto)
    {
        branch.BranchCode = dto.BranchCode;
        branch.BranchNameArabic = dto.BranchNameArabic;
        branch.BranchNameEnglish = dto.BranchNameEnglish;
        branch.Address = dto.Address;
        branch.Phone = dto.Phone;
        branch.IsActive = dto.IsActive;
    }

    public static BranchDto ToDto(Branch branch)
        => new()
        {
            Id = branch.Id,
            BranchCode = branch.BranchCode,
            BranchNameArabic = branch.BranchNameArabic,
            BranchNameEnglish = branch.BranchNameEnglish,
            Address = branch.Address,
            Phone = branch.Phone,
            IsActive = branch.IsActive
        };
}