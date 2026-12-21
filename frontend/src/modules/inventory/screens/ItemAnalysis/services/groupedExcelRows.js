import { byItem, itemInfo, itemSummary } from "../model/itemGroups.js";
import { detailRow } from "../model/presentation.js";

const distinct = values => [...new Set(values.map(value => String(value ?? "").trim()).filter(Boolean))];
const list = values => distinct(values).join(" / ") || "—";

// Keep each inventory snapshot independent when both annual and semiannual are selected.
// The output still has exactly the same columns and values types used by the standard Excel template.
export function groupedExcelRows(rows, text) {
  const byType = new Map();
  for (const row of rows) {
    const type = String(row.inventoryType ?? "");
    if (!byType.has(type)) byType.set(type, []);
    byType.get(type).push(row);
  }
  const output = [];
  for (const recordsOfType of byType.values()) {
    for (const { records } of byItem(recordsOfType)) {
      const first = records[0];
      const totals = itemSummary(records);
      const info = itemInfo(records);
      const values = detailRow(first, text);
      // Explicit mapping to the existing detailHeaders columns. All original
      // information stays visible, while one code is shown only once per type.
      values[1] = list(records.map(row => row.name));
      values[2] = list(records.map(row => row.alias));
      values[3] = list(records.map(row => row.location));
      values[4] = info.expected;
      values[5] = info.category;
      values[6] = totals.unit ?? "—";
      values[7] = totals.before ?? "—";
      values[8] = totals.remaining ?? "—";
      values[9] = totals.delta ?? "—";
      values[10] = totals.amount ?? "—";
      values[11] = totals.value ?? "—";
      const notes = distinct(records.flatMap(row => row.notes?.length ? row.notes : [row.reason]));
      values[12] = notes.join(" • ") || "—";
      output.push(values);
    }
  }
  return output;
}
