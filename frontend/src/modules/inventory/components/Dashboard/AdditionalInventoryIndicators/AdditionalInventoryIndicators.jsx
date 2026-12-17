import styles from "../ConsolidatedDashboard/ConsolidatedDashboard.module.css";
import { fmt } from "../ConsolidatedDashboard/utils/formatters.js";

export default function AdditionalInventoryIndicators({ t, combined, results, type, result, typeCell }) {
    return <article className={styles.panel}><h3>{t.additionalIndicators}</h3><div className={styles.scroll}><table><thead><tr>{[t.comparison, ...(combined ? [t.type] : []), t.count, t.qb, t.qa, t.qi, t.qd, t.vb, t.va].map((label, i) => <th key={i}>{label}</th>)}</tr></thead><tbody>{["offsetting", "doubled"].flatMap(key => (combined ? results : [{ type, result }]).map(({ type: kind, result: r }) => { const data = r?.categories?.[key]; return r?.sessionCount && data ? <tr key={`${key}:${kind}`}><th scope="row">{t[key]}</th>{typeCell({ inventoryType: kind })}{["count", "quantityBefore", "quantityAfter", "quantityIncrease", "quantityDecrease", "valueBefore", "valueAfter"].map(field => <td key={field}>{fmt(data[field])}</td>)}</tr> : null; }))}</tbody></table></div></article>;
}
