import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
const read = path => readFileSync(new URL(`../src/${path}`, import.meta.url), "utf8");
const item = "modules/inventory/screens/ItemAnalysis/";
test("Existing shared BranchMultiSelect is reused in all catalog/location filters", () => {
  const src = read(item + "components/Filters.jsx");
  assert.match(src, /components\/UI\/BranchMultiSelect\/BranchMultiSelect/);
  assert.match(src, /<BranchMultiSelect/);
  assert.doesNotMatch(src, /import Picker/);
});
test("The exact numbered comparison Pagination is reused", () => {
  const src = read(item + "components/Pager.jsx");
  assert.match(src, /components\/Dashboard\/ComparisonResults\/Pagination/);
  assert.match(src, /pageSizeOptions=\{\[10, 20, 50, 100\]\}/);
});
test("Both catalog and item tables reuse the original comparison table styles", () => {
  for(const name of ["Results.jsx", "Guide.jsx"]) {
    const src = read(item + "components/" + name);
    assert.match(src, /ComparisonResults\/ComparisonTable\/ComparisonTable\.module\.css/);
  }
});
test("PDF no longer uses browser print and uses authenticated backend PDF", () => {
  const src = read(item + "services/reports.js");
  assert.doesNotMatch(src, /window\.open\(|window\.print\(/);
  assert.match(src, /api\/ItemAnalysis\/export\/pdf/);
  assert.match(read(item + "components/Workspace.jsx"), /<PdfExportMenu/);
});
test("Shared selector defaults are backward compatible", () => {
  const src = read("components/UI/BranchMultiSelect/BranchMultiSelect.jsx");
  assert.match(src, /searchable=false/);
  assert.match(src, /nextSelection/);
});
