import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import {
  prepare, options, filterLines, emptyFilters, change, totals, statusMatches,
} from "../src/modules/inventory/screens/ItemAnalysis/model/analysis.js";
import { labels } from "../src/modules/inventory/screens/ItemAnalysis/model/presentation.js";
import { createReport } from "../src/modules/inventory/screens/ItemAnalysis/services/reports.js";

const ar = (a) => a;
const en = (_, b) => b;
const guide = {
  main: [
    { code: "1", name: "الملابس الشتوية" },
    { code: "2", name: "الملابس الصيفية" },
    { code: "999", name: "أصناف الفروع" },
  ],
  sub: [
    { code: "112", mainCode: "1", name: "بناتي شتوي" },
    { code: "212", mainCode: "2", name: "بناتي صيفي" },
    { code: "99901", mainCode: "999", name: "الغزالية" },
  ],
  entries: [
    { code: "112001", subCode: "112", name: "قميص", alias: "A", unit: "قطعة" },
    { code: "112009", subCode: "112", name: "فستان", unit: null },
    { code: "1120091", subCode: "112", name: "فستان آخر", unit: "قطعة" },
    { code: "9990192", subCode: "99901", name: "أصناف الغزالية الملابس", unit: null },
    { code: "99901920003", subCode: "99901", name: "فستان", unit: "قطعة" },
  ],
};
const make = (id, overrides = {}, link = {}) => ({
  main: "1", sub: "112", locationStatus: "Linked", ...link,
  item: {
    detailId: id, session: 1, code: "112001", name: "قميص", alias: "A",
    category: "بناتي شتوي", unit: "قطعة", before: 4, remaining: 3,
    beforeValue: 8000, remainingValue: 6000, ...overrides,
  },
});
const data = {
  guide,
  branches: [{ id: 1, code: "1", arabic: "الغزالية", english: "Ghazaliya" }],
  stores: [{ id: 1, code: "1", parent: "1", arabic: "معرض", english: "Showroom" }],
  sessions: [{ id: 1, store: 1 }],
  items: [
    make(1),
    make(2, { category: "بناتي صيفي", name: "صيفي مختلف", alias: "X" }),
    make(3, { category: "" }),
    make(4, { category: "قسم غير معروف" }),
    make(5, { category: "شتوي" }),
    make(6, { category: "بناتي صيفي" }, { decision: "استثناء مراجع" }),
    make(7, {}, { locationStatus: "MissingLocation" }),
    make(8, { code: "1120091", name: "فستان آخر", alias: "" }),
    make(9, { code: "99901920003", name: "فستان", alias: "", category: "أصناف الغزالية الملابس" }, { main: "999", sub: "99901" }),
  ],
};
const model = prepare(data, ar);

test("three review filters partition records; existing code categories and stock are preserved", () => {
  const all = model.lines.filter((row) => statusMatches(row, "all"));
  const matching = all.filter((row) => statusMatches(row, "matched"));
  const issues = all.filter((row) => statusMatches(row, "issues"));
  assert.deepEqual(issues.map((row) => row.detailId), [2, 3, 4, 7]);
  assert.equal(matching.length + issues.length, all.length);
  assert.equal(totals(all).before, 36);
  assert.equal(totals(all).remaining, 27);
  assert.equal(totals(all).amount, 72000);
  assert.equal(totals(all).value, 54000);
  assert.equal(all[1].sub, "112");
});

test("every issue has a reason, including all simultaneous causes, in both languages", () => {
  const issues = model.lines.filter((row) => row.issue);
  assert.ok(issues.every((row) => row.notes.length > 0 && row.reason));
  assert.equal(model.lines[1].notes.length, 3);
  assert.match(model.lines[1].reason, /التصنيف لا يطابق/);
  assert.match(model.lines[1].reason, /موسم الاسم/);
  assert.match(model.lines[1].reason, /اسم الصنف لا يطابق/);
  assert.match(model.lines[2].reason, /لا يوجد تصنيف/);
  assert.match(model.lines[3].reason, /غير واضح/);
  assert.match(model.lines[5].reason, /حالة مبررة: استثناء مراجع/);
  const english = prepare(data, en);
  assert.match(english.lines[3].reason, /cannot be verified/);
});

