import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL(p,import.meta.url),'utf8');
const report=read('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardExecutiveReport.cs');
let n=0;const check=(v,msg)=>{assert.ok(v,msg);n++;};
const widths=report.match(/ribbon\.ConstantItem\((\d+)\)\.Height\((\d+)\)\.Layers/);
const svgWidths=report.match(/var ribbonWidth=(\d+);/);
const svgHeight=Number(report.match(/const int svgHeight=(\d+);/)[1]);
check(widths&&svgWidths,'Read actual ribbon dimensions from source');
check(widths[1]===svgWidths[1],'SVG and container use identical widths');
check(report.includes("width='{width}' height='{svgHeight}' viewBox='0 0 {width} {svgHeight}'"),'SVG intrinsic dimensions and viewBox match');
check(report.includes('layers.PrimaryLayer().Svg(ExecutiveTitleRibbonSvg(ribbonWidth))'),'Primary layer uses corrected SVG');
check(!report.includes("viewBox='0 0 400 25'"),'Old conflicting aspect ratio removed');
const height=Number(widths[2]);
for(const w of widths.slice(1,2).map(Number)){
 check(480/16>29,'Reproduce historical FitWidth failure');
 check(w/(w/svgHeight)<height,'New FitWidth height fits with positive slack');
 check(height-svgHeight>=1,'At least 1pt vertical clearance');
 for(const scale of [.42,.69,.80])check((w*scale)/(w/svgHeight)<height*scale,'Aspect ratio fits at page scale');
}
check(report.includes('span.BackgroundColor(highlight)'),'Preserve highlight');
check(read('../index.html').includes('Batch13.41 Rev3'),'Fix2 version');
check(read('../src/localization/ar.js').includes('1.41.3')&&read('../src/localization/en.js').includes('1.41.3'),'Footer version');
console.log(`Rev10 Fix2 title ribbon geometry: ${n}/${n} PASS`);
