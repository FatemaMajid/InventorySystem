import MerchandiseReviewNote from "../../MerchandiseReviewNote/MerchandiseReviewNote";
import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import LoadingState from "../../../../../components/UI/Loading/LoadingState/LoadingState";
import EmptyState from "../../../../../components/UI/EmptyState/EmptyState";
import ErrorState from "../../../../../components/UI/ErrorState/ErrorState";

import styles from "./AttentionTable.module.css";

function AttentionTable({ items = [], loading = false, error = "", onRetry, total=items.length, selectedType="All" }) {
  const { translations, language, direction } = useLanguage();
  const t = translations.attentionItems;
  const isArabic = language === "ar";

  const formatNumber = (value) =>
    value === null || value === undefined || value === ""
      ? "—"
      : Number(value).toLocaleString(
          isArabic ? "en-US" : "en-US",
          { maximumFractionDigits: 3 }
        );

const statusLabels = {
    NewlyCounted: t.types.newlyCounted,
    FullyDepleted: t.types.fullyDepleted,
    UnitNotDefined: t.types.unitNotDefined,
    PriceChanged: t.types.priceChanged,
    Doubled: translations.consolidatedDashboard.doubled,
    Offsetting: translations.consolidatedDashboard.offsetting,
  };

  return (
    <section className={styles.wrapper} dir={direction}>
      <div className={styles.tableHeader}>
        <div>
          <h2>{t.title}</h2>
          <p>{t.description}</p>
        </div>

        {!loading && (
          <span className={styles.count}>
            {Number(total).toLocaleString(
              "en-US"
            )}
          </span>
        )}
      </div>

      <div className={styles.tableWrapper}>
        {loading ? (
          <div className={styles.state}>
            <LoadingState message={t.loading} />
          </div>
        ) : error ? (
          <div className={styles.state}>
            <ErrorState message={error} onRetry={onRetry} />
          </div>
        ) : items.length === 0 ? (
          <div className={styles.state}>
            <EmptyState message={t.empty} />
          </div>
        ) : (
          <table className={styles.table}>
            <thead>
              <tr>
                <th>{t.table.itemCode}</th>
                <th>{t.table.itemName}</th>
                <th>{translations.common.itemName2}</th>
                <th>{t.table.category}</th>
                <th>{t.table.unit}</th>
                <th>{t.table.quantityBefore}</th>
                <th>{t.table.quantityAfter}</th>
                <th>{t.table.difference}</th>
                <th>{t.table.consumerPriceBefore}</th>
                <th>{t.table.consumerPriceAfter}</th>
                <th>{t.table.valueBefore}</th>
                <th>{t.table.valueAfter}</th>
                <th>{t.table.valueDifference}</th>
                <th>{t.table.attentionType}</th>
              </tr>
            </thead>
            <tbody>
              {items.map((item) => (
                <tr key={item.inventoryDetailId}>
                  <td className={styles.code}>{item.itemCode || "—"}</td>
                  <td className={styles.name}>{item.itemName1 || "—"}<MerchandiseReviewNote reason={item.merchandiseReviewReason} /></td>
                  <td>{item.itemName2 ?? ""}</td>
                  <td>{item.categoryName || "—"}</td>
                  <td>{item.unitName || "—"}</td>
                  <td>{formatNumber(item.quantityBefore)}</td>
                  <td>{formatNumber(item.quantityAfter)}</td>
                  <td>{formatNumber(item.quantityDifference)}</td>
                  <td>{formatNumber(item.consumerPriceBefore)}</td>
                  <td>{formatNumber(item.consumerPriceAfter)}</td>
                  <td>{formatNumber(item.beforeValue)}</td>
                  <td>{formatNumber(item.afterValue)}</td>
                  <td>{formatNumber(item.valueDifference)}</td>
                  <td>
                    <div className={styles.badges}>{(selectedType === "All" ? (item.attentionTypes?.length ? item.attentionTypes : [item.attentionType]) : [selectedType]).map(type=><span key={type} className={`${styles.badge} ${styles[type] || ""}`}><Icon name="attention" size={14}/>{statusLabels[type] || type || "—"}</span>)}</div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </section>
  );
}

export default AttentionTable;
