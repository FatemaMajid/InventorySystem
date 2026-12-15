import { useState } from "react";
import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";

import styles from "./AttentionSession.module.css";

function AttentionSession({
  sessions = [],
  selectedSessionId = "",
  onChange,
  loading = false,
  session = null,
}) {
  const { translations, language, direction } = useLanguage();
  const t = translations.attentionItems;
  const isArabic = language === "ar";
  const labels=translations.consolidatedDashboard;
  const [branch,setBranch]=useState(""); const [store,setStore]=useState("");
  const inScope=(id,selected)=>!selected||selected.split(",").includes(String(id));
  const branchRows=sessions.filter(x=>inScope(x.branchId,branch));
  const visible=branchRows.filter(x=>inScope(x.storeId,store));
  const options=(rows,kind)=>[...new Map(rows.filter(x=>x[kind+"Id"]!=null).map(x=>[String(x[kind+"Id"]),(isArabic?x[kind+"NameArabic"]:x[kind+"NameEnglish"])||x[kind+"Name"]||x[kind+"NameArabic"]||String(x[kind+"Id"])]))];

  const getDate = (value) => {
    if (!value) {
      return "—";
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime())) {
      return "—";
    }

    return date.toLocaleDateString(
      isArabic ? "ar-IQ" : "en-US",
      {
        year: "numeric",
        month: "short",
        day: "numeric",
      }
    );
  };

  const getLocalizedValue = (
    arabic,
    english,
    fallback = "—"
  ) =>
    isArabic
      ? arabic || english || fallback
      : english || arabic || fallback;

  const branchName = getLocalizedValue(
    session?.branchNameArabic,
    session?.branchNameEnglish,
    session?.branchName
  );

  const storeName = getLocalizedValue(
    session?.storeNameArabic,
    session?.storeNameEnglish,
    session?.storeName
  );

  const rawType=session?.inventoryTypeName || session?.inventoryType;
  const normalizedType=String(rawType ?? "").toLowerCase();
  const inventoryType=normalizedType === "annual" || normalizedType === "2" ? translations.inventory.inventoryTypes.annual : normalizedType === "semiannual" || normalizedType === "1" ? translations.inventory.inventoryTypes.semiAnnual : rawType || "—";


  return (
    <section className={styles.wrapper} dir={direction}>
      <div className={styles.locationFilters}>
        <BranchMultiSelect value={branch} onChange={v=>{setBranch(v);setStore("");}} options={options(sessions,"branch")}/>
        <BranchMultiSelect label={labels.store} allLabel={labels.allStores} value={store} onChange={setStore} options={options(branchRows,"store")}/>
      </div>
      <p className={styles.selectLabel}>{isArabic?"الفلاتر لتحديد الجلسات المتاحة للاختيار؛ النتائج أدناه تخص الجلسة المختارة فقط.":"Filters narrow the session list; results below are for the selected session only."}</p>
      <div className={styles.selectRow}>
        <div className={styles.labelGroup}>
          <div className={styles.iconBox}>
            <Icon name="inventory" size={19} />
          </div>

          <div>
            <span className={styles.label}>
              {t.session}
            </span>

            <strong className={styles.sessionNumber}>
              {session?.sessionNumber || "—"}
            </strong>
          </div>
        </div>

        <div className={styles.selectContainer}>
          <span className={styles.selectLabel}>
            {t.session}
          </span>

          <select
            value={selectedSessionId}
            onChange={(event) =>
              onChange?.(event.target.value)
            }
            disabled={loading || visible.length === 0}
            aria-label={t.session}
          >
            {!selectedSessionId && (
              <option value="">
                {t.session}
              </option>
            )}

            {!visible.some(x=>String(x.id)===String(selectedSessionId))&&session&&<option value={selectedSessionId}>{session.sessionNumber} — {isArabic?"الجلسة الحالية خارج الفلتر":"Current session outside filter"}</option>}
            {visible.map((item) => (
              <option key={item.id} value={item.id}>
                {item.sessionNumber}
              </option>
            ))}
          </select>
        </div>
      </div>

      {session && (
        <div className={styles.meta}>
          <div>
            <span>{t.sessionDate}</span>
            <strong>
              {getDate(session.inventoryDate)}
            </strong>
          </div>

          <div>
            <span>{t.branch}</span>
            <strong>{branchName}</strong>
          </div>

          <div>
            <span>{t.store}</span>
            <strong>{storeName}</strong>
          </div>

          <div>
            <span>{t.inventoryType}</span>
            <strong>{inventoryType}</strong>
          </div>
        </div>
      )}
    </section>
  );
}

export default AttentionSession;
