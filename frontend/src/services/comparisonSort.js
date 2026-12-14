export function comparisonSort(filters) {
  const status = filters.status;
  const direction = filters.quantitySort;
  if (!direction || direction === "default") {
    return { sortBy: ["Increase", "Decrease"].includes(status) ? "DifferenceMagnitude" : "ItemCode", descending: false };
  }
  const keys = { Decrease: "DecreaseMagnitude", PriceChanged: "PriceChangeMagnitude", AfterOnly: "AfterQuantity", BeforeOnly: "BeforeQuantity", FullyDepleted: "BeforeQuantity" };
  return { sortBy: keys[status] || "Difference", descending: direction === "desc" };
}
