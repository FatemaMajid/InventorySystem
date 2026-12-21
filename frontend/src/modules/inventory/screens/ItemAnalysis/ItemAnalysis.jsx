import { useState } from "react";
import { useLanguage } from "../../../../context/useLanguage";
import Icon from "../../../../components/UI/Icon/Icon";
import ui from "./AnalysisLayout.module.css";
import ErrorState from "../../../../components/UI/ErrorState/ErrorState";
import useSnapshot from "./hooks/useSnapshot";
import Workspace from "./components/Workspace";

import PeriodFields from "./components/PeriodFields";
import { labels } from "./model/presentation";
import s from "./ItemAnalysis.module.css";

const empty = {
  items: [], sessions: [], stores: [], branches: [],
  guide: { main: [], sub: [], entries: [] }, canManage: false,
};
const arabic = (ar) => ar;
const english = (_, en) => en;

export default function ItemAnalysis() {
  const { language } = useLanguage();
  const t = language === "ar" ? arabic : english;
  const current = new Date().getFullYear();
  const [year, setYear] = useState(current);
  const [type, setType] = useState("2");

  const { snapshot, reload } = useSnapshot(year, type);
  const period = (
    <PeriodFields
      t={t}
      current={current}
      year={year}
      type={type}
      types={labels(t).types}
      setYear={setYear}
      setType={setType}
    />
  );

  return (
    <div className={s.page}>
      <div className={s.head}>
        <div>
          <h2>{t("تحليل الأصناف", "Item analysis")}</h2>
          <p className={s.subtitle}>
            {t("الأرصدة وتصنيفات الأصناف حسب نتائج الجرد", "Item balances and classifications by inventory results")}
          </p>
        </div>
        <div className={s.buttons}>
          <button className={ui.action} disabled={!snapshot} onClick={reload}>
            <Icon name="refresh" size={16} />
            {t("تحديث البيانات", "Refresh")}
          </button>
        </div>
      </div>
      <Workspace
        data={snapshot?.data ?? empty}
        loading={!snapshot}
        t={t}
        year={year}
        type={type}
        period={period}
        reload={reload}
        error={snapshot?.error && (
          <ErrorState
            message={t("تعذّر تحميل بيانات التحليل. تحققي من الاتصال.", "Unable to load analysis. Check the connection.")}
            onRetry={reload}
          />
        )}
      />
    </div>
  );
}
