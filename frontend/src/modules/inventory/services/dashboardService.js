import apiClient from "../../../services/api/apiClient";
import { downloadReport } from "./reportService";

export async function getInventoryDashboard(sessionId) {
  if (!sessionId) {
    throw new Error("Session ID is required.");
  }

  return apiClient.get(
    `/api/InventorySessions/${sessionId}/dashboard`
  );
}

export async function exportDashboardExcel(sessionId, language = "ar") {
  if (!sessionId) {
    throw new Error("Session ID is required.");
  }

  return downloadReport(`/api/InventorySessions/${sessionId}/dashboard/export/excel?language=${encodeURIComponent(language)}`, "xlsx");
}

export async function exportDashboardPdf(sessionId, language = "ar", format = "pdf") {
  if (!sessionId) {
    throw new Error("Session ID is required.");
  }

  return downloadReport(`/api/InventorySessions/${sessionId}/dashboard/export/${["executive", "recommendations"].includes(format) ? format : "pdf"}?language=${encodeURIComponent(language)}`, "pdf");
}

export async function getInventoryComparison({
  sessionId,
  pageNumber = 1,
  pageSize = 20,
  itemCode = "",
  itemName = "",
  merchandiseType = "All",
  reviewOnly = false,
  categoryId = null,
  catalogSelection = "",
  unitId = null,
  withoutUnit = false,
  status = "",
  sortBy = "ItemCode",
  descending = false,
  scope = null,
  language = "ar",
  pairView = false,
}) {
  if (!sessionId && !scope) {
    throw new Error("Session ID is required.");
  }

  const params = new URLSearchParams({language});
  if(scope){params.set("sessionId", "0");Object.entries(scope).forEach(([k,v])=>{if(v!==""&&v!=null)params.set(k,v);});}

  if (catalogSelection) params.set("catalogSelection", catalogSelection);
  if (pairView) params.set("pairView", "true");
  if (merchandiseType !== "All") params.set("merchandiseType", merchandiseType);
  if (reviewOnly) params.set("reviewOnly", "true");
  params.set("pageNumber", pageNumber);
  params.set("pageSize", pageSize);
  params.set("sortBy", sortBy);
  params.set("descending", descending);

  if (itemCode?.trim()) {
    params.set("itemCode", itemCode.trim());
  }

  if (itemName?.trim()) {
    params.set("itemName", itemName.trim());
  }

  if (
    categoryId !== null &&
    categoryId !== undefined &&
    categoryId !== ""
  ) {
    params.set("categoryId", categoryId);
  }

  if (
    unitId !== null &&
    unitId !== undefined &&
    unitId !== ""
  ) {
    params.set("unitId", unitId);
  }

  if (withoutUnit) {
    params.set("withoutUnit", "true");
  }

  if (status && status !== "All") {
    params.set("status", status);
  }

  return apiClient.get(
    `/api/InventorySessions/${scope ? "comparison/consolidated" : `${sessionId}/comparison`}?${params.toString()}`
  );
}


export async function getPotentialMatches(sessionId,pageNumber = 1,pageSize = 20){
  if (!sessionId) throw new Error("Session ID is required.");
  return apiClient.get(`/api/InventorySessions/${sessionId}/comparison/potential-matches?pageNumber=${pageNumber}&pageSize=${pageSize}`);
}

export function getConsolidatedOverview(filters) {
  const params = new URLSearchParams();
  Object.entries(filters).forEach(([key,value])=>{if(value!==""&&value!=null)params.set(key,value);});
  return apiClient.get(`/api/InventorySessions/comparison/consolidated/overview?${params}`);
}

export function getConsolidatedDashboard(filters) {
  const params = new URLSearchParams();
  Object.entries(filters).forEach(([key, value]) => { if (value !== "" && value != null) params.set(key, value); });
  return apiClient.get(`/api/InventorySessions/dashboard/consolidated?${params}`);
}

export function exportConsolidatedDashboard(filters, format, language) {
  const params = new URLSearchParams({language});
  Object.entries(filters).forEach(([key, value]) => { if (value !== "" && value != null) params.set(key, value); });
  return downloadReport(`/api/InventorySessions/dashboard/consolidated/export/${format}?${params}`, format === "excel" ? "xlsx" : "pdf");
}
