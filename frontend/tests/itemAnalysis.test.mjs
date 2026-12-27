import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import {
  prepare,
  options,
  filterLines,
  emptyFilters,
  change,
  groupRows,
  totals,
  statusMatches,
} from "../src/modules/inventory/screens/ItemAnalysis/model/analysis.js";
import { createReport } from "../src/modules/inventory/screens/ItemAnalysis/services/reports.js";
import { workbook } from "../src/modules/inventory/screens/ItemAnalysis/services/workbook.js";
import { labels } from "../src/modules/inventory/screens/ItemAnalysis/model/presentation.js";

const seed = JSON.parse(
  readFileSync(
    new URL("../../database/ItemAnalysis/guide.json", import.meta.url),
  ),
);
const ar = (x) => x;
const data = {
  guide: { ...seed, entries: seed.items },
  branches: [
    { id: 1, code: "1", arabic: "A" },
    { id: 2, code: "2", arabic: "B" },
  ],
  stores: [
    { id: 1, code: "1", parent: "1", arabic: "X" },
    { id: 2, code: "2", parent: "2", arabic: "Y" },
  ],
  sessions: [
    { id: 1, store: 1 },
    { id: 2, store: 2 },
  ],
  items: [1, 2].map((n) => ({
    main: "1",
    sub: "112",
    item: {
      session: n,
      code: "112001",
      name: "بلوز بناتي",
      alias: "ABC",
      unit: "قطعة",
      category: n === 1 ? "بناتي.كوانزو.صيفي.الصين" : "بناتي شتوي",
      before: 10,
      remaining: n,
      beforeValue: 20.15,
      remainingValue: 2.15,
    },
  })),
};
const model = prepare(data, ar);
test("all main, secondary and branch catalog options come from the guide", () => {
  assert.equal(model.main.length, 10);
  assert.equal(model.sub.length, 129);
  const groups = options(model, { ...emptyFilters, main: ["999"] }).sub;
  assert.equal(groups.length, 20);
  assert.equal(groups.find((s) => s.id === "99916").name, "الموصل");
  assert.equal(seed.items.length, 3315);
});
test("independent subcategory, location and Arabic number searches", () => {
  const f = { ...emptyFilters, sub: ["112"], q: "١١٢" };
  assert.equal(filterLines(model.lines, f).length, 2);
  assert.equal(
    filterLines(model.lines, { ...f, q: "abc", branch: [1] }).length,
    1,
  );
  assert.deepEqual(change(model, f, "main", ["2"]).sub, []);
  assert.deepEqual(
    change(model, { ...f, store: [2] }, "branch", [1]).store,
    [],
  );
});
test("category discrepancy preserves winter count, quantity and value", () => {
  assert.equal(model.lines[0].state, "review");
  assert.equal(model.lines[1].state, "match");
  assert.equal(model.lines.filter((r) => statusMatches(r, "issues")).length, 1);
  const x = totals(model.lines);
  assert.deepEqual(
    [x.count, x.before, x.remaining, x.value, x.balance],
    [1, 20, 3, 4.3, -36],
  );
  assert.equal(
    totals([...model.lines, { ...model.lines[0], unit: "箱" }]).before,
    null,
  );
  assert.equal(
    totals([{ ...model.lines[0], remainingValue: null }]).value,
    null,
  );
});
test("no session and counted zero are distinct", () => {
  const subset = prepare(
    {
      ...data,
      sessions: data.sessions.slice(0, 1),
      items: [
        { ...data.items[0], item: { ...data.items[0].item, remaining: 0 } },
      ],
    },
    ar,
  );
  const rows = groupRows(subset, subset.lines, emptyFilters, "branches");
  assert.equal(rows[0].stats.remaining, 0);
  assert.equal(rows[1].missing, true);
});
test("all filtered detail rows exported beyond the first page", async () => {
  const rows = Array.from({ length: 42 }, () => model.lines[0]);
  const matrix = createReport({
    mode: "details",
    rows,
    t: ar,
    text: labels(ar),
    title: "test",
    subtitle: "scope",
  });

  // Export groups identical item codes per inventory type without losing quantities.
  assert.equal(matrix.length, 4);
  assert.equal(matrix[3].length, matrix[2].length);
  assert.equal(matrix[3][8], 42 * model.lines[0].before);
  assert.equal(matrix[3][9], 42 * model.lines[0].remaining);
  assert.equal(matrix[3][11], 42 * model.lines[0].beforeValue);
  assert.equal(matrix[3][12], 42 * model.lines[0].remainingValue);
  assert.equal(await workbook(matrix, true).slice(0, 2).text(), "PK");
});

test("missing location stays in totals and requires separate review", () => {
  const sample = {
    ...data,
    items: [{ ...data.items[1], locationStatus: "MissingLocation", decision: "prior" }],
  };
  const [line] = prepare(sample, ar).lines;
  assert.equal(line.state, "review");
  assert.match(line.reason, /موقع الجرد/);
  assert.equal(totals([line]).before, 10);
  assert.equal(totals([line]).remaining, 2);
});
