import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import styles from "./ReportOverview.module.css";

const core = [["increase","Increase"],["decrease","Decrease"],["match","Match"],["newlyCounted","NewlyCounted"],["fullyDepleted","FullyDepleted"]];
const indicators = [["priceChanged","PriceChanged"],["unitNotDefined","UnitNotDefined"],["offsetting","Offsetting"],["doubled","Doubled"]];
const fields = ["count","quantityBefore","quantityAfter","priceSumBefore","priceSumAfter","valueBefore","valueAfter"];
const format = value => value == null ? "—" : Number(value).toLocaleString("en-US", {maximumFractionDigits: 2});

function ReportOverview({data, loading=false, onStatusSelect}) {
  const {translations,direction,language} = useLanguage();
  const t=translations.reports;
  const c=translations.consolidatedDashboard;
  if (loading || !data) return null;
  const categories=data.categoryTotals ?? {};
  const total=Number(data.summary?.totalItems ?? 0);
  const statuses=Object.fromEntries((data.statuses ?? []).map(x=>[x.status,x]));
  const topDifferences=data.topValueDifferences ?? [];
  const label=key=>translations.dashboard.kpiCards[key] || c[key];
  const renderTable=(rows,additional=false)=> <div className={styles.scroller}><table className={styles.metrics}><thead><tr>
    {[t.statusOverview.title,c.count,c.qb,c.qa,c.pb,c.pa,c.vb,c.va,t.statusOverview.percentage].map((heading,i)=><th key={i} scope="col">{heading}</th>)}
  </tr></thead><tbody>{rows.map(([key,status])=>{
    const row=categories[key] ?? {count:statuses[status]?.count};
    const percentage=row.count == null ? "—" : `${(total ? Number(row.count)/total*100 : 0).toFixed(2)}%`;
    return <tr key={key}><th scope="row"><button type="button" className={styles.statusButton} onClick={()=>onStatusSelect?.(status)}>{label(key)}</button></th>{fields.map(field=><td key={field}>{format(row[field])}</td>)}<td dir="ltr">{percentage}</td></tr>;
  })}</tbody>{!additional && <tfoot><tr><th scope="row">{c.total}</th><td>{format(total)}</td><td>{format(data.inventoryQuantity?.totalQuantityBefore)}</td><td>{format(data.inventoryQuantity?.totalQuantityAfter)}</td>{["priceSumBefore","priceSumAfter"].map(field=><td key={field}>{core.every(([key])=>categories[key]?.[field]!=null) && core.reduce((n,[key])=>n+Number(categories[key].count),0)===total ? format(core.reduce((n,[key])=>n+Number(categories[key][field]),0)) : "—"}</td>)}<td>{format(data.financial?.totalValueBefore)}</td><td>{format(data.financial?.totalValueAfter)}</td><td>{total ? "100%" : "0%"}</td></tr></tfoot>}</table></div>;
  return <section className={styles.grid} dir={direction}>
    <article className={styles.card}><div className={styles.cardHeader}><div><h2>{t.statusOverview.title}</h2><p>{t.statusOverview.description}</p></div><Icon name="comparison" size={20}/></div>{renderTable(core)}{core.reduce((n,[,status])=>n+Number(statuses[status]?.count??0),0)!==total && <p className={styles.note}>{t.statusOverview.unclassified}: {format(total-core.reduce((n,[,status])=>n+Number(statuses[status]?.count??0),0))}</p>}</article>
    <article className={styles.card}><div className={styles.cardHeader}><div><h2>{c.additionalIndicators}</h2><p>{translations.attentionItems.uniqueNote}</p></div><Icon name="attention" size={20}/></div>{renderTable(indicators,true)}<p className={styles.note}>{c.pairCount}: {format(data.offsettingPairCount)}</p></article>
    <article className={styles.card}><div className={styles.cardHeader}><div><h2>{t.topDifferences.title}</h2><p>{t.topDifferences.description}</p></div><Icon name="priceChange" size={20}/></div>
      <div className={styles.differenceList}>{topDifferences.length===0 ? <span className={styles.empty}>{t.topDifferences.empty}</span> : topDifferences.map((item,index)=><div key={`${item.itemCode}-${index}`} className={styles.differenceRow}><div><strong>{item.itemCode}</strong><span>{item.itemName || "—"}</span>{item.branchName && <span>{(language==="en"?item.branchNameEnglish:item.branchName)||item.branchName} / {(language==="en"?item.storeNameEnglish:item.storeName)||item.storeName}</span>}</div><b dir="ltr" className={item.valueDifference<0?styles.negative:styles.positive}>{format(item.valueDifference)}</b></div>)}</div>
    </article>
  </section>;
}
export default ReportOverview;
