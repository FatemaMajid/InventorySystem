export function comparisonSort(filters) {
  const sortField = filters.sortField;
  if (sortField && sortField !== "default") {
    return { sortBy: sortField, descending: (filters.sortDirection || "desc") === "desc" };
  }
  // Keep the existing status-based default order until a specific numeric sort is selected.
  const status = filters.status;
  const direction = filters.quantitySort;
  if (!direction || direction === "default") {
    return { sortBy: ["Increase", "Decrease"].includes(status) ? "DifferenceMagnitude" : "ItemCode", descending: false };
  }
  const keys = { Decrease: "DecreaseMagnitude", PriceChanged: "PriceChangeMagnitude", AfterOnly: "AfterQuantity", BeforeOnly: "BeforeQuantity", FullyDepleted: "BeforeQuantity" };
  return { sortBy: keys[status] || "Difference", descending: direction === "desc" };
}
