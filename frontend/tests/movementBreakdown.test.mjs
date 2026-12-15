import assert from 'node:assert/strict';
import { movementBreakdown } from '../src/modules/inventory/components/Dashboard/MovementDonut/movementBreakdown.js';
for (const money of [true,false]) for (const size of [0,1,4,14]) for(const mode of ['both','up','down','zero']){
 const rows=Array.from({length:size},(_,i)=>({name:`Branch ${i+1}`,totals:{quantityIncrease:mode==='down'||mode==='zero'?0:i+1,quantityDecrease:mode==='up'||mode==='zero'?0:i+2,valueIncrease:mode==='down'||mode==='zero'?0:(i+1)*1250000.25,valueDecrease:mode==='up'||mode==='zero'?0:(i+2)*1500000.5}}));
 const r=movementBreakdown(rows,money,x=>x.name);
 assert.equal(r.locations.length,size);
 assert.equal(r.up,rows.reduce((s,x)=>s+x.totals[money?'valueIncrease':'quantityIncrease'],0));
 assert.equal(r.down,rows.reduce((s,x)=>s+x.totals[money?'valueDecrease':'quantityDecrease'],0));
 assert.equal(r.segments.reduce((s,x)=>s+x.value,0),r.total);
 assert.equal(new Set(r.segments.map(x=>x.id)).size,r.segments.length);
 assert.ok(r.segments.every(x=>x.value>0&&x.location));
}
console.log('Movement breakdown: 32/32 PASS');
