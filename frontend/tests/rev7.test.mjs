import assert from 'node:assert/strict';
import {consolidatedExportScope,consolidatedScope} from '../src/modules/inventory/services/consolidatedScope.js';
import {readFileSync} from 'node:fs';
let n=0;const eq=(a,b)=>{assert.deepEqual(a,b);n++;};
for(const [branch,store] of [['',''],['3','12'],['3','12,14'],['3,4','12,14'],['','12,14']]){
  for(const type of ['1','2'])eq(consolidatedExportScope('2026',type,branch,store),consolidatedScope('2026',type,branch,store));
  for(const type of ['','1,2','2,1'])eq(consolidatedExportScope('2026',type,branch,store),{...consolidatedScope('2026','2',branch,store),combineTypes:true});
}
const read=p=>{
 const text=readFileSync(new URL(p,import.meta.url),'utf8');
 if(p.endsWith('/InventoryRecommendations.jsx')){const base=p.slice(0,p.lastIndexOf('/')+1);return [text,...['RecommendationPlan','RecommendationFindings','RecommendationTargets'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');}
 if(!p.endsWith('/ConsolidatedDashboard.jsx'))return text;
 const base=p.slice(0,p.lastIndexOf('/')+1);
 return [text,...['SelectField','TotalsCard','TypeMetricBreakdown','OutsideRingTooltip','MovementDonut','CategoryCards','ComparisonChart','ResultSection','InventoryTypeDetailsDialog','AdditionalInventoryIndicators','BranchComparisonTable'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');
};
const ui=read('../src/modules/inventory/components/Dashboard/ConsolidatedDashboard/ConsolidatedDashboard.jsx');
eq(ui.includes('await exportConsolidatedDashboard(consolidatedExportScope(year,typeSelection,branch,store),format,language)'),true);
eq(ui.includes('for(const {type,result} of results)'),false);
console.log(`Rev7 combined export scope: ${n}/${n} PASS`);
