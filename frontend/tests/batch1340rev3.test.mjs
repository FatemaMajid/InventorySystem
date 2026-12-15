import assert from 'node:assert/strict';
import {nextSelection} from '../src/components/UI/BranchMultiSelect/selection.js';
import {typedLocationRows,typedWarehouseRows,cardMetric} from '../src/modules/inventory/components/Dashboard/ConsolidatedDashboard/combinedDashboardView.js';
import {consolidatedScope} from '../src/modules/inventory/services/consolidatedScope.js';
import {reportLink,reportEntry} from '../src/modules/inventory/services/reportNavigation.js';
import {readFileSync} from 'node:fs';
let n=0; const eq=(a,b)=>{assert.deepEqual(a,b);n++;};
for(const ids of [['2','1'],['5','6','7'],['showroom','main']]){
 eq(nextSelection(ids,[],ids[0],true),{choosing:false,value:ids[0]});
 eq(nextSelection(ids,[ids[0]],ids[1],false),{choosing:false,value:ids.slice(0,2).join(',')});
 eq(nextSelection(ids,[ids[0]],ids[0],false),{choosing:false,value:''});
}
const row=(b,s,v)=>({id:s,branchId:b,storeId:s,totals:{count:v,valueDifference:v,quantityBefore:v}});
const a={sessionCount:2,sessions:[row(1,7,5),row(1,8,4)],branches:[{branchId:1,totals:{count:9,valueDifference:9}}],totals:{count:9,quantityBefore:9},categories:{increase:{count:3}}};
const b={sessionCount:1,sessions:[row(1,7,8)],branches:[{branchId:1,totals:{count:8,valueDifference:8}}],totals:{count:8,quantityBefore:8},categories:{increase:{count:1}}};
const results=[{type:'2',result:a},{type:'1',result:b}];const before=JSON.stringify(results);
const branches=typedLocationRows(results);const warehouses=typedWarehouseRows(results);
eq(branches.map(x=>x.inventoryType),['2','1']);eq(new Set(branches.map(x=>x.id)).size,2);eq(branches.map(x=>x.totals.valueDifference),[9,8]);eq(warehouses.map(x=>[x.inventoryType,x.storeId,x.totals.count]),[['2',7,5],['2',8,4],['1',7,8]]);eq(new Set(warehouses.map(x=>x.id)).size,3);eq(warehouses.filter(x=>x.branchId===1&&x.inventoryType==='2').length,2);eq(warehouses.filter(x=>x.branchId===1&&x.inventoryType==='1').length,1);eq(typedLocationRows([{type:'1',result:null}]),[]);eq(JSON.stringify(results),before);
eq(cardMetric(a,{id:'increase'}),3);eq(cardMetric(b,{id:'total'}),8);eq(cardMetric(a,{id:'quantity-before'}),9);eq(cardMetric({}, {id:'increase'}),null);
for(const type of ['1','2']){const u=reportLink({key:'fullyDepleted'},{mode:'combined',...consolidatedScope('2026',type,'1,2','12,14')});const q=reportEntry(new URL(u,'https://test.invalid').search);eq([q.type,q.branch,q.store,q.status],[type,'1,2','12,14','FullyDepleted']);}
const read=p=>{
 const text=readFileSync(new URL(p,import.meta.url),'utf8');
 if(p.endsWith('/InventoryRecommendations.jsx')){const base=p.slice(0,p.lastIndexOf('/')+1);return [text,...['RecommendationPlan','RecommendationFindings','RecommendationTargets'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');}
 if(!p.endsWith('/ConsolidatedDashboard.jsx'))return text;
 const base=p.slice(0,p.lastIndexOf('/')+1);
 return [text,...['SelectField','TotalsCard','TypeMetricBreakdown','OutsideRingTooltip','MovementDonut','CategoryCards','ComparisonChart','ResultSection','InventoryTypeDetailsDialog','AdditionalInventoryIndicators','BranchComparisonTable'].map(name=>readFileSync(new URL(`${base}../${name}/${name}.jsx`,import.meta.url),'utf8'))].join('\n');
};const ui=read('../src/modules/inventory/components/Dashboard/ConsolidatedDashboard/ConsolidatedDashboard.jsx');eq(ui.includes('groupedLocationRows(result,results,!!single)'),true);eq(ui.includes('rows={chartRows} name={locationName}'),true);eq(ui.includes('typeCell(s)'),true);eq(ui.includes('setDetailCard(card)'),true);eq(ui.includes('openReport(detailCard,type)'),true);eq(ui.includes('combinedHeading'),false);eq((ui.match(/<InventoryRecommendations\b/g)||[]).length,1);eq(read('../src/components/UI/BranchMultiSelect/BranchMultiSelect.jsx').includes('!choosing&&!isAll&&selected.includes(v)'),true);
console.log(`Rev3 type-aware dashboard and filters: ${n}/${n} assertions PASS`);
