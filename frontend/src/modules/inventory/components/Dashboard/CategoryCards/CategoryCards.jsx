import { categories, config } from "../ConsolidatedDashboard/utils/categoryConfig.js";
import KpiCard from "../KpiCard/KpiCard";
import { cardMetric } from "../ConsolidatedDashboard/combinedDashboardView.js";

export default function CategoryCards({result,t,onCardClick,typedResults}){
    const values={total:result.totals,...result.categories};
    const cards=["total",...categories.filter(k=>k!=="offsetting")].filter(k=>values[k]).map(k=>({id:k,key:k==="total"?"totalItems":k,label:t[k],icon:config[k][0],type:config[k][1],value:values[k].count}));
    cards.push({id:"quantity-before",key:"totalQuantityBefore",icon:"inventory",type:"total",value:result.totals.quantityBefore},
        {id:"quantity-after",key:"totalQuantityAfter",icon:"inventory",type:"total",value:result.totals.quantityAfter});
    return <KpiCard cards={cards.map(card=>typedResults?{...card,breakdown:typedResults.map(({type,result})=>({label:type==='2'?t.annual:t.semi,value:cardMetric(result,card)}))}:card)} onCardClick={onCardClick}/>;
}
