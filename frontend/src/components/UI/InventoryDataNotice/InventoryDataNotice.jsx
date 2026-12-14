import { useLanguage } from "../../../context/LanguageContext";
import styles from "./InventoryDataNotice.module.css";

const exceptional = ["BeforeEmpty", "AfterEmpty", "BothEmpty"];
export default function InventoryDataNotice({ state, sessions }) {
    const { translations, language } = useLanguage();
    const t = translations.inventoryDataState;
    if (sessions === undefined) {
        if (!exceptional.includes(state)) return null;
        return <section className={styles.notice} role="status"><strong>{t.title}:</strong><span>{t[state]}</span></section>;
    }
    const rows = (sessions ?? []).filter(s => exceptional.includes(s.dataState)).sort((a,b)=>a.branchId-b.branchId || a.storeId-b.storeId || a.id-b.id);
    if (!rows.length) return null;
    const name = (s,k) => (language === "en" ? s[k+"NameEnglish"] : s[k+"Name"]) || s[k+"Name"] || s[k+"NameEnglish"] || "—";
    return <section className={styles.notice} role="status"><strong>{t.scopeTitle}</strong><div className={styles.rows}>{rows.map(s=><div key={s.id}><b>{name(s,"branch")} — {name(s,"store")}{s.combinedTypes?` (${s.inventoryType==='Annual'?translations.consolidatedDashboard.annual:translations.consolidatedDashboard.semi})`:""}:</b> {t[s.dataState]}</div>)}</div></section>;
}
