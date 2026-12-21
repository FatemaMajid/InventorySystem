import { totals, statusMatches } from "./analysis.js";

import { itemKey } from "./itemKey.js";

export function byItem(rows) {
  const index = new Map();
  for (const row of rows) {
    const id = row.itemKey ?? itemKey(row);
    if (!index.has(id)) index.set(id, { id, records: [] });
    index.get(id).records.push(row);
  }
  return Array.from(index.values());
}

export function itemCounts(rows, states) {
  const groups = byItem(rows);
  return Object.fromEntries(states.map(state => [state, state === "all" ? groups.length :
    groups.reduce((n, group) => n + Number(group.records.some(row => statusMatches(row, state))), 0)]));
}

// Only calculate totals for expanded or visible rows.
export function itemSummary(records) {
  return {
    ...totals(records),
    branches: new Set(records.map(r => r.branch)).size,
    stores: new Set(records.map(r => r.store)).size,
    unit: records.every(r => r.unit === records[0].unit) ? records[0].unit : null,
  };
}

// Use the filtered records. Deduplicate display text, never quantities or review IDs.
export function itemInfo(records) {
  const distinct = values => [...new Set(values.map(value => value?.trim()).filter(Boolean))];
  const labels = key => distinct(records.map(row => row[key] || "—")).join(" · ");
  return {
    expected: labels("expected"),
    category: labels("category"),
    branches: distinct(records.map(row => row.branchName || "—")),
    notes: distinct(records.flatMap(row => row.notes?.length ? row.notes : [row.reason])),
    reviewable: records.filter(row => row.issue && !row.decision && row.locationStatus === "Linked"),
  };
}
