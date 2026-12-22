import { useMemo } from "react";
import { number } from "../model/analysis";
import { itemCounts } from "../model/itemGroups";
import ui from "../AnalysisLayout.module.css";

const reviewOptions = ["all", "matched", "issues", "accepted", "followup", "pending"];

export default function ReviewFilters({ rows, status, text, change, t }) {
  const counts = useMemo(() => itemCounts(rows, reviewOptions), [rows]);
  return (
    <div className={ui.states} role="group" aria-label={t("حالة المراجعة", "Review status")}>
      {reviewOptions.slice(0, 3).map(key => (
        <button key={key} type="button" aria-pressed={status === key} onClick={() => change(key)}>
          {text.states[key]} <bdi>{number(counts[key])}</bdi>
        </button>
      ))}
      {/* <select aria-label={t("نتيجة المراجعة", "Review outcome")}
        value={reviewOptions.slice(3).includes(status) ? status : ""}
        onChange={event => change(event.target.value || "all")}>
        <option value="">{t("نتيجة المراجعة", "Review outcome")}</option>
        {reviewOptions.slice(3).map(key => (
          <option key={key} value={key}>{text.states[key]} ({number(counts[key])})</option>
        ))}
      </select> */}
    </div>
  );
}
