import apiClient from "../../../../../services/api/apiClient";
const route = "/api/ItemAnalysis";
export const readScope = (year, type) =>
  apiClient.get(route + "?" + new URLSearchParams({ year, type }));
export const saveGuide = (kind, rows) =>
  apiClient.post(route + "/catalog", { kind, rows });
export const acceptReview = (line, note, kind) =>
  apiClient.post(route + "/reviews", {
    detailId: line.detailId,
    signature: line.signature,
    note: `[V87:${kind}] ${note}`,
  });
