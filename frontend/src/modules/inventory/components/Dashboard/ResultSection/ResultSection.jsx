import InventoryTypeDetailsDialog from "../InventoryTypeDetailsDialog/InventoryTypeDetailsDialog.jsx";
import AdditionalInventoryIndicators from "../AdditionalInventoryIndicators/AdditionalInventoryIndicators.jsx";
import BranchComparisonTable from "../BranchComparisonTable/BranchComparisonTable.jsx";
import { useNavigate } from "react-router-dom";
import { useState, useRef, useEffect } from "react";
import { singleBranch, consolidatedScope } from "../../../services/consolidatedScope";
import { groupedLocationRows } from "../ConsolidatedDashboard/combinedDashboardView.js";
import { hasPermission } from "../../../../../services/permissionService";
import { reportLink } from "../../../services/reportNavigation";
import styles from "../ConsolidatedDashboard/ConsolidatedDashboard.module.css";
import InventoryDataNotice from "../../../../../components/UI/InventoryDataNotice/InventoryDataNotice";
import CategoryCards from "../CategoryCards/CategoryCards.jsx";
import InventoryQuantitySummary from "../InventoryQuantitySummary/InventoryQuantitySummary";
import FinancialSummary from "../FinancialSummary/FinancialSummary";
import MovementDonut from "../MovementDonut/MovementDonut.jsx";
import ComparisonChart from "../ComparisonChart/ComparisonChart.jsx";
import TypeComparison from "../TypeComparison/TypeComparison.jsx";
import InventoryRecommendations from "../InventoryRecommendations/InventoryRecommendations";

export default function ResultSection({result,type,branch,store,year,name,t,language,translations,combined,results}){
 const navigate=useNavigate();const [expanded,setExpanded]=useState([]);const [detailCard,setDetailCard]=useState(null);const dialog=useRef(null);const single=singleBranch(branch);const currentFilters=consolidatedScope(year,type,branch,store);
 const typeLabel=v=>v==='2'?t.annual:t.semi;
 const warehouses=result?.sessions??[];
 const baseRows=(single?warehouses:result?.branches)??[];
 const rows=combined?groupedLocationRows(result,results,!!single):baseRows;
 const chartRows=rows;
 const locationName=x=>name(x,single?"store":"branch");
 const chart=chartRows.map(x=>({name:locationName(x),before:x.totals.valueBefore,after:x.totals.valueAfter,difference:x.totals.valueDifference,byType:x.byType}));
 const totals=result?.totals;const columns=["quantityBefore","quantityAfter","quantityIncrease","quantityDecrease","valueBefore","valueAfter","valueDifference"];
 const canDrill=hasPermission("Report.View")&&hasPermission("Comparison.View");
 useEffect(()=>{if(detailCard&&dialog.current&&!dialog.current.open)dialog.current.showModal();},[detailCard]);
 const closeDetails=()=>{dialog.current?.close();setDetailCard(null);};
 const openReport=(card,selectedType)=>{closeDetails();navigate(reportLink(card,{mode:"combined",...consolidatedScope(year,selectedType,branch,store)}));};
 const typeCell=x=>combined&&<td className={styles.typeCell}><span className={styles.countType} data-type={x.inventoryType??'both'}>{x.inventoryType?typeLabel(x.inventoryType):language==='ar'?'النوعان معاً':'Both types'}</span></td>;
 return <>{!result?.sessionCount?<div className={styles.empty}>{t.empty}</div>:<>
            <InventoryDataNotice sessions={result.sessions ?? []}/>
            <CategoryCards result={result} t={t} typedResults={combined?results:null} onCardClick={canDrill?card=>combined?setDetailCard(card):navigate(reportLink(card,{mode:"combined",...currentFilters})):undefined}/>
            {combined&&detailCard&&<InventoryTypeDetailsDialog {...{dialog,detailCard,translations,language,results,typeLabel,openReport,closeDetails,setDetailCard}}/>}
            <AdditionalInventoryIndicators {...{t,combined,results,type,result,typeCell}}/>
            <InventoryQuantitySummary totalQuantityBefore={totals.quantityBefore} totalQuantityAfter={totals.quantityAfter} quantityDifference={totals.quantityDifference} quantityIncrease={totals.quantityIncrease} quantityDecrease={totals.quantityDecrease}/>
            <FinancialSummary consolidated totalValueBefore={totals.valueBefore} totalValueAfter={totals.valueAfter} totalDifference={totals.valueDifference} differencePercentage={totals.differencePercentage}/>
            <div className={styles.charts}><MovementDonut title={t.quantityMovement} rows={chartRows} name={locationName} t={t} combined={combined}/><MovementDonut title={t.valueMovement} rows={chartRows} name={locationName} t={t} money combined={combined}/></div>
            <div className={styles.charts}><ComparisonChart chart={chart} t={t} combined={combined}/><ComparisonChart chart={chart} t={t} difference combined={combined}/></div>
            <BranchComparisonTable {...{t,single,combined,rows,warehouses,expanded,setExpanded,locationName,typeCell,columns,totals,name,translations,language}}/>
            {combined&&<TypeComparison annual={results.find(x=>x.type==='2')?.result} semi={results.find(x=>x.type==='1')?.result} t={t} ar={language==='ar'}/>}
            <InventoryRecommendations result={result}/>
</>}</>;
}
