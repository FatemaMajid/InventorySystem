import { Fragment } from "react";
import styles from "../ConsolidatedDashboard/ConsolidatedDashboard.module.css";
import { fmt, tone } from "../ConsolidatedDashboard/utils/formatters.js";

export default function BranchComparisonTable({t,single,combined,rows,warehouses,expanded,setExpanded,locationName,typeCell,columns,totals,name,translations,language}) {
    return <article className={styles.panel}><h3>{t.comparison} — {single?t.store:t.branch}</h3><div className={styles.scroll}><table><thead><tr>{[single?t.store:t.branch,...(combined?[t.type]:[]),t.qb,t.qa,t.qi,t.qd,t.vb,t.va,t.vd].map((x,i)=><th key={i}>{x}</th>)}</tr></thead><tbody>{rows.map(x=>{
                const children=combined?x.byType:single?[]:warehouses.filter(s=>s.branchId===x.branchId);
                const rowKey=x.id??x.branchId,open=expanded.includes(rowKey),label=locationName(x);
                const cells=r=>columns.map(k=><td key={k} className={k==="valueDifference"?tone(r.totals[k]):undefined}><bdi>{fmt(r.totals[k])}</bdi></td>);
                return <Fragment key={rowKey}><tr><th scope="row">{children.length>0?<button type="button" className={styles.expandBranch} aria-expanded={open} aria-label={`${open?translations.inventoryRecommendations.collapse:translations.inventoryRecommendations.expand}: ${label}`} onClick={()=>setExpanded(old=>open?old.filter(id=>id!==rowKey):[...old,rowKey])}><span aria-hidden="true">{open?"▾":language==="ar"?"◂":"▸"}</span>{label}</button>:label}</th>{typeCell(combined&&children.length===1?children[0]:x)}{cells(x)}</tr>
                {open&&children.map(s=>combined?<Fragment key={s.id}><tr className={styles.typeSubtotal}><th scope="row">{single?label:language==='ar'?'إجمالي النوع':'Type subtotal'}</th>{typeCell(s)}{cells(s)}</tr>{s.warehouses.map(w=><tr key={w.id} className={styles.warehouseRow}><th scope="row">↳ {name(w,"store")}</th>{typeCell(s)}{cells(w)}</tr>)}</Fragment>:<tr key={s.id} className={styles.warehouseRow}><th scope="row">↳ {name(s,"store")}</th>{cells(s)}</tr>)}
                </Fragment>;
            })}</tbody><tfoot><tr><th colSpan={combined?2:1}>{t.total}</th>{columns.map(k=><th key={k} className={k==="valueDifference"?tone(totals[k]):undefined}><bdi>{fmt(totals[k])}</bdi></th>)}</tr></tfoot></table></div></article>;
}
