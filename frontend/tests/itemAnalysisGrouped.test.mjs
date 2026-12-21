import {test} from "node:test";
import assert from "node:assert/strict";
import {byItem, itemSummary, itemCounts} from "../src/modules/inventory/screens/ItemAnalysis/model/itemGroups.js";
import {mergeScopes, typeIds} from "../src/modules/inventory/screens/ItemAnalysis/model/periods.js";
import {prepare, emptyFilters, filterLines, totals} from "../src/modules/inventory/screens/ItemAnalysis/model/analysis.js";
import {archive} from "../src/modules/inventory/screens/ItemAnalysis/services/workbook.js";

const scope = (type, store = 1) => {
  const id = 100 * type + store;
  return {
    guide: { main: [], sub: [], entries: [] }, canManage: type === 2,
    branches: [{id:store,code:String(store),arabic:"Branch" + store}],
    stores: [{id:store,code:String(store),parent:String(store),arabic:"Store" + store}],
    sessions: [{id,type,store,date:"2026-08-20"}],
    items: [{main:"?",sub:"",signature:"S" + id,item:{detailId:id,session:id,code:"001",name:"A",unit:"pc",
      before:2,remaining:1,beforeValue:20.12,remainingValue:11.11}}],
  };
};
const combined = mergeScopes([scope(2), scope(1), scope(1,2)]);
const model = prepare(combined, a=>a);
test("all types and explicit pair include both independent snapshots", () => {
  for(const value of ["", "1,2", "2,1"]) assert.deepEqual(typeIds(value),[2,1]);
  assert.deepEqual(typeIds("1"), [1]);
  assert.deepEqual(typeIds("2"), [2]);
  assert.equal(combined.canManage,false);
  assert.equal(combined.stores.length,2);
  assert.deepEqual(model.lines.map(r=>[r.inventoryType,r.store,r.branch,r.detailId,r.signature]),
    [[2,1,1,201,"S201"],[1,1,1,101,"S101"],[1,2,2,102,"S102"]]);
});
test("one code, multiple branches, distinct rows, correct decimals and scoped totals", () => {
  const groups=byItem(model.lines);
  assert.equal(groups.length,1);
  const s=itemSummary(groups[0].records);
  assert.deepEqual([s.count,s.branches,s.stores,s.records,s.before,s.remaining,s.amount,s.value,s.balance],
    [1,2,2,3,6,3,60.36,33.33,-27.03]);
  const selected=filterLines(model.lines,{...emptyFilters,branch:[2]});
  assert.equal(byItem(selected)[0].records.length,1);
  assert.equal(totals(selected).before,2);
  assert.equal(byItem([]).length,0);
});
test("identifiers preserve leading zeros, products and missing IDs remain separate", () => {
  const rows=["001","٠٠١","1","1-2","12","",null].map((code,detailId)=>({code,detailId}));
  assert.equal(byItem(rows).length,6);
  assert.equal(totals(rows).count,6);
});
test("mixed units suppress quantities, missing money stays unknown and counts are distinct per filter", () => {
  const rows=[...model.lines,{...model.lines[0],unit:"kg",issue:false,state:"accepted",remainingValue:null}];
  assert.equal(itemSummary(rows).before,null);
  assert.equal(itemSummary(rows).value,null);
  assert.deepEqual(itemCounts(rows,["all","issues","matched","accepted"]),{all:1,issues:1,matched:1,accepted:1});
});
test("paired PDF download can preserve arbitrary binary bytes",async()=>{
  const pdf=new Uint8Array([37,80,68,70,0,128,255]);
  const zip=await archive({"Annual.pdf":pdf,"Semiannual.pdf":pdf});
  assert.equal(zip.type,"application/zip");
  assert.deepEqual(new Uint8Array(await zip.slice(40,47).arrayBuffer()),pdf);
});
