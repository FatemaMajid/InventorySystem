import { storesForBranch as selectStores } from "../../../services/locationOptions";
export const storeTypes = ["showroom", "main", "winter", "summer", "school", "furniture", "other"];
export function storesForBranch(stores, selectedBranch) {
    return selectedBranch ? selectStores(stores, [selectedBranch], selectedBranch.id) : [];
}
export function scopedFilters({year,type,half,branch,store}) {
    return {year,inventoryType:type,half:type === "1" ? half : "",branchId:branch,storeId:branch ? store : "",storeType:branch ? "" : store};
}
