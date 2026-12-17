import { getToken, logoutIfCurrentToken } from "../../../services/authSession";
import { comparisonSort } from "./comparisonSort";
import API_BASE_URL from "../../../services/api/apiConfig";
import { reportFileName } from "./reportFileName.js";

export async function downloadReport(endpoint, extension = "") {
  const token = getToken();

  const response = await fetch(`${API_BASE_URL}${endpoint}`, {
    headers: { "Accept-Language": localStorage.getItem("language") === "en" ? "en" : "ar", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
  });

  if (response.status === 401) {
    logoutIfCurrentToken(token);
  }

  if (!response.ok) {
    const data = await response.json().catch(() => null);
    const message = data?.message ? `${data.message}${data.traceId && response.status >= 500 ? ` (${data.traceId})` : ""}` : null;
    throw new Error(message || `Request failed with status ${response.status}.`);
  }

  const blob = await response.blob();
  const disposition = response.headers.get("content-disposition") || "";
  const fileName = reportFileName(disposition, extension);

  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export function exportReport(sessionId, format, language = "ar", filters = {}, scope = null) {
  if (!sessionId && !scope) throw new Error("Session ID is required.");
  const params = new URLSearchParams({ language: language === "en" ? "en" : "ar" });
  if(scope){params.set("sessionId","0");Object.entries(scope).forEach(([k,v])=>{if(v!==""&&v!=null)params.set(k,v);});}
  if (format === "recommendations" && scope) return downloadReport(`/api/InventorySessions/comparison/consolidated/export/recommendations?${params}`, "pdf");
  if (format === "executive") return downloadReport(`/api/InventorySessions/${scope ? "comparison/consolidated" : `${sessionId}/comparison`}/export/executive?${params}`, "pdf");
  if (filters.search?.trim()) { params.set("itemCode", filters.search.trim()); params.set("itemName", filters.search.trim()); }
  if (filters.status && filters.status !== "All") params.set("status", filters.status);
  if (filters.unit === "WithoutUnit") params.set("withoutUnit", "true");
  else if (filters.unit && filters.unit !== "All") params.set("unitId", filters.unit);
  const { sortBy, descending } = comparisonSort(filters);
  params.set("descending", String(descending));
  params.set("sortBy", sortBy);
  return downloadReport(`/api/InventorySessions/${scope ? "comparison/consolidated" : `${sessionId}/comparison`}/export/${format === "pdf" ? "pdf" : "excel"}?${params}`, format === "pdf" ? "pdf" : "xlsx");
}
