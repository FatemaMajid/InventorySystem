import { useEffect, useState } from "react";
import { useLanguage } from "../../../../../context/useLanguage";
import { getPotentialMatches } from "../../../services/dashboardService";
import Pagination from "../ComparisonResults/Pagination";
import styles from "./PotentialMatches.module.css";

const DEFAULT_SIZE = 10;
const fmt = (n) => Number(n ?? 0).toLocaleString("en-US",{maximumFractionDigits:2});

export function PotentialMatchesTable({rows = [], showLocation = false}) {
  const {translations,language} = useLanguage();
  const t = translations.dashboard.potentialMatches;
  return <div className={styles.scroller}><table className={styles.table}><thead><tr>
    {showLocation && <><th>{translations.consolidatedDashboard.branch}</th><th>{translations.consolidatedDashboard.store}</th></>}
    <th>{t.surplusCode}</th><th>{t.surplusName}</th><th>{t.surplusName} 2</th><th>{t.surplusQuantity}</th>
    <th>{t.deficitCode}</th><th>{t.deficitName}</th><th>{t.deficitName} 2</th><th>{t.deficitQuantity}</th>
    <th>{t.unit}</th><th>{t.gap}</th><th>{t.percent}</th>
  </tr></thead><tbody>{rows.map(item => <tr key={`${item.surplusDetailId}-${item.deficitDetailId}`}>
        {showLocation && <><td>{item.branchName || "—"}</td><td>{item.storeName || "—"}</td></>}
        <td><strong>{item.surplusItemCode}</strong></td>
        <td>{item.surplusItemName}</td><td>{item.surplusItemName2 ?? ""}</td>
        <td>{fmt(item.surplusQuantity)}</td>
        <td>{item.deficitItemCode}</td><td>{item.deficitItemName}</td><td>{item.deficitItemName2 ?? ""}</td><td>{fmt(item.deficitQuantity)}</td>
        <td>{language === "en" ? (item.unitNameEnglish || item.unitNameArabic) : item.unitNameArabic}</td>
        <td>{fmt(item.quantityGap)}</td><td><span className={`${styles.score} ${item.differencePercent <= 5 ? styles.strong : item.differencePercent <= 15 ? styles.medium : styles.possible}`}>{fmt(item.differencePercent)}%</span></td>
      </tr>)}</tbody></table></div>;
}

export function ReportPotentialMatches({rows = [], total = 0, loading, error, showLocation = false}) {
  const {translations} = useLanguage();
  const t = translations.dashboard.potentialMatches;
  return <section className={styles.panel} aria-label={t.title} aria-busy={loading}>
    <div className={styles.heading}><h3>{t.title}</h3></div>
    {loading ? <p className={styles.message}>{t.loading}</p> : error ? <p role="alert" className={styles.message}>{error}</p> : total === 0 ? <p className={styles.message}>{t.empty}</p> : <>
      <div className={styles.summary}><span>{t.total}: <strong>{fmt(total)}</strong></span></div>
      <PotentialMatchesTable rows={rows} showLocation={showLocation}/>
    </>}
  </section>;
}

export default function PotentialMatches({ sessionId }) {
  const [pageSize, setPageSize] = useState(DEFAULT_SIZE);
  return <PotentialMatchesContent key={sessionId ?? "none"} sessionId={sessionId}
    pageSize={pageSize} setPageSize={setPageSize} />;
}

function PotentialMatchesContent({ sessionId, pageSize, setPageSize }) {
  const { translations } = useLanguage();
  const t = translations.dashboard.potentialMatches;
  const [page, setPage] = useState(1);
  const [loaded, setLoaded] = useState(null);
  const requestKey = JSON.stringify([sessionId, page, pageSize]);
  const current = loaded?.key === requestKey ? loaded : null;
  const result = current?.result;
  const loading = Boolean(sessionId && !current);
  const error = Boolean(current?.error);

  useEffect(() => {
    if (!sessionId) return;
    let cancelled = false;
    getPotentialMatches(sessionId, page, pageSize)
      .then(response => {
        if (!cancelled) setLoaded({ key: requestKey, result: response?.data ?? response });
      })
      .catch(() => {
        if (!cancelled) setLoaded({ key: requestKey, error: true });
      });
    return () => { cancelled = true; };
  }, [sessionId, page, pageSize, requestKey]);

  const rows = result?.items ?? [];
  const total = Number(result?.totalCount ?? 0);
  const pages = Math.max(1,Math.ceil(total/pageSize));
  const changePage = (next) => setPage(next);
  return <section className={styles.panel} aria-label={t.title} aria-busy={loading}>
    <div className={styles.heading}><h3>{t.title}</h3></div>
    {loading ? <p className={styles.message}>{t.loading}</p> : error ? <p role="alert" className={styles.message}>{t.error}</p> : total === 0 ? <p className={styles.message}>{t.empty}</p> : <>
      <div className={styles.summary}><span>{t.total}: <strong>{fmt(total)}</strong></span></div>
      <PotentialMatchesTable rows={rows}/>
      <Pagination page={page} totalPages={pages} totalItems={total} pageSize={pageSize} onPageChange={changePage} pageSizeOptions={[10,20,25,50]} pageSizeLabel={t.pageSize} onPageSizeChange={next => { setPage(1);setPageSize(next); }} />
    </>}
  </section>;
}

