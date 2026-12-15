import styles from "./TotalsCard.module.css";
import { fmt } from "../ConsolidatedDashboard/utils/formatters.js";

export default function TotalsCard({data,t,status="All"}) {
    if(!data) return null;
    const zero = status === "FullyDepleted" || status === "BeforeOnly";
    const afterOnly = status === "AfterOnly";
    const count = [["count","count"]];
    const groups = zero || afterOnly
        ? [count, [["quantityTotal",zero?"quantityBefore":"quantityAfter"]], [[zero?"pb":"pa",zero?"priceSumBefore":"priceSumAfter"]], [[zero?"vb":"va",zero?"valueBefore":"valueAfter"]]]
        : [count, [["qb","quantityBefore"],["qa","quantityAfter"]], [["pb","priceSumBefore"],["pa","priceSumAfter"]], [["vb","valueBefore"],["va","valueAfter"]]];
    return <section className={styles.filteredTotals} aria-label={t.filteredDetails}>
        <header className={styles.totalsHeading}>
            <strong>
                {t.filteredDetails}
            </strong>
        </header>
        <div className={styles.totalsGrid}>
            {groups.map(group=><div className={styles.totalGroup} key={group[0][1]}>
                {group.map(([label,key])=><div className={styles.totalMetric} key={key}>
                    <span>
                        {t[label]}
                    </span>
                    <strong dir="ltr">
                        {fmt(data[key])}
                        {key.startsWith("value")||key.startsWith("price")?" IQD":""}
                    </strong>
                </div>)}
            </div>)}
        </div>
    </section>;
}
