import assert from 'node:assert/strict';
import {consolidatedScope,inventoryTypes} from '../src/modules/inventory/services/consolidatedScope.js';
import {reportEntry,reportLink} from '../src/modules/inventory/services/reportNavigation.js';
import {storesForBranches} from '../src/services/locationOptions.js';
import {compareTypes} from '../src/modules/inventory/components/Dashboard/TypeComparison/inventoryTypeComparisonUtils.js';
const cases=[['','','',''],['3','12','12',''],['3','12,14','','12,14'],['3,4','12,14','','12,14'],['','12','','12'],['','12,14','','12,14']];
let count=0;function eq(a,b){assert.deepEqual(a,b);count++;}
for(const [branch,store,storeId,storeIds] of cases){const s=consolidatedScope('2026','2',branch,store);eq([s.storeId,s.storeIds],[storeId,storeIds]);const entry=reportEntry(new URL(reportLink({key:'increase'},{mode:'combined',...s}),'https://test.invalid').search);eq([entry.branch,entry.store,entry.type],[branch,store,'2']);}
assert.throws(()=>consolidatedScope('2026','2','','showroom'));assert.throws(()=>consolidatedScope('2026','2','','0'));assert.equal(reportEntry('?mode=combined&storeType=showroom').invalidWarehouseScope,true);assert.equal(reportEntry('?mode=combined&storeIds=0').invalidWarehouseScope,true);assert.equal(reportEntry('?mode=combined&storeId=12&storeIds=13').invalidWarehouseScope,true);assert.equal(reportEntry('?mode=combined&storeIds=12,13').invalidWarehouseScope,false);
eq(inventoryTypes(''),['2','1']);eq(inventoryTypes('1'),['1']);eq(inventoryTypes('2,1'),['2','1']);eq(inventoryTypes('2,2,1'),['2','1']);
const branches=[{id:1,branchCode:'1',isActive:true},{id:2,branchCode:'2',isActive:true},{id:3,branchCode:'3',isActive:false},{id:4,branchCode:'0',isActive:true}],stores=[{id:11,branchId:1,storeCode:'1'},{id:12,branchCode:'1',storeCode:'2'},{id:21,branchId:2,storeCode:'1'},{id:31,branchId:3,storeCode:'1'},{id:99,branchId:1,storeCode:'0'}];
eq(storesForBranches(stores,branches,'1').map(x=>x.id),[11,12]);eq(storesForBranches(stores,branches,'1,2').map(x=>x.id),[11,12,21]);eq(storesForBranches(stores,branches,'').map(x=>x.id),[11,12,21]);
const row=(branchId,storeId,count,match,before,up,down)=>({branchId,storeId,totals:{count,matchedItemCount:match,valueBefore:before,valueIncrease:up,valueDecrease:down}});
const a={sessions:[row(1,11,100,80,1000,50,50),row(2,21,400,100,5000,100,100)]},b={sessions:[row(1,11,100,60,1000,100,100),row(3,31,900,800,9000,0,0)]};
const c=compareTypes(a,b);eq([c.common,c.annualOnly,c.semiOnly],[1,1,1]);eq(c.matchDelta,20);eq(c.grossDelta,-10);eq(c.annual.count,100);eq(compareTypes({sessions:[]},b).matchDelta,null);eq(compareTypes({sessions:[row(1,11,0,0,0,0,0)]},b).grossDelta,null);eq(compareTypes({sessions:[row(1,11,100,undefined,1000,0,0)]},b).matchDelta,null);
console.log(`Multi-scope and common-location comparison: ${count} assertions PASS`);
