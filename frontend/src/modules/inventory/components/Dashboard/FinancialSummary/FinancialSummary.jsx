import { useLanguage } from "../../../../../context/useLanguage";
import styles from "./FinancialSummary.module.css";

function FinancialSummary({
  totalValueBefore = 0,
  totalValueAfter = 0,
  totalDifference = 0,
  differencePercentage = 0,
  consolidated = false,
}) {
  const { translations } = useLanguage();

  const formatNumber = (value) =>
    Number(value || 0).toLocaleString("en-US", consolidated ? { maximumFractionDigits: 3 } : undefined);

  const formatPercentage = (value) =>
    Number(totalValueBefore) === 0 ? "—" : `${Number(value || 0).toFixed(2)}%`;

  const items = [
    {
      key: "before",
      title: translations.dashboard.financialSummary.totalValueBefore,
      value: totalValueBefore,
      className: styles.before,
    },
    {
      key: "after",
      title: translations.dashboard.financialSummary.totalValueAfter,
      value: totalValueAfter,
      className: styles.after,
    },
    {
      key: "difference",
      title: translations.dashboard.financialSummary.totalDifference,
      value: totalDifference,
      className: styles.difference,
    },
    {
      key: "percentage",
      title: translations.dashboard.financialSummary.differencePercentage,
      value: differencePercentage,
      className: styles.percentage,
      isPercentage: true,
    },
  ];

  return (
    <section className={`${styles.wrapper} ${consolidated ? styles.consolidated : ""}`}>
      <h2 className={styles.title}>
        {translations.dashboard.financialSummary.title}
      </h2>

      <div className={styles.cards}>
        {items.map((item) => (
          <article
            key={item.key}
            className={`${styles.card} ${item.className}`}
          >
            <span className={styles.label}>
              {item.title}
            </span>

            <strong dir={consolidated ? "ltr" : undefined} className={`${styles.value} ${consolidated && (item.key === "difference" || item.key === "percentage") ? (item.value > 0 ? styles.positive : item.value === 0 ? styles.neutral : "") : ""}`}>
              {item.isPercentage
                ? formatPercentage(item.value)
                : formatNumber(item.value)}
            </strong>

            {!item.isPercentage && (
              <span className={styles.currency}>
                {translations.dashboard.financialSummary.currency}
              </span>
            )}
          </article>
        ))}
      </div>
    </section>
  );
}

export default FinancialSummary;
