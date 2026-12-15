import assert from 'node:assert/strict';
import {groupedLocationRows,locationTypeMetrics,outsideRingPosition} from '../src/modules/inventory/components/Dashboard/ConsolidatedDashboard/combinedDashboardView.js';
import {movementBreakdown} from '../src/modules/inventory/components/Dashboard/MovementDonut/movementBreakdown.js';
let n=0;const eq=(a,b)=>{assert.deepEqual(a,b);n++};
const totals=(up,down)=>({valueIncrease:up,valueDecrease:down,valueDifference:up-down,quantityIncrease:up,quantityDecrease:down,valueBefore:100,valueAfter:100+up-down});
const wh=(id,b,s,u,d)=>({id,branchId:b,storeId:s,storeName:`Store ${s}`,totals:totals(u,d)});
const br=(b,u,d)=>({branchId:b,branchName:`Branch ${b}`,totals:totals(u,d)});
const a={branches:[br(1,10,20),br(2,0,10)],sessions:[wh(1,1,7,10,10),wh(2,1,8,0,10),wh(3,2,7,0,10)]};
const b={branches:[br(1,30,5),br(3,10,0)],sessions:[wh(4,1,7,30,0),wh(5,1,9,0,5),wh(6,3,7,10,0)]};
const combined={branches:[br(1,40,25),br(2,0,10),br(3,10,0)],sessions:[...a.sessions,...b.sessions]};
const results=[{type:'2',result:a},{type:'1',result:b}];const before=JSON.stringify({combined,results});
const rows=groupedLocationRows(combined,results);eq(rows.length,3);eq(rows.map(r=>r.id),['1','2','3']);eq(rows[0].totals,combined.branches[0].totals);eq(rows[0].byType.map(r=>r.inventoryType),['2','1']);eq(rows[0].byType.map(r=>r.warehouses.map(w=>w.storeId)),[[7,8],[7,9]]);eq(rows[1].byType.length,1);eq(rows[2].byType.length,1);eq(locationTypeMetrics(rows[1],['valueIncrease']),[{type:'2',values:[0]},{type:'1',values:[null]}]);eq(locationTypeMetrics(rows[0],['valueIncrease','valueDecrease']),[{type:'2',values:[10,20]},{type:'1',values:[30,5]}]);
const donut=movementBreakdown(rows,true,r=>r.branchName);eq(donut.locations.length,3);eq(donut.total,85);eq(donut.up,50);eq(donut.down,35);eq(donut.segments.length,4);const single=groupedLocationRows(combined,results,true);eq(single.length,5);eq(single[0].id,'1:7');eq(single[0].byType.length,2);eq(single[0].totals.valueIncrease,40);eq(JSON.stringify({combined,results}),before);eq(groupedLocationRows(null,[]),[]);
for(const [rect,w,h,vw,vh] of [[{left:200,top:220,width:600,height:300},300,170,1500,900],[{left:500,top:180,width:400,height:300},320,180,950,800],[{left:10,top:100,width:330,height:260},320,160,350,720],[{left:0,top:420,width:340,height:250},310,180,350,700]]){
 const pos=outsideRingPosition(rect,w,h,vw,vh),radius=Math.min(rect.width,rect.height)*.465,cx=rect.left+rect.width/2,cy=rect.top+rect.height/2,actualH=Math.min(h,pos.maxHeight);
 eq(pos.left>=8,true);eq(pos.left+w<=vw-8+1e-8,true);eq(pos.top>=8,true);eq(pos.top+actualH<=vh-8+1e-8,true);eq(pos.left+w<=cx-radius||pos.left>=cx+radius||pos.top+actualH<=cy-radius||pos.top>=cy+radius,true);
}
console.log(`Rev4 grouped charts, drilldown, tooltip placement: ${n}/${n} assertions PASS`);
