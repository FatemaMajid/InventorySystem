import { useMemo } from "react";
import { number } from "../model/analysis";
import { itemCounts } from "../model/itemGroups";
import ui from "../AnalysisLayout.module.css";

const reviewOptions = ["all", "matched", "issues", "accepted", "followup", "pending"];

export default function ReviewFilters({ rows, status, text, change, t, strings }) {
  const counts = useMemo(() => itemCounts(rows, reviewOptions), [rows]);
  return (
    <div className={ui.states} role="group" aria-label={strings?.status ?? t("حالة المراجعة", "Review status")}>
      {reviewOptions.slice(0, 3).map(key => (
        <button key={key} type="button" aria-pressed={status === key} onClick={() => change(key)}>
          {text.states[key]} <bdi>{number(counts[key])}</bdi>
        </button>
      ))}

    </div>
  );
}
