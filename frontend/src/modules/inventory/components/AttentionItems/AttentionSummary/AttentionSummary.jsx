import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import Skeleton from "../../../../../components/UI/Loading/Skeleton/Skeleton";

import styles from "./AttentionSummary.module.css";

const DEFAULT_DATA = {
  total: 0,
  newlyCounted: 0,
  fullyDepleted: 0,
  unitNotDefined: 0,
  priceChanged: 0,
};

function AttentionSummary({ data, loading = false, selectedType="All", onSelect }) {
  const { translations, direction } = useLanguage();

  const t = translations.attentionItems;
  const summary = data ?? DEFAULT_DATA;

  const items = [
    {
      id: "total",
      key: "total",
      value: summary.total,
      icon: "attention",
      type: "total",
    },
    {
      id: "newlyCounted",
      key: "newlyCounted",
      value: summary.newlyCounted,
      icon: "plus",
      type: "new",
    },
    {
      id: "fullyDepleted",
      key: "fullyDepleted",
      value: summary.fullyDepleted,
      icon: "depleted",
      type: "depleted",
    },
    {
      id: "unitNotDefined",
      key: "unitNotDefined",
      value: summary.unitNotDefined,
      icon: "attention",
      type: "unit",
    },
    {
      id: "priceChanged",
      key: "priceChanged",
      value: summary.priceChanged,
      icon: "priceChange",
      type: "price",
    },
    {id:"doubled",key:"doubled",value:summary.doubled,icon:"increase",type:"new"},
    {id:"offsetting",key:"offsetting",value:summary.offsetting,icon:"comparison",type:"price"},
  ];

  const formatNumber = value => Number(value ?? 0).toLocaleString("en-US");
  const filterType = id => id === "total" ? "All" : id.charAt(0).toUpperCase()+id.slice(1);

  const renderItem = (item) => (
          <button type="button" aria-pressed={selectedType===filterType(item.id)} onClick={()=>onSelect?.(filterType(item.id))}
            key={item.id}
            className={`${styles.item} ${styles[item.type]}`}
          >
            <span className={styles.labelRow}>
              <span className={styles.iconBox}><Icon name={item.icon} size={16} /></span>
              <span className={styles.label}>{t.summary[item.key] || translations.consolidatedDashboard[item.key]}</span>
            </span>
            <span className={styles.metricRow}>
              <strong>{loading ? <Skeleton width="42px" height="18px" borderRadius="4px" /> : data ? formatNumber(item.value) : "—"}</strong>
              {item.id === "offsetting" && data && !loading && <span className={styles.pairCount}>{translations.consolidatedDashboard.pairCount}: {formatNumber(summary.offsettingPairCount)}</span>}
            </span>
          </button>
  );

  return (
    <section className={styles.wrapper} dir={direction} data-attention-layout="13.30">
      <div className={styles.header}>
        <div>
          <h2>{t.title}</h2>
          <p>{t.uniqueNote}</p>
        </div>
        <div className={styles.totalSlot}>{renderItem(items[0])}</div>
      </div>

      <div className={styles.items}>
        {items.slice(1).map(renderItem)}
      </div>
    </section>
  );
}

export default AttentionSummary;
