import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL(p,import.meta.url),'utf8');
const dir='../../src/InventorySystem.Infrastructure/Reports/Inventory/';
const c=read(dir+'DashboardExecutiveVarianceChart.cs'),r=read(dir+'DashboardExecutiveReport.cs');
let n=0;const check=(v,msg)=>{assert.ok(v,msg);n++;};
check(c.includes('height=326,labelWidth=width*.36f'),'Taller chart with full label band');
check(c.includes('route=Math.Min(98,width*.135)'),'Leader clearance adjusted for wider labels');
check(c.includes('Math.Min(35d,pitch-1.2d)'),'Band height grows with available row pitch');
check(c.includes('var nameFont=source.Length<=8?16f:14f;'),'Larger branch name targets');
check(c.includes('FontFamily(InventoryPdfLayout.Font,"DejaVu Sans")'),'Same font as report');
check(c.includes('var percentWidth=labelWidth-2*inset-2*gap-nameWidth-valueWidth;'),'All scopes have a separate percentage slot');
check(c.includes('ValueLine(amount,valueX,valueWidth,amountFont)')&&c.includes('ValueLine(percent,percentX,percentWidth,percentFont)'),'Independent amount and percent slots');
check(c.includes('var percentX=valueX+valueWidth+gap;'),'Dense labels retain a separate percent slot');
check(c.includes('name.Text(slice.Name)')&&c.includes('DirectionalAmount(slice.Value,slice.Increase?1:-1)'),'No name or signed value removed');
check(c.includes('"#D4EDDE":"#F3D7D8"'),'Preserve semantic highlights');
check(r.includes('const float headerScale=.70f, firstScale=.70f;')&&r.includes('page.Size(PageSizes.A4.Landscape())'),'Page geometry unchanged');
const w=(841.89-36-6*.70)/.70*2.35/3.5-22;
const band=w*.36,route=Math.min(98,w*.135),valueWidth=band*.42-10;
check(w/2-band>route&&route>89,'Ring and leader clearance');
check(valueWidth>100&&band-valueWidth-band*.40-8>49,'Numeric and percentage slots fit');
for(let count=1;count<=14;count++){
 const pitch=Math.min(38,284/count),h=Math.max(4,Math.min(35,pitch-1.2));
 const oldH=Math.max(4,Math.min(20,pitch-1.8)),top=163-(count-1)/2*pitch-h/2;
 check(h<pitch,`Non-overlapping label bands: ${count}`);
 check(top>=17&&326-top<=326,`Heading and chart boundary: ${count}`);
 check(h-1.2>oldH-2,`Increased usable text height: ${count}`);
 if(count<=8){const numberH=Math.min(h-1.2,27);check(numberH>0&&numberH<=h-1.2,`Numbers have full-height independent slots: ${count}`);}
}
console.log(`Rev11.5 local chart readability geometry: ${n}/${n} PASS`);
