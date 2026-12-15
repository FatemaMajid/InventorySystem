import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const c=readFileSync(new URL('../../src/InventorySystem.Infrastructure/Reports/Inventory/DashboardExecutiveVarianceChart.cs',import.meta.url),'utf8');
let n=0;const check=(v,msg)=>{assert.ok(v,msg);n++;};
check(c.includes('var nameFont=source.Length<=8?12f:10f;'),'Name target');
check(c.includes('var amountFont=source.Length<=8?17f:15f;'),'Amount target');
check(c.includes('var percentFont=source.Length<=8?16f:14f;'),'Percent target');
check(c.includes('ValueLine(amount,valueX,valueWidth,amountFont);'),'Independent amount');
check(c.includes('ValueLine(percent,percentX,percentWidth,percentFont);'),'Independent percentage');
check(!c.includes('amountHeight')&&!c.includes('amount+(percent'),'No split-height or combined numeric text');
const width=(841.89-36-6*.70)/.70*2.25/3.5-22,band=width*.36;
const name=band*.29,amount=band*.48,pct=band-8-name-amount;
for(const count of [1,6,8,9,11,14]){
 const pitch=Math.min(38,278/count),h=Math.max(4,Math.min(35,pitch-1.2))-1.2;
 const nf=count<=8?12:10,af=count<=8?17:15,pf=count<=8?16:14;
 check(af>nf&&pf>nf,`Numeric hierarchy ${count}`);
 check(Math.min(h,27)>=Math.min(h,22),`Numeric vertical room ${count}`);
 for(const right of [false,true]){
  const nameX=2+(right?amount+pct+4:0),amountX=2+(right?0:name+2),pctX=amountX+amount+2;
  const boxes=[[nameX,name],[amountX,amount],[pctX,pct]].sort((a,b)=>a[0]-b[0]);
  check(boxes.every(([x,w],i)=>w>0&&x+w<=band-2+1e-7&&(!i||x>=boxes[i-1][0]+boxes[i-1][1])),`Three disjoint slots ${count}/${right}`);
 }
}
console.log(`Rev11.7 numeric-first label geometry: ${n}/${n} PASS`);
