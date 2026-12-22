import { useMemo, useState, useCallback } from "react";
import { hasPermission } from "../../../../../services/permissionService";
import {
  prepare,
  emptyFilters,
  change,
  filterLines,
  groupRows,
  totals,
  options,
  statusMatches,
  number,
} from "../model/analysis";
import { byItem } from "../model/itemGroups";
import { typeIds } from "../model/periods";
import LoadingState from "../../../../../components/UI/Loading/LoadingState/LoadingState";
import actionStyles from "../../../components/Reports/ReportActions/ReportActions.module.css";
import tabStyles from "../../../components/Reports/ReportTabs/ReportTabs.module.css";
import ui from "../AnalysisLayout.module.css";
import { labels } from "../model/presentation";
import { createReport, download, exportPdf } from "../services/reports";
import PdfExportMenu from "../../../../../components/UI/PdfExportMenu/PdfExportMenu";
import Icon from "../../../../../components/UI/Icon/Icon";
import Filters from "./Filters";
import ReviewFilters from "./ReviewFilters";
import { Details, Summary } from "./Results";
import Totals from "./Totals";
import s from "../ItemAnalysis.module.css";

export default function Workspace({
  data,
  loading,
  error,
  t,
  translations,
  year,
  type,
  period,
  reload,
}) {
  const [exporting, setExporting] = useState(false);
  const [mode, setMode] = useState("details");
  const [filters, set] = useState(emptyFilters);
  const [expanded, setExpanded] = useState([]);
  const [page, setPage] = useState(0);
  const [pageSize, setPageSize] = useState(20);
  const [previous, remember] = useState(null);
  const text = labels(t, translations);
  const model = useMemo(() => prepare(data, t), [data, t]);
  const base = useMemo(
    () => filterLines(model.lines, filters),
    [model, filters],
  );
  const rows = useMemo(
    () => base.filter((i) => statusMatches(i, filters.status)),
    [base, filters.status],
  );
  const items = useMemo(() => mode === "details" ? byItem(rows) : [], [mode, rows]);
  const stats = useMemo(() => totals(rows), [rows]);
  const groups = useMemo(
    () => (mode === "details" ? [] : groupRows(model, rows, filters, mode)),
    [model, rows, filters, mode],
  );
  const mixed = useMemo(() => rows.some(row => row.unit !== rows[0].unit), [rows]);
  const types = typeIds(type);
  const periodLabel = text.types[types.length === 2 ? 0 : types[0]];
  const periodHint = types.length === 2
    ? t("آخر جرد مكتمل لكل نوع ومستودع. المجاميع تشمل الجردين ولا تمثل رصيداً حالياً.", "Latest count per type and store. Combined counts are not current stock.")
    : t("آخر جرد مكتمل لكل مستودع", "Last completed count per store");
  const changeFilter = useCallback((key, value) => {
    set(old => change(model, old, key, value));
    setPage(0);
    if (key === "branch") setExpanded(value.length === 1 ? value : []);
  }, [model]);
  function update(next, tab = mode) {
    set(next);
    setPage(0);
    setMode(tab);
    setExpanded(
      tab === "branches" && next.branch.length === 1 ? next.branch : [],
    );
  }
  function drill(filter, issues) {
    remember({ mode, filters, expanded });
    update(
      { ...filters, ...filter, status: issues ? "issues" : filters.status },
      "details",
    );
  }

  const { main, sub, branch } = filters;
  const lists = useMemo(() => options(model, { main, sub, branch }), [model, main, sub, branch]);
  const scope = Object.keys(text.fields)
    .filter(k => filters[k].length)
    .map((k) =>
      lists[k]
        .filter((o) => filters[k].includes(o.id))
        .map((o) => o.name)
        .join("، "),
    )
    .filter(Boolean);
  const title = [
    text.modes[mode],
    year,
    periodLabel,
    ...scope,
    filters.q,
    text.states[filters.status],
  ]
    .filter(Boolean)
    .join(" - ");
  const subtitle = [
    periodHint,
    t("قبل الجرد", "Before") + " " + (mixed ? "—" : number(stats.before)),
    t("المتبقي", "Remaining") + " " + (mixed ? "—" : number(stats.remaining)),
    t("قيمة المتبقي", "Remaining value") + " " + number(stats.value) + " IQD",
  ].join(" • ");
  async function exportRows(format) {
    if (exporting || !rows.length) return;
    setExporting(true);
    try {
      if (format === "excel") {
        const matrix = createReport({ mode, t, text, title, subtitle, rows, groups, stats, expanded, translations });
        download(matrix, t(true, false));
        return;
      }
      const summary = Object.keys(text.fields).map(key => {
        const names = lists[key].filter(o => filters[key].includes(o.id)).map(o => o.name);
        return text.fields[key] + ": " + (names.join("، ") || text.states.all);
      });
      summary.push(
        t("البحث", "Search") + ": " + (filters.q || text.states.all),
        t("العرض", "View") + ": " + text.modes[mode],
      );
      const requests = types.flatMap(id => {
        const selected = rows.filter(row => row.inventoryType === id);
        if (!selected.length) return [];
        return [{
          year,
          type: id,
          mode: format === "executive" ? "executive" : mode,
          arabic: t(true, false),
          detailIds: selected.map(row => row.detailId),
          branchIds: filters.branch,
          storeIds: filters.store,
          mainCodes: filters.main,
          subCodes: filters.sub,
          search: filters.q,
          filterSummary: summary.join(" | "),
          notes: selected.filter(row => row.reason).map(row => ({
            detailId: row.detailId,
            text: row.reason.slice(0, 1400),
          })),
          issues: selected.filter(row => row.issue).map(row => row.detailId),
        }];
      });
      await exportPdf(requests, title);
    } catch {
      window.alert(t("تعذّر تصدير الملف. راجعي صلاحية التصدير وخدمة التقارير.", "Unable to export file. Check permissions and the reporting service."));
    } finally {
      setExporting(false);
    }
  }
  const icons = { details: "inventory", sections: "category", branches: "branches" };
  return (
    <>
      <Filters
        strings={translations.itemAnalysisFilters}
        text={text}
        lists={lists}
        filters={filters}
        period={period}
        change={changeFilter}
        reset={() => {
          remember(null);
          update(emptyFilters);
        }}
      />
      {loading ? <LoadingState message={t("جارٍ التحميل…", "Loading…")}/> : error || (
        <>
          <Totals stats={stats} t={t} mixed={mixed} strings={translations.itemAnalysisTotals} />
          <section className={s.results}>
            <div className={s.resultNav + " " + ui.nav}>
              <div className={tabStyles.wrapper + " " + ui.tabs} role="group" aria-label={t("عرض النتائج", "Result view")}>
                {Object.entries(text.modes).map(([key, value]) => (
                  <button
                    key={key}
                    aria-pressed={mode === key}
                    className={mode === key ? tabStyles.active : ""}
                    onClick={() => {
                      remember(null);
                      update(filters, key);
                    }}
                  >
                    <Icon name={icons[key]} size={17} />
                    {value}
                  </button>
                ))}
              </div>
              {hasPermission("Comparison.Export") && (
                <div className={actionStyles.wrapper + " " + ui.exports}>
                  <button type="button" disabled={exporting || !rows.length} onClick={() => exportRows("excel")}>
                    <Icon name="reports" size={16} />
                    Excel
                  </button>
                  <PdfExportMenu
                    label={t("تصدير PDF", "Export PDF")}
                    disabled={exporting || !rows.length}
                    onExport={exportRows}
                  />
                </div>
              )}
            </div>
            <div className={s.resultHead}>
              <div className={s.head}>
                <div>
                  <h3>{scope.join(" / ") || t("جميع الفروع", "All branches")}</h3>
                  <p className={s.subtitle}>
                    {periodHint}
                    {mode === "details" && t(" • زر + لعرض الفروع.", " • Use + to view branches.")}
                  </p>
                </div>
                {previous && (
                  <div className={s.buttons}>
                    <button
                      onClick={() => {
                        update(previous.filters, previous.mode);
                        setExpanded(previous.expanded);
                        remember(null);
                      }}
                    >
                      {t("رجوع للملخص", "Back to summary")}
                    </button>
                  </div>
                )}
              </div>
            </div>
            <ReviewFilters
              rows={base}
              status={filters.status}
              text={text}
              change={(value) => changeFilter("status", value)}
              t={t}
              strings={translations.itemAnalysisReviewFilters}
            />
            {mode === "details" ? (
              <Details
                translations={translations}
                rows={items}
                page={Math.min(page, Math.max(0, Math.ceil(items.length / pageSize) - 1))}
                pageSize={pageSize}
                onPage={setPage}
                onPageSize={(value) => {
                  setPageSize(value);
                  setPage(0);
                }}
                t={t}
                text={text}
                canManage={data.canManage}
                reload={reload}
              />
            ) : (
              <Summary
                translations={translations}
                mode={mode}
                t={t}
                groups={groups}
                expanded={expanded}
                setExpanded={setExpanded}
                stats={stats}
                open={drill}
              />
            )}
          </section>
        </>
      )}
    </>
  );
}
