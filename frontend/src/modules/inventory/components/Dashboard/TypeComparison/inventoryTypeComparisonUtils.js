const key = s => `${s.branchId}:${s.storeId}`;
export function compareTypes(annual,semi) {
    const a=annual?.sessions??[], b=semi?.sessions??[];
    const map=new Map(b.map(s=>[key(s),s]));
    const pairs=a.filter(s=>map.has(key(s))).map(s=>[s,map.get(key(s))]);
    const sum=(rows,field)=>rows.reduce((acc,s)=>acc+Number(s.totals?.[field]??0),0);
    const metrics=rows=>{const count=sum(rows,'count'), before=sum(rows,'valueBefore'), gross=sum(rows,'valueIncrease')+sum(rows,'valueDecrease');return {count,before,gross,matchRate:count>0&&rows.every(x=>x.totals?.matchedItemCount!=null)?sum(rows,'matchedItemCount')/count*100:null,grossRate:before>0?gross/before*100:null};};
    const left=metrics(pairs.map(p=>p[0])), right=metrics(pairs.map(p=>p[1]));
    const diff=(x,y)=>x==null||y==null?null:x-y;
    return {common:pairs.length,annualOnly:a.length-pairs.length,semiOnly:b.length-pairs.length,annual:left,semi:right,matchDelta:diff(left.matchRate,right.matchRate),grossDelta:diff(left.grossRate,right.grossRate),pairs};
}
