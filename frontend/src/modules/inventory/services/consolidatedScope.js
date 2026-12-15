export function singleBranch(branch) {
    return branch && !String(branch).includes(",") ? branch : "";
}

export function consolidatedScope(year, type, branch, store) {
    const single = singleBranch(branch);
    const values = String(store ?? "").split(",").filter(Boolean);
    if (values.some(value => !/^\d+$/.test(value) || Number(value) <= 0)) {
        throw new Error("Warehouse filters must contain actual positive warehouse IDs.");
    }
    const ids = [...new Set(values)];
    return {
        year,
        inventoryType: type,
        branchId: single,
        branchIds: single ? "" : branch,
        storeId: single && ids.length === 1 ? ids[0] : "",
        storeIds: !single || ids.length > 1 ? ids.join(",") : "",
    };
}

export function inventoryTypes(value) {
    const types = [...new Set(String(value ?? "").split(",").filter(x => x === "1" || x === "2"))];
    return types.length ? types : ["2", "1"];
}

// Export one scope, including both inventory types when selected.
export function consolidatedExportScope(year, typeSelection, branch, store) {
    const types = inventoryTypes(typeSelection);
    const scope = consolidatedScope(year, types.length === 2 ? "2" : types[0], branch, store);
    return types.length === 2 ? { ...scope, combineTypes: true } : scope;
}
