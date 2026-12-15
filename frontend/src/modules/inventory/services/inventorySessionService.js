import apiClient from "../../../services/api/apiClient";

export async function getInventorySessions({
    pageNumber = 1,
    pageSize = 20,
    branchId,
    storeId,
    inventoryType,
    dateFrom,
    dateTo,
    status,
    sessionNumber,
    sortBy,
    descending,
} = {}) {
    const params = new URLSearchParams();

    params.set("pageNumber", pageNumber);
    params.set("pageSize", pageSize);

    if (branchId) {
        String(branchId).split(",").forEach(id=>params.append("branchIds",id));
    }

    if (storeId) {
        String(storeId).split(",").forEach(id=>params.append("storeIds",id));
    }

    if (inventoryType) {
        params.set("inventoryType", inventoryType);
    }

    if (dateFrom) {
        params.set("dateFrom", dateFrom);
    }

    if (dateTo) {
        params.set("dateTo", dateTo);
    }

    if (status) {
        params.set("status", status);
    }

    if (sessionNumber) {
        params.set("sessionNumber", sessionNumber);
    }

    if (sortBy) {
        params.set("sortBy", sortBy);
    }

    if (descending !== undefined) {
        params.set("descending", descending);
    }

    return apiClient.get(
        `/api/InventorySessions?${params.toString()}`
    );
}

export async function previewInventoryFile(file) {
    const formData = new FormData();

    formData.append("file", file);

    return apiClient.postForm(
        "/api/InventorySessions/import/preview",
        formData
    );
}

export async function confirmInventorySession({
    inventoryType,
    beforeFile,
    afterFile,
    branchId,
    storeId,
}) {
    const formData = new FormData();

    formData.append("beforeFile", beforeFile);
    formData.append("afterFile", afterFile);
    formData.append("branchId", branchId);
    formData.append("storeId", storeId);

    return apiClient.postForm(
        `/api/InventorySessions/import/confirm?inventoryType=${inventoryType}`,
        formData
    );
}
export async function updateInventorySession(id, inventoryType, inventoryDate) {
    return apiClient.put(`/api/InventorySessions/${id}`, { inventoryType: Number(inventoryType), inventoryDate });
}
export async function replaceInventorySessionExcel(id, beforeFile, afterFile) {
    const data = new FormData();
    data.append("beforeFile", beforeFile);
    data.append("afterFile", afterFile);
    return apiClient.put(`/api/InventorySessions/${id}/excel`, data);
}
export async function deleteInventorySession(id) {
    return apiClient.delete(`/api/InventorySessions/${id}`);
}
