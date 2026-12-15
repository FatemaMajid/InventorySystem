// Combine additive display fields only; grand totals and analysis are from the API.
const additive=['count','matchedItemCount','quantityBefore','quantityAfter','quantityDifference','quantityIncrease','quantityDecrease','valueBefore','valueAfter','valueDifference','valueIncrease','valueDecrease'];
export function groupWarehouseTotals(sessions=[]){
 const groups=new Map();
 for(const s of sessions){
  const key=`${s.branchId}:${s.storeId}`;
  if(!groups.has(key))groups.set(key,{id:key,branchId:s.branchId,storeId:s.storeId,branchName:s.branchName,branchNameEnglish:s.branchNameEnglish,storeName:s.storeName,storeNameEnglish:s.storeNameEnglish,totals:Object.fromEntries(additive.map(k=>[k,0]))});
  const t=groups.get(key).totals;
  for(const k of additive)t[k]+=Number(s.totals?.[k]??0);
 }
 return [...groups.values()];
}
export function displayedResult(results,combinedResult,selectedTypes){
 if(selectedTypes.length>1)return {type:null,result:combinedResult,combined:true};
 const type=selectedTypes[0];return {type,result:results.find(x=>x.type===type)?.result,combined:false};
}

// Type is taken from the actual API request, never inferred from dates or names.
export function typedLocationRows(results=[],single=false){
 return results.flatMap(({type,result})=>{
  const rows=single?groupWarehouseTotals(result?.sessions??[]):result?.branches??[];
  return rows.map(row=>({...row,inventoryType:type,id:`${type}:${row.id??row.branchId}`}));
 });
}
export function typedWarehouseRows(results=[]){return typedLocationRows(results,true);}
export function cardMetric(result,card){
 if(!result?.sessionCount)return null;
 if(card.id==='quantity-before')return result.totals?.quantityBefore;
 if(card.id==='quantity-after')return result.totals?.quantityAfter;
 return card.id==='total'?result.totals?.count:result.categories?.[card.id]?.count;
}

// One parent per location. API combined totals are authoritative; individual
// count results provide the drilldown, not extra parent rows or new totals.
export function groupedLocationRows(combinedResult,results=[],single=false){
 const parents=single?groupWarehouseTotals(combinedResult?.sessions??[]):combinedResult?.branches??[];
 const key=row=>single?`${row.branchId}:${row.storeId}`:String(row.branchId);
 const typed=typedLocationRows(results,single), warehouses=single?[]:typedWarehouseRows(results);
 return parents.map(row=>{
  const locationKey=key(row);
  const byType=typed.filter(x=>key(x)===locationKey).map(x=>({...x,warehouses:single?[]:warehouses.filter(w=>String(w.branchId)===String(x.branchId)&&w.inventoryType===x.inventoryType)}));
  return {...row,id:locationKey,byType};
 });
}
// Missing period is distinct from an actual zero.
export function locationTypeMetrics(row,fields){
 return ['2','1'].map(type=>({type,values:fields.map(field=>row?.byType?.find(x=>x.inventoryType===type)?.totals?.[field]??null)}));
}

// Position the popover beyond the circular plot, preferring available side space.
export function outsideRingPosition(rect,width,height,vw,vh){
 const pad=8,gap=10;
 // Recharts outer radius is 93% of half the smaller plot dimension.
 const radius=Math.min(rect.width,rect.height)*.465;
 const cx=rect.left+rect.width/2,cy=rect.top+rect.height/2;
 const left=cx-radius,right=cx+radius,top=cy-radius,bottom=cy+radius;
 const clamp=(n,min,max)=>Math.max(min,Math.min(n,Math.max(min,max)));
 const side=[{space:vw-pad-right-gap,left:right+gap},{space:left-gap-pad,left:left-gap-width}].sort((a,b)=>b.space-a.space).find(s=>s.space>=width);
 if(side)return {left:side.left,top:clamp(cy-height/2,pad,vh-pad-height),maxHeight:Math.max(0,vh-2*pad)};
 const below=Math.max(0,vh-pad-bottom-gap),above=Math.max(0,top-gap-pad);
 const down=below>=height||(above<height&&below>=above);
 const available=down?below:above;
 return {left:clamp(cx-width/2,pad,vw-pad-width),top:down?Math.max(pad,bottom+gap):Math.max(pad,top-gap-Math.min(height,available)),maxHeight:available};
}
