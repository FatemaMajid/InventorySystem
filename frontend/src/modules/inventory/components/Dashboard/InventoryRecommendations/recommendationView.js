const numeric = v => v == null || !Number.isFinite(Number(v)) ? null : Number(v);
export function financialInsight(totals = {}) {
    const increase = numeric(totals.valueIncrease), decrease = numeric(totals.valueDecrease), before = numeric(totals.valueBefore), net = numeric(totals.valueDifference);
    const gross = increase == null || decrease == null ? null : increase + decrease;
    return { increase, decrease, gross, net, ratio: gross != null && before > 0 ? gross / before * 100 : null };
}
export function recommendationScopes(result = {}, name = () => '', single = false) {
    if (single) return [];
    const sessions = result.sessions ?? [];
    return (result.branches ?? []).map(b => ({
        key: String(b.branchId),
        label: name(b, 'branch'),
        data: b,
        stores: sessions.filter(s => String(s.branchId) === String(b.branchId)).map(s => ({ key: String(s.id), label: name(s,'store'), data:s }))
    }));
}
export function rankedLocations(locations) {
    return locations.map(x => ({...x,...financialInsight(x.data.totals),high: x.data.recommendations?.filter(r=>r.priority==='high').length??0})).sort((a,b)=>(b.gross??-1)-(a.gross??-1));
}
export function priorityActions(advice, expanded = false) {
    const rank = {high:0, medium:1, low:2};
    const ordered = [...(advice ?? [])].sort((a,b)=>(rank[a.priority]??3)-(rank[b.priority]??3));
    return expanded ? ordered : ordered.slice(0,Math.max(3,ordered.filter(r=>r.priority==='high').length));
}

export function locationHighlights(locations){
 const negative=locations.filter(x=>x.net<0).sort((a,b)=>a.net-b.net);
 const shortage=negative.reduce((sum,x)=>sum-x.net,0),top=negative.slice(0,2);
 const focus=locations.find(x=>x.gross>0);
 return {focus,top,share:shortage>0?100*top.reduce((sum,x)=>sum-x.net,0)/shortage:null};
}
