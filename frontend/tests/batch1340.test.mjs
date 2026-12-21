import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>{
 const text=readFileSync(new URL(p,import.meta.url),'utf8');
 if(p.endsWith('/InventoryRecommendations.jsx')){const base=p.slice(0,p.lastIndexOf('/')+1);return [text,...['RecommendationPlan','RecommendationFindings','RecommendationTargets'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');}
 if(!p.endsWith('/ConsolidatedDashboard.jsx'))return text;
 const base=p.slice(0,p.lastIndexOf('/')+1);
 return [text,...['SelectField','TotalsCard','TypeMetricBreakdown','OutsideRingTooltip','MovementDonut','CategoryCards','ComparisonChart','ResultSection','InventoryTypeDetailsDialog','AdditionalInventoryIndicators','BranchComparisonTable'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');
};
const base='../../src/InventorySystem.Application/Features/Inventory/InventorySessions/Queries/';
const model=read(base+'GetConsolidatedDashboard/InventoryAnalysisReport.cs'), handler=read(base+'GetConsolidatedDashboard/GetConsolidatedDashboardQuery.cs'), single=read(base+'GetInventoryDashboard/GetInventoryDashboardQueryHandler.cs');
const pdf=read('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardRecommendationsReport.cs'),ui=read('../src/modules/inventory/components/Dashboard/InventoryRecommendations/InventoryRecommendations.jsx'),dashboard=read('../src/modules/inventory/components/Dashboard/ConsolidatedDashboard/ConsolidatedDashboard.jsx');
let n=0;const check=(x,msg)=>{assert.ok(x,msg);n++;};
for(const key of ['summary','status','branches','warehouses','indicators','improvements','plan','targets'])check(model.includes(`Add("${key}"`),key);
check(model.includes('grossRate>=25m')&&model.includes('grossRate>=10m'),'Proposed priority rules');
check(model.includes('d>0?100m*n.Value/d.Value:null'),'Nonpositive base unavailable');
check(model.includes('potential')||model.includes('Potential causes'),'Hypotheses only');
check(handler.includes('InventoryAnalysisReport.BuildBoth(json)'),'Consolidated shared report');
check(single.includes('InventoryAnalysisReport.BuildBoth('),'Single shared report');
check(pdf.includes('d.Analysis')&&pdf.includes('a.Deserialize<AnalysisDocuments>'),'PDF shared report');
check(ui.includes('result?.analysis')&&!ui.includes('financialInsight('),'UI shared report only');
check(dashboard.includes('getConsolidatedDashboard(consolidatedExportScope(year,typeSelection,branch,store))'),'Combined analysis scope same as export');
check(dashboard.includes('<InventoryRecommendations result={result}/>')&&dashboard.includes('displayedResult(results,combinedAnalysis,selectedTypes)'),'Avoid repeated analysis for both types');
check(handler.includes('Take(3)')&&handler.includes('x.ItemCode'),'Real sample records');
check(model.includes('≥ 80%')&&model.includes('≥ 90%')&&model.includes('< 5%'),'Initial and later goals');
const table=pdf.slice(pdf.indexOf('void Table('),pdf.indexOf('QuestPDF.Settings.License'));
check(table.includes('table.Header(')&&!table.includes('.ShowEntire()')&&table.includes('PdfTableLayout.Draw('),'Paginated tables with repeated headers and indivisible rows');
console.log(`Batch13.40 shared model and interface: ${n}/${n} source checks PASS`);
