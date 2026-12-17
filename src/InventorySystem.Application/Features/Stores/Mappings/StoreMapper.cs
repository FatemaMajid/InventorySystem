using InventorySystem.Application.DTOs.Store;
using InventorySystem.Domain.Entities;

namespace InventorySystem.Application.Features.Stores.Mappings;

internal static class StoreMapper
{
    public static Store ToEntity(CreateStoreDto dto)
        => new()
        {
            StoreCode = dto.StoreCode,
            StoreNameArabic = dto.StoreNameArabic,
            StoreNameEnglish = dto.StoreNameEnglish,
            BranchCode = dto.BranchCode,
            IsActive = dto.IsActive
        };

    public static void ApplyUpdate(
        Store store,
        UpdateStoreDto dto)
    {
        store.StoreCode = dto.StoreCode;
        store.StoreNameArabic = dto.StoreNameArabic;
        store.StoreNameEnglish = dto.StoreNameEnglish;
        store.BranchCode = dto.BranchCode;
        store.IsActive = dto.IsActive;
    }

    public static StoreDto ToDto(Store store)
        => new()
        {
            Id = store.Id,
            StoreCode = store.StoreCode,
            StoreNameArabic = store.StoreNameArabic,
            StoreNameEnglish = store.StoreNameEnglish,
            BranchCode = store.BranchCode,
            IsActive = store.IsActive
        };
}