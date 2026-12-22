import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const read = path => readFileSync(new URL(path, import.meta.url), "utf8");
const inventory = "../src/modules/inventory/";

test("All inventory item filter controls use the shared merchandise selector", () => {
  for (const path of [
    "ComparisonResults/ComparisonFilters/ComparisonFilters.jsx",
    "Dashboard/ComparisonResults/Filters.jsx",
    "AttentionItems/AttentionFilters/AttentionFilters.jsx",
  ]) {
    const code = read(inventory + "components/" + path);
    assert.match(code, /MerchandiseTypeSelect|CatalogMultiSelect/);
    assert.match(code, /merchandiseType|catalogSelection/);
  }
});

test("Comparison, attention and report requests include selected merchandise type", () => {
  for (const file of ["dashboardService.js", "attentionService.js", "reportService.js"]) {
    assert.match(read(inventory + "services/" + file), /params\.set\("merchandiseType",/);
  }
});

test("Merchandise filter is wired to all inventory item screens", () => {
  for (const file of [
    "screens/ComparisonResults/ComparisonResults.jsx",
    "components/Dashboard/ComparisonResults/ComparisonResults.jsx",
    "screens/Reports/Reports.jsx",
    "screens/AttentionItems/AttentionItems.jsx",
  ]) {
    assert.match(read(inventory + file), /merchandiseType/);
  }
});

test("Backend comparison and attention filter before pagination; export uses same filter", () => {
  const root = "../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/";
  for (const name of ["GetInventoryComparison", "GetAttentionItems", "GetInventoryComparisonExport"]) {
    const code = read(root + name + "/" + name + "QueryHandler.cs");
    assert.match(code, /MerchandiseTypeFilter\.Apply\(query, request\.MerchandiseType\)/);
    if (name !== "GetInventoryComparisonExport") {
      assert.ok(code.indexOf("MerchandiseTypeFilter.Apply") < code.indexOf(".Skip("));
    }
  }
});

test("Arabic and English labels include main classifications", () => {
  for (const locale of ["ar", "en"]) {
    const code = read("../src/localization/" + locale + ".js");
    for (const key of ["merchandiseType", "merchandiseWinter", "merchandiseSummer", "merchandiseOther"]) {
      assert.match(code, new RegExp(key));
    }
  }
});

test("Catalog prefix options match backend definitions and bilingual labels", () => {
  const selector = read(inventory + "components/MerchandiseTypeSelect/MerchandiseTypeSelect.jsx");
  const backend = read("../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/MerchandiseTypeFilter.cs");
  const expected = ["11", "12", "13", "21", "22", "23", "24", "3", "4", "5", "6", "62", "63", "64", "65", "66", "7", "8", "9"];
  const uiOptions = [...selector.matchAll(/\["(\d+)", "(merchandise\w+)"\]/g)];
  assert.deepEqual(uiOptions.map(match => match[1]), expected);
  for (const [, prefix, key] of uiOptions) {
    assert.ok(backend.includes(`["${prefix}"] = (`));
    for (const locale of ["ar", "en"]) {
      assert.ok(read("../src/localization/" + locale + ".js").includes(key + ":"));
    }
  }
  assert.match(backend, /PrefixGroups.ContainsKey\(type\)/);
  assert.match(backend, /MerchandiseNameFallback.Apply\(query, type\)/);
});

test("Code takes priority and only 7 has a documented name override", () => {
  const root = "../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/";
  const filter = read(root + "MerchandiseTypeFilter.cs");
  const rule = read(root + "MerchandiseNameFallback.cs");
  assert.match(filter, /MerchandiseNameFallback.Apply\(query, type\)/);
  assert.match(rule, /ItemName1/);
  assert.match(rule, /ItemName2/);
  assert.match(rule, /Expression.OrElse\(StartsWith\("706"\), Matches\(FurnishingTerms\)\)/);
  assert.match(rule, /Expression.AndAlso\(StartsWith\("7"\), matchesOfferException\)/);
  assert.match(rule, /Expression.AndAlso\(StartsWith\("7"\), Expression.Not\(matchesOfferException\)\)/);
  assert.match(rule, /Expression.AndAlso\(unassigned, hints\)/);
});

test("Classification review is informational and preserves totals", () => {
  const root = "../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/";
  const review = read(root + "MerchandiseClassificationReview.cs");
  assert.match(review, /WinterCodeSummerName/);
  assert.match(review, /SummerCodeWinterName/);
  assert.doesNotMatch(read(root + "MerchandiseTypeFilter.cs"), /MerchandiseClassificationReview/);
  for (const file of ["ComparisonResults/ComparisonTable/ComparisonTable.jsx", "Dashboard/ComparisonResults/ComparisonResults.jsx", "AttentionItems/AttentionTable/AttentionTable.jsx"]) {
    assert.match(read(inventory + "components/" + file), /MerchandiseReviewNote reason=\{item.merchandiseReviewReason\}/);
  }
  for (const file of ["ComparisonExportService.cs", "DashboardExportService.cs"]) {
    assert.match(read("../../src/InventorySystem.Infrastructure/Reports/Inventory/" + file), /MerchandiseClassificationReview.AppendToStatus/);
  }
});

test("Comparison filters have a compact responsive grid without vertical flex basis", () => {
  const css = read(inventory + "components/ComparisonResults/ComparisonFilters/ComparisonFilters.module.css");
  assert.match(css, /display: grid/);
  assert.match(css, /@media\s*\(max-width:\s*650px\)/);
  assert.match(css, /grid-template-columns:\s*repeat\(2,\s*minmax\(0,\s*1fr\)\)/);
  assert.doesNotMatch(css, /flex-basis/);
  const selector = read(inventory + "components/MerchandiseTypeSelect/MerchandiseTypeSelect.jsx");
  assert.match(selector, /merchandiseAllWinter/);
  assert.match(selector, /merchandiseAllSummer/);
});

test("Prefix 6 is hangers; catalog groups 62–66 remain separate", () => {
  const root = "../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/";
  const filter = read(root + "MerchandiseTypeFilter.cs");
  const fallback = read(root + "MerchandiseNameFallback.cs");
  assert.match(filter, /\["6"\] = \("تعلاكة", "Hangers"\)/);
  assert.match(fallback, /SeparateSixGroups = \["62", "63", "64", "65", "66"\]/);
  assert.match(fallback, /"6" => SeparateSixGroups.Aggregate/);
  assert.match(read("../src/localization/ar.js"), /merchandiseSupplies: "تعلاكة"/);
});
