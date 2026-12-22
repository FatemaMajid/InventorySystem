import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const read = path => readFileSync(new URL(path, import.meta.url), "utf8");
const servicePath = "../src/modules/inventory/services/";
const reportsPath = "../../src/InventorySystem.Infrastructure/Reports/Inventory/";

test("Filtered summary sends the same comparison filters for individual and consolidated PDF", async () => {
  // Resolve Vite-only imports for this Node test; the actual request code remains unchanged.
  const source = read(servicePath + "reportService.js")
    .replace('"./comparisonSort"', JSON.stringify(new URL(servicePath + "comparisonSort.js", import.meta.url).href))
    .replace('"./reportFileName.js"', JSON.stringify(new URL(servicePath + "reportFileName.js", import.meta.url).href))
    .replace('"../../../services/api/apiConfig"', '"data:text/javascript,export default \'\'"');
  const { exportReport } = await import("data:text/javascript;base64," + Buffer.from(source).toString("base64"));

  const storageDescriptor = Object.getOwnPropertyDescriptor(globalThis, "localStorage");
  const originalFetch = globalThis.fetch;
  const requests = [];
  Object.defineProperty(globalThis, "localStorage", {
    configurable: true,
    value: { getItem: () => null },
  });
  globalThis.fetch = async url => {
    requests.push(new URL(url, "https://example.test"));
    return { ok: false, status: 400, json: async () => ({ message: "test response" }) };
  };

  try {
    const filters = { search: "231", status: "Decrease", unit: "WithoutUnit", merchandiseType: "Summer", reviewOnly: true, quantitySort: "desc" };
    for (const scope of [null, { year: "2026", inventoryType: "2", branchIds: "1,2" }]) {
      for (const format of ["pdf", "filtered-summary"]) {
        await assert.rejects(exportReport(12, format, "en", filters, scope), /test response/);
      }
      const [full, summary] = requests.splice(0);
      assert.equal(summary.pathname, full.pathname);
      assert.match(summary.pathname, /\/comparison(?:\/consolidated)?\/export\/pdf$/);
      assert.equal(summary.searchParams.get("summaryOnly"), "true");
      summary.searchParams.delete("summaryOnly");
      assert.deepEqual([...summary.searchParams], [...full.searchParams]);
      assert.equal(summary.searchParams.get("merchandiseType"), "Summer");
      assert.equal(summary.searchParams.get("status"), "Decrease");
      assert.equal(summary.searchParams.get("reviewOnly"), "true");
      assert.equal(summary.searchParams.get("withoutUnit"), "true");
      assert.equal(summary.searchParams.get("itemCode"), "231");
    }
    await assert.rejects(exportReport(12, "executive", "en", filters), /test response/);
    assert.match(requests[0].pathname, /\/comparison\/export\/executive$/);
    assert.equal(requests[0].searchParams.has("summaryOnly"), false);
  } finally {
    globalThis.fetch = originalFetch;
    if (storageDescriptor)
      Object.defineProperty(globalThis, "localStorage", storageDescriptor);
    else
      delete globalThis.localStorage;
  }
});

test("Individual comparison renders filtered totals before the page break and detail table", () => {
  const source = read(reportsPath + "ComparisonExportService.cs");
  const pdf = source.slice(source.indexOf("public async Task<byte[]> ExportPdfAsync"));
  assert.match(pdf, /GetData\([\s\S]*merchandiseType,reviewOnly,catalogSelection\);/);
  assert.match(pdf, /FilteredComparisonPdf\.Totals\(content, ar, BuildPdfMetrics\(data, language\)\);\s*if \(!summaryOnly && data.Count > 0\)\s*\{\s*content.Item\(\).PageBreak\(\);\s*RenderPdfRows/);
});

test("Consolidated and paired comparisons reuse filtered totals and omit item rows in the summary", () => {
  const source = read(reportsPath + "DashboardExportService.cs");
  const pair = source.slice(source.indexOf("internal static byte[] RenderPairComparison"), source.indexOf("public async Task<byte[]> ExportConsolidatedComparisonAsync"));
  const consolidated = source.slice(source.indexOf("public async Task<byte[]> ExportConsolidatedComparisonAsync"), source.indexOf("public async Task<byte[]> ExportConsolidatedAsync"));
  for (const code of [pair, consolidated]) {
    assert.ok(code.includes("result.FilteredTotals"));
    assert.ok(code.indexOf("FilteredComparisonPdf.Totals") < code.indexOf("if (!summaryOnly &&"));
    assert.match(code, /if \(!summaryOnly && (?:pairs.Count|rows.Length) > 0\)[\s\S]*?PdfData\(/);
  }
  assert.match(source, /bool newPage=true/);
  assert.match(source, /if\(newPage\) c.Item\(\).PageBreak\(\);/);
});
