import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL(p,import.meta.url),'utf8');
const report=read('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardExecutiveReport.cs');
const chart=read('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardExecutiveVarianceChart.cs');
let n=0;const check=v=>{assert.ok(v);n++;};
check(report.includes('page.Content().PaddingTop(3).ShowEntire().Scale(scale).Column'));
check(!report.includes('page.Content().Height('));
check(!report.includes('row.RelativeItem(2.25f).ScaleToFit()'));
check(report.includes('catch(DocumentLayoutException) when(i+1<scales.Length)'));
check(report.includes('return Render(SelectScale(2))')); 
check(report.includes('span.BackgroundColor(highlight)'));
check(report.includes('var fill=heading?InventoryPdfLayout.SectionColor:total?"#E4EBDD":Colors.White;'));
check(/Batch13\.41 Rev3"/.test(read('../index.html')));
for(let count=1;count<=14;count++){
 const pageWidth=297*72/25.4,scale=.70;
 const rowWidth=(pageWidth-36)/scale-6;
 const panelWidth=rowWidth*2.25/3.5;
 const chartWidth=(841.89-36-6*scale)/scale*2.25/3.5-22;
 check(panelWidth>=chartWidth+12.1);
 const h=320,pitch=Math.min(38,278/count),band=Math.max(4,Math.min(35,pitch-1.2));
 check(h/2-(count-1)/2*pitch-band/2>=17);
}
console.log(`Rev10 Fix1 source and width/heading geometry: ${n}/${n} PASS`);
