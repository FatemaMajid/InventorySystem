import styles from "./InventoryTypeDetailsDialog.module.css";
import { fmt } from "../ConsolidatedDashboard/utils/formatters.js";
import { cardMetric } from "../ConsolidatedDashboard/combinedDashboardView.js";

export default function InventoryTypeDetailsDialog({dialog,detailCard,translations,language,results,typeLabel,openReport,closeDetails,setDetailCard}) {
    return <dialog ref={dialog} className={styles.typeDialog} aria-labelledby="count-type-dialog-title" onClose={()=>setDetailCard(null)}><h3 id="count-type-dialog-title">{detailCard.label??translations.dashboard.kpiCards[detailCard.key]??detailCard.key}</h3><p>{language==='ar'?'اختر نوع الجرد لعرض تفاصيل الأصناف':'Choose an inventory type to view item details'}</p><div className={styles.detailChoices}>{results.map(({type,result:r})=><button type="button" key={type} disabled={!r?.sessionCount} onClick={()=>openReport(detailCard,type)}><span>{typeLabel(type)}</span><strong dir="ltr">{fmt(cardMetric(r,detailCard))}</strong><span>{language==='ar'?'عرض التفاصيل':'View details'}</span></button>)}</div><button className={styles.closeDialog} type="button" onClick={closeDetails}>{language==='ar'?'إغلاق':'Close'}</button></dialog>;
}
