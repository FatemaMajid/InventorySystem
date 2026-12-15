import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL(p,import.meta.url),'utf8');
const report=read('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardExecutiveReport.cs');
const chart=read('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardExecutiveVarianceChart.cs');
const table=report.slice(report.indexOf('void Cell(string text,bool heading='),report.indexOf('c.Item().Height(29).ScaleToFit().Text(L("مؤشرات تستدعي التدقيق"'));
let n=0;const check=(v)=>{assert.ok(v);n++;};
check(report.includes('Width(555).Height(48).Image(Logo(true))'));
check(report.includes('ConstantItem(645).Height(37)'));
check(report.includes('+year).FontSize(29).Bold().FontColor(Colors.Black)'));
check(report.includes('Width(160).Height(160).Layers'));
check(report.includes('Text(N(count)).FontSize(32).Bold()'));
check(report.includes('Text(L("إجمالي الأصناف","Total items")).FontSize(16).Bold()'));
check(chart.includes('width=availableWidth,height=320,labelWidth=width*.36f'));
check(chart.includes('nameWidth=labelWidth*.29f'));
check(chart.includes('nameFont=source.Length<=8?12f:10f'));
check(table.includes('var fill=heading?InventoryPdfLayout.SectionColor:total?"#E4EBDD":Colors.White;'));
check(table.includes('if(netColumn && !heading && !total && NetComparisonHighlight(netValue) is string highlight)span.BackgroundColor(highlight)'));
check(!table.includes('#FFD2D2')&&!table.includes('#C7EAD1')&&table.includes('netValue'));
check(report.includes('Cell(Signed(net),highlight:InventoryPdfLayout.HighlightOrange)'));
check(table.match(/ComparisonAmount\(key,v\)/g)?.length===2);
check(table.includes('FontSize(heading?13:total&&netColumn?19:15).Bold().FontColor(Colors.Black)'));
check(read('../index.html').includes('Batch13.41 Rev3'));
check(read('../src/localization/ar.js').includes('1.41.3')&&read('../src/localization/en.js').includes('1.41.3'));
// Geometry checks mirror the fixed chart constants: labels fit the canvas and remain outside the ring.
for(let count=1;count<=14;count++){
 const scale=.70,w=(841.89-36-6*scale)/scale*2.25/3.5-22,h=320,band=w*.36,route=Math.min(98,w*.135);
 const pitch=Math.min(38,278/count),height=Math.max(4,Math.min(35,pitch-1.2));
 check(w/2-band>route);
 check((count-1)/2*pitch+height/2<h/2);
 check(height<pitch);
}
console.log(`Rev10 executive layout source and geometry checks: ${n}/${n} PASS`);