test("detail selector follows parent sections and exact codes; only explicit nested guide headings expand", () => {
  const scope = { ...emptyFilters, main: ["1"], sub: ["112"] };
  assert.equal(options(model, scope).detail.length, 3);
  assert.equal(filterLines(model.lines, { ...scope, detail: ["112001"] }).length, 7);
  assert.equal(filterLines(model.lines, { ...scope, detail: ["112009"] }).length, 0);
  assert.equal(filterLines(model.lines, { ...emptyFilters, detail: ["9990192"] }).length, 1);
  assert.deepEqual(change(model, { ...scope, detail: ["112001"] }, "main", ["2"]).detail, []);
  assert.deepEqual(change(model, { ...scope, detail: ["112001"] }, "sub", ["212"]).detail, []);
});

test("detail exports retain every reason and use the same review labels", () => {
  const rows = model.lines.filter((row) => statusMatches(row, "issues"));
  const matrix = createReport({ mode: "details", t: ar, text: labels(ar),
    title: "test", subtitle: "scope", rows });
  // Grouped export must retain all distinct review causes, even across records.
  assert.equal(matrix.length, 4);
  const exportedReasons = matrix.slice(3).map(row => String(row.at(-1))).join(" • ");
  for (const row of rows) {
    for (const note of row.notes?.length ? row.notes : [row.reason]) {
      assert.ok(exportedReasons.includes(note), `Missing review cause: ${note}`);
    }
  }
});

test("shared pagination is used for actual detail and guide tables", () => {
  const component = (file) => readFileSync(new URL(
    "../src/modules/inventory/screens/ItemAnalysis/components/" + file, import.meta.url), "utf8");
  assert.match(component("Pager.jsx"), /components\/Dashboard\/ComparisonResults\/Pagination/);
  assert.match(component("Results.jsx"), /rows\.slice\(start, start \+ pageSize\)/);
  assert.match(component("Guide.jsx"), /rows\.slice\(page \* pageSize, \(page \+ 1\) \* pageSize\)/);
  assert.match(component("ReviewFilters.jsx"), /\["all", "matched", "issues", "accepted", "followup", "pending"\]/);
  assert.match(component("Results.jsx"), /<ReviewNote row=\{row\}/);
});

 test("review decisions preserve stock and remain visible in appropriate filters", () => {
  const decisions = ["valid", "wrong", "missing", "location", "pending", "other"];
  const reviewed = prepare({...data, items: decisions.map((kind, i) => make(i+1, {category: "بناتي صيفي"}, {decision: `[V87:${kind}] reason`}))}, ar).lines;
  assert.equal(reviewed.filter(r => statusMatches(r, "accepted")).length, 1);
  assert.equal(reviewed.filter(r => statusMatches(r, "followup")).length, 4);
  assert.equal(reviewed.filter(r => statusMatches(r, "pending")).length, 1);
  assert.equal(reviewed.filter(r => statusMatches(r, "issues")).length, 5);
  assert.equal(totals(reviewed).before, 24);
  assert.equal(totals(reviewed).remaining, 18);
});
test("same-scope refresh retains snapshot while a new scope hides old data", () => {
  const hook = readFileSync(new URL("../src/modules/inventory/screens/ItemAnalysis/hooks/useSnapshot.js", import.meta.url), "utf8");
  assert.match(hook, /snapshot: result\?\.key === key \? result : null/);
  assert.doesNotMatch(hook, /setResult\(null\)/);
  assert.match(hook, /reload: \(\) => setRevision/);
  assert.match(hook, /alive = false/);
});
