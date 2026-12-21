import styles from "./TotalsCard.module.css";
import { fmt } from "../ConsolidatedDashboard/utils/formatters.js";

export default function TotalsCard({data,t}) {
    if(!data) return null;
    // Totals already reflect the active filters. Show both sides even when one is zero.
    const count = [["count","count"]];
    const groups = [
        count,
        [["qb","quantityBefore"],["qa","quantityAfter"],["qdifference","quantityDifference"]],
        [["pb","priceSumBefore"],["pa","priceSumAfter"],["priceDifference", "priceDifference"]],
        [["vb","valueBefore"],["va","valueAfter"],["vd","valueDifference"]],
    ];
    const metricLabels = {
        qdifference: t.qdifference ?? (t.qb === "الكمية قبل" ? "فرق الكمية" : "Quantity difference"),
        priceDifference: t.priceDifference,
        vd: t.vd,
    };
    const priceDifference = Number(data.priceSumAfter ?? 0) - Number(data.priceSumBefore ?? 0);
    return <section className={styles.filteredTotals} aria-label={t.filteredDetails}>
        <header className={styles.totalsHeading}>
            <strong>
                {t.filteredDetails}
            </strong>
        </header>
        <div className={styles.totalsGrid}>
            {groups.map(group=><div className={styles.totalGroup} key={group[0][1]}>
                {group.map(([label,key])=><div className={`${styles.totalMetric} ${key.endsWith("Difference") ? styles.difference : ""}`} key={key}>
                    <span>
                        {metricLabels[label] ?? t[label]}
                    </span>
                    <strong dir="ltr">
                        {fmt(key === "priceDifference" ? priceDifference : data[key])}
                        {key.startsWith("value")||key.startsWith("price")?" IQD":""}
                    </strong>
                </div>)}
            </div>)}
        </div>
    </section>;
}
