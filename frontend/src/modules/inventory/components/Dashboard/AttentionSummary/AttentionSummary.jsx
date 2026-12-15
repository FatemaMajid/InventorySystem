import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import styles from "./AttentionSummary.module.css";

const ITEMS = [
    {key: "newlyCounted", filter: "NewlyCounted", icon: "plus", type: "new"},
    {key: "fullyDepleted", filter: "FullyDepleted", icon: "depleted", type: "depleted"},
    {key: "unitNotDefined", filter: "UnitNotDefined", icon: "attention", type: "unit"},
    {key: "priceChanged", filter: "PriceChanged", icon: "priceChange", type: "price"},
    {key: "offsetting", filter: "Offsetting", icon: "comparison", type: "price"},
    {key: "doubled", filter: "Doubled", icon: "increase", type: "new"},
];

function AttentionSummary({ data, onViewAll }) {
    const { translations, language, direction } = useLanguage();
    const t = translations.dashboard.attention;
    const ct = translations.consolidatedDashboard;
    const arrow = language === "ar" ? "arrowLeft" : "arrowRight";
    const formatNumber = value => Number(value ?? 0).toLocaleString("en-US");

    return (
        <section className={styles.wrapper} dir={direction} data-attention-layout="13.30">
            <div className={styles.header}>
                <div className={styles.titleGroup}>
                    <div className={styles.iconBox}><Icon name="attention" size={18}/></div>
                    <div className={styles.titleContent}>
                        <h2 className={styles.title}>{t.title} <span className={styles.total}>({formatNumber(data?.total)})</span></h2>
                        <p className={styles.description}>{translations.attentionItems.uniqueNote}</p>
                    </div>
                </div>
                <button type="button" className={styles.viewAll} onClick={() => onViewAll?.("All")}>
                    <span>{t.viewAll}</span><Icon name={arrow} size={16}/>
                </button>
            </div>
            <div className={styles.items}>
                {ITEMS.map(item => (
                    <button type="button" key={item.key} className={`${styles.item} ${styles[item.type]}`} onClick={() => onViewAll?.(item.filter)}>
                        <span className={styles.labelRow}>
                            <span className={styles.itemIcon}><Icon name={item.icon} size={16}/></span>
                            <span className={styles.itemTitle}>{t[item.key] || ct[item.key]}</span>
                        </span>
                        <span className={styles.metricRow}>
                            <strong className={styles.itemValue}>{formatNumber(data?.[item.key])}</strong>
                            {item.key === "offsetting" && <span className={styles.pairCount}>{ct.pairCount}: {formatNumber(data?.offsettingPairCount)}</span>}
                            <span className={styles.itemAction} title={t.view}><Icon name={arrow} size={14}/></span>
                        </span>
                    </button>
                ))}
            </div>
        </section>
    );
}

export default AttentionSummary;
