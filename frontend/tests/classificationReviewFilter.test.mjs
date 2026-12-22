import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const read = path => readFileSync(new URL(path, import.meta.url), "utf8");
const inventory = "../src/modules/inventory/";
const queries = "../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/";

test("Review toggle is independent and resets with the other filters", () => {
  for (const file of [
    "components/ComparisonResults/ComparisonFilters/ComparisonFilters.jsx",
    "components/Dashboard/ComparisonResults/Filters.jsx",
    "components/AttentionItems/AttentionFilters/AttentionFilters.jsx",
  ]) {
    const source = read(inventory + file);
    assert.match(source, /<ClassificationReviewToggle/);
    assert.match(source, /value=\{filters.reviewOnly\}/);
    assert.match(source, /"reviewOnly", value/);
  }
  for (const file of [
    "screens/ComparisonResults/ComparisonResults.jsx",
    "components/Dashboard/ComparisonResults/ComparisonResults.jsx",
    "screens/Reports/Reports.jsx",
  ]) {
    const source = read(inventory + file);
    assert.match(source, /reviewOnly: false/);
    assert.match(source, /reviewOnly:\s*filters.reviewOnly/);
  }
  const attention = read(inventory + "screens/AttentionItems/AttentionItems.jsx");
  assert.match(attention, /setReviewOnly\(false\)/);
  assert.match(attention, /reviewOnly: currentFilters.reviewOnly/);
});

test("Review control is a compact accessible toggle, not a dropdown", () => {
  const toggle = read(inventory + "components/ClassificationReviewToggle/ClassificationReviewToggle.jsx");
  assert.match(toggle, /aria-pressed=\{value\}/);
  assert.match(toggle, /onChange\?\.\(!value\)/);
  assert.doesNotMatch(toggle, /<select/);
  const css = read(inventory + "components/ClassificationReviewToggle/ClassificationReviewToggle.module.css");
  assert.match(css, /aria-pressed="true"/);
});

test("Review-only requests apply to item tables and filtered exports", () => {
  for (const file of ["dashboardService.js", "attentionService.js", "reportService.js"]) {
    assert.match(read(inventory + "services/" + file), /params.set\("reviewOnly", "true"\)/);
  }
  const helper = read(queries + "ClassificationReviewFilter.cs");
  assert.match(helper, /MerchandiseClassificationReview.GetReason\(/);
  assert.match(helper, /EF.Constant\(ids\).Contains\(detail.ItemId\)/);
  assert.match(helper, /if \(!reviewOnly\)\s*return query;/);
  for (const folder of ["GetInventoryComparison", "GetAttentionItems", "GetInventoryComparisonExport"]) {
    const handler = read(queries + folder + "/" + folder + "QueryHandler.cs");
    assert.match(handler, /ClassificationReviewFilter.ApplyAsync\(/);
    assert.ok(handler.indexOf("ClassificationReviewFilter.ApplyAsync") < handler.indexOf(".CountAsync(") || folder === "GetInventoryComparisonExport");
  }
});

test("Filtered exports retain review selection in metadata and filenames", () => {
  const root = "../../src/InventorySystem.Infrastructure/Reports/Inventory/";
  const individual = read(root + "ComparisonExportService.cs");
  const consolidated = read(root + "DashboardExportService.cs");
  assert.match(individual, /reviewOnly\) parts.Add\(ClassificationReviewFilter.Label/);
  assert.match(individual, /language,merchandiseType,reviewOnly,catalogSelection\);/);
  assert.match(consolidated, /filters.ReviewOnly\) parts.Add\(ClassificationReviewFilter.Label/);
  assert.match(consolidated, /query.ReviewOnly\) fields.Add/);
});
