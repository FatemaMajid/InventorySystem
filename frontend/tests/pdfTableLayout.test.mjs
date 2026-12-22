import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { test } from "node:test";

const root = "../../src/InventorySystem.Infrastructure/Reports/Inventory/";
const read = file => readFileSync(new URL(root + file, import.meta.url), "utf8");

test("Inventory PDF tables allocate space and preserve complete words and values", () => {
    const layout = read("PdfTableLayout.cs");
    assert.match(layout, /Regex\.Split\(\(value \?\? ""\)\.Trim\(\), @"\\s\+"\)/);
    assert.match(layout, /lines\.Add\(current\);\s*current = word;/);
    assert.match(layout, /tableWidth \* width \/ sum/);
    assert.match(layout, /cell\.ShowEntire\(\)\.Height\(height\)/);
    assert.match(layout, /lineContainer\.AlignMiddle\(\)\.ScaleToFit\(\)/);
    assert.match(layout, /ContentFromLeftToRight\(\)/);
});

test("Comparison, dashboard and recommendations use shared indivisible rows", () => {
    for (const file of ["ComparisonExportService.cs", "DashboardExportService.cs", "DashboardRecommendationsReport.cs"]) {
        const source = read(file);
        for (const method of ["Allocate", "ComposeRow", "RowHeight", "DrawHeader", "Draw"]) {
            assert.ok(source.includes("PdfTableLayout." + method + "("), file + ": " + method);
        }
    }
    assert.match(read("DashboardExecutiveReport.cs"), /PdfTableLayout\.DrawFixed\(/);
    assert.match(read("FilteredComparisonPdf.cs"), /PdfTableLayout\.DrawText\(/);
    assert.match(read("InventoryPdfLayout.cs"), /PdfTableLayout\.DrawText\(/);
});

test("Renderer stress cases use synthetic AR and EN tables with constrained page height", () => {
    const smoke = readFileSync(new URL("../../tools/ExecutivePdfSmoke/Program.cs", import.meta.url), "utf8");
    assert.match(smoke, /PdfTableLayout_Stress_/);
    assert.match(smoke, /Long table did not exercise pagination/);
    assert.match(smoke, /Atomic value was split/);
});

test("Status text is compact, and financial highlights apply to text not entire cells", () => {
    const layout = read("PdfTableLayout.cs");
    const dashboard = read("DashboardExportService.cs");
    assert.match(layout, /BodyFontSize\(string header, float fontSize\)/);
    assert.match(layout, /IsStatusColumn\(headers\[i\]\)/);
    assert.match(layout, /IsStatusColumn\(headers\[i\]\) \? weight \* 1\.35f/);
    assert.match(dashboard, /ComposeRow\(values, widths, fontSize, headers: headers\)/);
    assert.match(dashboard, /PdfTableLayout\.Draw\(cell, numericBlock, height, highlight: highlight\)/);
    const renderer = dashboard.slice(dashboard.indexOf("private static void PdfStatusTable("),
        dashboard.indexOf("private static void PdfQuantitySummary("));
    assert.doesNotMatch(renderer, /ShowEntire\(\)/);
    assert.match(dashboard, /return RenderIndividualPdf\(d, ar, names, pairs, details\)/);
    assert.match(read("ComparisonExportService.cs"), /ComposeRow\(rows\[rowIndex\], widths, fontSize, headers: headers\)/);
});

test("Executive report renders every note and permits continuation instead of omission", () => {
    const executive = read("DashboardExecutiveReport.cs");
    assert.match(executive, /ExecutiveInventoryNotes\(c, notes, ar\)/);
    assert.match(executive, /Note\(first.Item\(\), notes\[0\]\)/);
    assert.match(executive, /foreach \(var note in notes.Skip\(1\)\)/);
    assert.match(executive, /Render\(\.66f, flowNotes: true\)/);
    assert.doesNotMatch(executive, /see the full report|التفاصيل في التقرير الكامل/);
    const chart = read("DashboardExecutiveVarianceChart.cs");
    assert.match(chart, /nameWidth=labelWidth\*\.40f/);
    assert.match(chart, /nameFont=source.Length<=8\?16f:14f/);
});
