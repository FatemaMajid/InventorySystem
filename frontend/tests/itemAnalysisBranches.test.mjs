import test from "node:test";
import assert from "node:assert/strict";
import {byItem, itemInfo, itemSummary} from "../src/modules/inventory/screens/ItemAnalysis/model/itemGroups.js";

const records = [1, 2, 1, 3].map((branch, i) => ({
  branch, branchName: ["", "حي الحسين", "الشعب", "العامرية"][branch],
  detailId: i + 1, store: i + 1, code: "11104019", unit: "قطعة",
  before: [5, 18, 3, 1][i], expected: "ولادي شتوي", category: i === 3 ? "عام" : "شورجة.شتوي",
  notes: i === 0 ? [] : [i === 3 ? "سبب آخر" : "ملاحظة"],
  issue: i > 0, locationStatus: "Linked", decision: i === 1 ? "pending" : null,
}));
test("one item, four stores, only three distinct branch names", () => {
  assert.equal(byItem(records).length, 1);
  assert.deepEqual(itemInfo(records).branches, ["حي الحسين", "الشعب", "العامرية"]);
  assert.equal(itemSummary(records).before, 27);
});
test("both categories and unique notes stay on the item even when its first record has no note", () => {
  const info = itemInfo(records);
  assert.equal(info.expected, "ولادي شتوي");
  assert.equal(info.category, "شورجة.شتوي · عام");
  assert.deepEqual(info.notes, ["ملاحظة", "سبب آخر"]);
  assert.deepEqual(info.reviewable.map(x => x.detailId), [3,4]);
  assert.deepEqual(itemInfo(records.slice(0,1)).notes, []);
});
