import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const read = path => readFileSync(new URL(path, import.meta.url), "utf8");
const root = "../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/";

test("Comparison, attention and export review the stored category in both languages", () => {
  for (const [dto, handler] of [
    ["GetInventoryComparison/GetInventoryComparisonResponse.cs", "GetInventoryComparison/GetInventoryComparisonQueryHandler.cs"],
    ["GetAttentionItems/GetAttentionItemsResponse.cs", "GetAttentionItems/GetAttentionItemsQueryHandler.cs"],
    ["GetInventoryComparisonExport/GetInventoryComparisonExportQueryHandler.cs", "GetInventoryComparisonExport/GetInventoryComparisonExportQueryHandler.cs"],
  ]) {
    assert.match(read(root + dto), /GetReason\([\s\S]*?ReviewCategoryArabic, ReviewCategoryEnglish\)/);
    const source = read(root + handler);
    assert.match(source, /ReviewCategoryArabic = .*CategoryNameArabic/);
    assert.match(source, /ReviewCategoryEnglish = .*CategoryNameEnglish/);
  }
});

test("Category review remains separate from filtering and has bilingual review messages", () => {
  const review = read(root + "MerchandiseClassificationReview.cs");
  const selector = read(root + "MerchandiseTypeFilter.cs");
  const component = read("../src/modules/inventory/components/MerchandiseReviewNote/MerchandiseReviewNote.jsx");
  assert.doesNotMatch(selector, /MerchandiseClassificationReview/);
  for (const [reason, label] of [
    ["WinterCodeSummerCategory", "merchandiseReviewWinterCodeCategory"],
    ["SummerCodeWinterCategory", "merchandiseReviewSummerCodeCategory"],
    ["DepartmentCodeCategoryMismatch", "merchandiseReviewCategory"],
  ]) {
    assert.match(review, new RegExp(reason + " => ar"));
    assert.ok(component.includes(reason + ": t." + label));
    for (const locale of ["ar", "en"])
      assert.ok(read("../src/localization/" + locale + ".js").includes(label + ":"));
  }
});
