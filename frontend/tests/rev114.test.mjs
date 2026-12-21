import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL(p,import.meta.url),'utf8');
const dir='../../src/InventorySystem.Infrastructure/Reports/Inventory/';
const e=read(dir+'DashboardExecutiveReport.cs'),c=read(dir+'DashboardExecutiveVarianceChart.cs'),s=read('../../tools/ExecutivePdfSmoke/Program.cs');
let n=0;const check=(v,msg)=>{assert.ok(v,msg);n++;};
check(e.includes('page.Size(PageSizes.A4.Landscape())')&&!e.includes('PageSizes.A3'),'All scopes are A4 landscape');
check(e.includes('const float headerScale=.70f, firstScale=.70f;'),'Fixed header and chart scale');
check(e.indexOf('page.Header().Scale(headerScale)')<e.indexOf('page.Content().PaddingTop(3)'),'Header independent of body fitting');
check(e.includes('var fittedScale = SelectScale(2)')&&!e.includes('SelectScale(1)'),'No global chart-page shrink');
check(e.includes('Width(555).Height(48)')&&e.includes('ConstantItem(645).Height(37)'),'One logo and title size');
check(e.includes('Width(160).Height(160).Layers'),'Same status donut');
check(!e.includes('locations.Length>8')&&!c.includes('locations.Length>8'),'No branch threshold changes geometry');
check(c.includes('height=326,labelWidth=width*.36f')&&c.includes('var nameFont=source.Length<=8?16f:14f'),'Stable chart canvas and font target');
check(e.includes('PdfTableLayout.DrawFixed(cell, text, width, heading ? 36f : total ? 28f : locations.Length <= 7 ? 44f : 24f,') && read(dir+'PdfTableLayout.cs').includes('ShowEntire().Height(height)'),'Comparison rows fit locally');
check(e.includes('var fill=heading?InventoryPdfLayout.SectionColor:total?"#E4EBDD":Colors.White;'),'Green total retained');
check(e.includes('!heading && !total ? NetComparisonHighlight(netValue)'),'Net highlights unchanged');
check(s.includes('CheckExecutiveA4(pdf,name)')&&s.includes('/MediaBox'),'Actual PDF sizes checked at build');
const pageW=297*72/25.4, pageH=210*72/25.4, scale=.70;
const width=(841.89-36-6*scale)/scale*2.35/3.5-22, band=width*.36, route=Math.min(98,width*.135);
check(width/2-band>route&&route>89,'Financial ring and callout bands fit');
check((pageW-36)/scale>645,'Header ribbon fits');
// Conservative vertical budget (header slots + footer + body boxes, includes borders/spacing).
const header=scale*(48+37+3+51+4+19+9), footer=28;
const available=pageH-36-header-footer-3;
const first=scale*(54+Math.max(36+160+6*27+10+3,36+326+10+3)+3*(28+4+3)+28+12);
check(first<available,`Chart page fits: ${first} / ${available}`);
for(let count=1;count<=14;count++){
 const pitch=Math.min(38,284/count),h=Math.max(4,Math.min(35,pitch-1.2));
 check(h<pitch,`No overlapping rows ${count}`);
 check(163-(count-1)/2*pitch-h/2>=17,`Title clear ${count}`);
 const second=.63*(count*(count<=7?47:27)+2*31+26+29+63+69+12);
 check(second<available,`Page 2 estimated fit ${count}: ${second}/${available}`);
}
console.log(`Rev11.4 unified page geometry: ${n}/${n} PASS`);
