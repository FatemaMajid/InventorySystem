import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { reportFileName } from "../src/modules/inventory/services/reportFileName.js";
test("Arabic UTF-8 filename takes precedence",()=>{
 const name="تقرير_الجرد_التجميعي_2026_فرع_الجمعية_تصدير_15-12-2026.pdf";
 assert.equal(reportFileName(`attachment; filename="fallback.pdf"; filename*=UTF-8''${encodeURIComponent(name)}`,"pdf"),name);
});
test("English and extension",()=>assert.equal(reportFileName('attachment; filename="Inventory Dashboard.xlsx"',"xlsx"),"Inventory Dashboard.xlsx"));
test("malformed encoded header falls back",()=>assert.equal(reportFileName("attachment; filename=Report.pdf; filename*=UTF-8''%XX"),"Report.pdf"));
test("missing header does not silently use generic name",()=>assert.throws(()=>reportFileName("","pdf")));
test("long names keep trailing date and extension",()=>{const name="Report_"+"فرع_".repeat(100)+"15-12-2026.pdf";const result=reportFileName("attachment; filename*=UTF-8''"+encodeURIComponent(name),"pdf");assert.ok(result.length<=220);assert.ok(result.endsWith("15-12-2026.pdf"));});
test("CORS exposes filename header",()=>assert.match(readFileSync(new URL("../../src/InventorySystem.API/Program.cs",import.meta.url),"utf8"),/WithExposedHeaders\("Content-Disposition"\)/));
