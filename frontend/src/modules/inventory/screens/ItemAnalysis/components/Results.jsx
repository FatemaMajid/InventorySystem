import { useState } from "react";
import EmptyState from "../../../../../components/UI/EmptyState/EmptyState";
import Icon from "../../../../../components/UI/Icon/Icon";
import {
  detailHeaders,
  display,
  groupHeaders,
  groupRow,
} from "../model/presentation.js";
import { acceptReview } from "../services/analysisService";
import Pager from "./Pager";
import ReviewNote from "./ReviewNote";
import ItemGroup from "./ItemGroup";
import ui from "../AnalysisLayout.module.css";
import ReviewDialog from "./ReviewDialog";
import s from "../ItemAnalysis.module.css";
import tableStyles from "../../../components/ComparisonResults/ComparisonTable/ComparisonTable.module.css";

function differenceClass(value) {
  return value > 0 ? s.positive : value < 0 ? s.negative : "";
}

function Header({ columns }) {
  return (
    <thead>
      <tr>
        <th scope="col">#</th>
        {columns.map((h) => <th scope="col" key={h}>{h}</th>)}
      </tr>
    </thead>
  );
}

export function Details({
  rows, t, text, translations, page, pageSize, onPage, onPageSize, canManage, reload,
}) {
  const labels = translations?.itemAnalysisResults;
  const [busy, setBusy] = useState(false);

  const [selected, setSelected] = useState(null);
  const [error, setError] = useState("");
  async function review(record, kind, note) {
    setBusy(true);
    setError("");
    try {
      await acceptReview(record, note, kind);
      setSelected(null);
      reload();
    } catch {
      setError(labels?.saveError ?? t("تعذّر حفظ المراجعة. تحقق من البيانات.", "Unable to save review."));
    } finally {
      setBusy(false);
    }
  }

  const headers = detailHeaders(t, translations);
  const columns = [headers[0], headers[1], headers[4],
    headers[5], headers[12],
    ...headers.slice(6, 12), groupHeaders(t, "sections", translations)[8]];
  const start = page * pageSize;
  const shown = rows.slice(start, start + pageSize);
  return (
    <>
      {shown.length ? (
        <div className={`${tableStyles.tableWrapper} ${s.scroll} ${s.detailScroll}`}>
          <table className={`${tableStyles.table} ${ui.items}`}>
            <Header columns={columns} />
            <tbody>
              {shown.map((row, index) => (
                <ItemGroup key={row.id} group={row} columns={columns.length + 1} index={start + index + 1}
                  renderNote={row => <ReviewNote row={row} text={text}/>}
                  text={text} t={t} strings={translations?.itemAnalysisItemGroup} busy={busy} canManage={canManage}
                  select={record => { setError(""); setSelected(record); }}/>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <EmptyState message={labels?.empty ?? t("لا توجد نتائج", "No results")} />
      )}
      {selected && <ReviewDialog t={t} records={selected} text={text} strings={translations?.itemAnalysisReviewDialog} busy={busy} error={error} save={review} close={() => setSelected(null)} />}
      <Pager
        page={page}
        total={rows.length}
        pageSize={pageSize}
        onPage={onPage}
        onPageSize={onPageSize}
      />
    </>
  );
}

function SummaryHeader({ columns }) {
  return (
    <thead>
      <tr>
        {columns.map((heading, index) => (
          <th key={`${index}-${heading}`} scope="col">{heading}</th>
        ))}
      </tr>
    </thead>
  );
}

export function Summary({ mode, t, translations, groups, expanded, setExpanded, open, stats }) {
  const labels = translations?.itemAnalysisResults;
  const toggle = (id) => setExpanded(
    expanded.includes(id) ? expanded.filter((key) => key !== id) : [...expanded, id],
  );

  function row(group, child = false) {
    const cells = groupRow(group, t);
    const hasChildren = Boolean(group.children?.length);
    return (
      <tr key={(child ? "c" : "p") + group.id} className={child ? s.child : ""}>
        <td className={s.location}>
          {hasChildren ? (
            <button
              className={s.expandButton}
              aria-expanded={expanded.includes(group.id)}
              onClick={() => toggle(group.id)}
            >
              <span className={s.disclosure}>{expanded.includes(group.id) ? "−" : "+"}</span>
              {group.name}
            </button>
          ) : group.name}
        </td>
        {cells.slice(1).map((value, index) => (
          <td
            key={index}
            colSpan={cells.length === 2 ? 9 : 1}
            className={[3, 7].includes(index) ? differenceClass(value) : ""}
          >
            {group.filter && group.stats.count > 0 &&
              ([0, 2].includes(index) || (index === 8 && value)) ? (
                <button className={s.link} onClick={() => open(group.filter, index === 8)}>
                  {display(value)}
                </button>
              ) : (
                <bdi>{display(value)}</bdi>
              )}
          </td>
        ))}
      </tr>
    );
  }

  return (
    <>
      <div className={s.summaryActions}>
        <div className={s.buttons}>
          <button onClick={() => setExpanded(expanded.length ? [] : groups.map((group) => group.id))}>
            <Icon name="chevronDown" size={16} />
            {expanded.length ? (labels?.collapse ?? t("طي التفاصيل", "Collapse")) : (labels?.expand ?? t("فتح التفاصيل", "Expand"))}
          </button>
        </div>
        <span>{labels?.hint ?? t("تفاصيل الأقسام والفروع متاحة من أعداد الأصناف والكميات المتبقية.", "Open details from item counts and remaining quantities.")}</span>
      </div>
      <div className={`${tableStyles.tableWrapper} ${s.scroll}`}>
        <table className={`${tableStyles.table} ${s.summaryTable}`}>
          <SummaryHeader columns={groupHeaders(t, mode, translations)} t={t} />
          <tbody>
            {groups.flatMap((group) => [
              row(group),
              ...(expanded.includes(group.id)
                ? group.children.map((child) => row({ ...child, id: group.id + "/" + child.id }, true))
                : []),
            ])}
          </tbody>
          <tfoot>{row({ id: "total", name: labels?.total ?? t("الإجمالي", "Total"), stats })}</tfoot>
        </table>
      </div>
    </>
  );
}
