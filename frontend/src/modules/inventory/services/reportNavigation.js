// Shared URL mapping for dashboard drill-down and report initialization.
const statusByKey = {
  increase: "Increase", decrease: "Decrease", match: "NoDifference",
  newlyCounted: "AfterOnly", fullyDepleted: "FullyDepleted", priceChanged: "PriceChanged",
  offsetting: "Offsetting", doubled: "Doubled",
};
const allowedStatuses = new Set(["All", ...Object.values(statusByKey)]);
export function reportLink(card, scope) {
  const params = new URLSearchParams({ tab: "comparison" });
  params.set("status", statusByKey[card.key] || "All");
  if (card.key === "unitNotDefined") params.set("unit", "WithoutUnit");
  for (const [key, value] of Object.entries(scope)) {
    if (value !== "" && value != null) params.set(key, String(value));
  }
  return `/reports?${params.toString()}`;
}
export function reportEntry(search) {
  const p = new URLSearchParams(search);
  const id = key => /^\d+$/.test(p.get(key) || "") && Number(p.get(key)) > 0 ? p.get(key) : "";
  const year = Number(p.get("year"));
  const raw = p.get("branchIds") || "";
  const multi = /^\d+(,\d+)*$/.test(raw) && raw.split(",").every(x=>Number(x)>0) ? [...new Set(raw.split(","))].sort((a,b)=>Number(a)-Number(b)).join(",") : "";
  const branch = id("branchId") || multi;
  const rawStores = p.get("storeIds") || "";
  const rawStore = p.get("storeId") || "";
  const validStores = !rawStores || (/^\d+(,\d+)*$/.test(rawStores) && rawStores.split(",").every(x => Number(x) > 0));
  const invalidWarehouseScope = p.has("storeType") || !validStores || (!!rawStore && !id("storeId")) || (!!rawStore && !!rawStores);
  return {
    mode: p.get("mode") === "combined" ? "combined" : "single",
    sessionId: id("sessionId"), tab: p.get("tab") === "comparison" ? "comparison" : "overview",
    status: allowedStatuses.has(p.get("status")) ? p.get("status") : "All",
    unit: p.get("unit") === "WithoutUnit" ? "WithoutUnit" : "All",
    year: Number.isInteger(year) && year >= 1900 && year <= 9998 ? String(year) : String(new Date().getFullYear()),
    type: p.get("inventoryType") === "1" ? "1" : "2",
    branch, store: id("storeId") || (validStores ? rawStores : ""), invalidWarehouseScope,
  };
}
