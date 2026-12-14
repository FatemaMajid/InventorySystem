import { Fragment, useLayoutEffect } from "react";
import { createPortal } from "react-dom";
import { outsideRingPosition } from "./combinedDashboardView.js";
import WarehousePicker from "../../UI/BranchMultiSelect/WarehousePicker";
import TypeComparison from "./TypeComparison.jsx";
import { displayedResult, groupedLocationRows, locationTypeMetrics, cardMetric } from "./combinedDashboardView.js";
import InventoryRecommendations from "./InventoryRecommendations";
import { movementBreakdown } from "./movementBreakdown";
import PdfExportMenu from "../../UI/PdfExportMenu/PdfExportMenu";
import BranchMultiSelect from "../../UI/BranchMultiSelect/BranchMultiSelect";
import { consolidatedScope, consolidatedExportScope, singleBranch, inventoryTypes } from "../../../services/consolidatedScope";
import InventoryDataNotice from "../../UI/InventoryDataNotice/InventoryDataNotice";
import { realBranches } from "../../../services/locationOptions";
import { useNavigate } from "react-router-dom";
import { reportLink } from "../../../services/reportNavigation";
import { useEffect, useRef, useState } from "react";
import { BarChart, Bar, Cell, CartesianGrid, XAxis, YAxis, Tooltip, Legend, ResponsiveContainer, PieChart, Pie, ReferenceLine } from "recharts";
import { useLanguage } from "../../../context/LanguageContext";
import { getBranches } from "../../../services/branchService";
import { getStores } from "../../../services/storeService";
import { hasPermission } from "../../../services/permissionService";
import { getConsolidatedDashboard, exportConsolidatedDashboard } from "../../../services/dashboardService";
import KpiCard from "../KpiCard/KpiCard";
import FinancialSummary from "../FinancialSummary/FinancialSummary";
import InventoryQuantitySummary from "../InventoryQuantitySummary/InventoryQuantitySummary";
import styles from "./ConsolidatedDashboard.module.css";

const categories = ["increase", "decrease", "match", "newlyCounted", "fullyDepleted", "priceChanged", "unitNotDefined", "offsetting"];
const fmt = n => n == null ? "—" : Number(n).toLocaleString("en-US", {maximumFractionDigits:3});
const compact = n => Number(n ?? 0).toLocaleString("en-US",{notation:"compact",maximumFractionDigits:1});
const tone = n => n < 0 ? styles.negative : n > 0 ? styles.positive : "";
const config = {
    total:["totalItems","total"],increase:["increase","increase"],decrease:["decrease","decrease"],match:["tick","match"],newlyCounted:["plus","new"],fullyDepleted:["depleted","depleted"],priceChanged:["priceChange","price"],unitNotDefined:["changeUnit","unit"],offsetting:["inventory","total"]
};
function SelectField({label,value,onChange,options,disabled=false}) {
    return <label>{label}<select disabled={disabled} value={value} onChange={e=>onChange(e.target.value)}>{options.map(([v,l])=><option key={v} value={v}>{l}</option>)}</select></label>;
}
export function TotalsCard({data,t,status="All"}) {
    if(!data) return null;
    const zero = status === "FullyDepleted" || status === "BeforeOnly";
    const afterOnly = status === "AfterOnly";
    const count = [["count","count"]];
    const groups = zero || afterOnly
        ? [count, [["quantityTotal",zero?"quantityBefore":"quantityAfter"]], [[zero?"pb":"pa",zero?"priceSumBefore":"priceSumAfter"]], [[zero?"vb":"va",zero?"valueBefore":"valueAfter"]]]
        : [count, [["qb","quantityBefore"],["qa","quantityAfter"]], [["pb","priceSumBefore"],["pa","priceSumAfter"]], [["vb","valueBefore"],["va","valueAfter"]]];
    return <section className={styles.filteredTotals} aria-label={t.filteredDetails}>
        <header className={styles.totalsHeading}><strong>{t.filteredDetails}</strong></header>
        <div className={styles.totalsGrid}>{groups.map(group=><div className={styles.totalGroup} key={group[0][1]}>{group.map(([label,key])=><div className={styles.totalMetric} key={key}><span>{t[label]}</span><strong dir="ltr">{fmt(data[key])}{key.startsWith("value")||key.startsWith("price")?" IQD":""}</strong></div>)}</div>)}</div>
    </section>;
}
function TypeMetricBreakdown({row,fields,labels,t,money=false}){
    const {language}=useLanguage();
    return <table className={styles.tooltipBreakdown}><thead><tr><th>{t.type}</th>{labels.map((label,i)=><th key={i}>{label}</th>)}</tr></thead><tbody>{locationTypeMetrics(row,fields).map(({type,values})=><tr key={type}><th>{type==='2'?t.annual:t.semi}</th>{values.map((v,i)=><td key={i}><bdi>{v==null?'—':`${fmt(v)}${money?' IQD':''}`}</bdi></td>)}</tr>)}</tbody>{row?.byType?.length<2&&<caption>{language==='ar'?'— لا توجد بيانات لهذا النوع':'— No data for this type'}</caption>}</table>;
}
// Anchor the tooltip outside the ring, including when a legend value is hovered.
function OutsideRingTooltip({anchor,children,language}){
    const ref=useRef(null);
    useLayoutEffect(()=>{
        const node=ref.current,plot=anchor.current;
        if(!node||!plot)return;
        const place=()=>{
            const rect=plot.getBoundingClientRect();
            const next=outsideRingPosition(rect,node.offsetWidth,node.scrollHeight,window.innerWidth,window.innerHeight);
            Object.assign(node.style,{left:`${next.left}px`,top:`${next.top}px`,maxHeight:`${next.maxHeight}px`,visibility:'visible'});
        };
        place();window.addEventListener('resize',place);window.addEventListener('scroll',place,true);
        return()=>{window.removeEventListener('resize',place);window.removeEventListener('scroll',place,true);};
    },[anchor,children]);
    return createPortal(<div ref={ref} role="tooltip" className={`${styles.segmentTooltip} ${styles.outsideRingTooltip}`} dir={language==='ar'?'rtl':'ltr'}>{children}</div>,document.body);
}
function MovementDonut({title,rows,name,t,money=false,combined=false}){
    const {language,translations}=useLanguage();
    const labels=translations.inventoryRecommendations;
    const {locations,up,down,total,segments}=movementBreakdown(rows,money,name);
    const [active,setActive]=useState(null);
    const plotRef=useRef(null);
    const highlighted=segments.find(x=>x.id===active);
    const format=v=>fmt(v);
    const pct=v=>total?`${(100*v/total).toFixed(1)}%`:"0.0%";
    const directionLabel=d=>d==='up'?(money?t.vi:t.qi):(money?t.vl:t.qd);
    const movementFields=money?['valueIncrease','valueDecrease']:['quantityIncrease','quantityDecrease'];
    const inner=[{name:directionLabel('up'),value:up,color:'#427849'},{name:directionLabel('down'),value:down,color:'#B54B50'}].filter(x=>x.value>0);
    const selected=highlighted?.id.split("-")[1];
    const ringLabel=({cx,cy,midAngle,innerRadius,outerRadius,payload,percent})=>{if(!payload?.id||percent<0.035)return null;const a=-midAngle*Math.PI/180,r=(innerRadius+outerRadius)/2;return <text x={cx+r*Math.cos(a)} y={cy+r*Math.sin(a)} textAnchor="middle" dominantBaseline="central" fontSize="11" fontWeight="700" fill="#fff" stroke="#26352B" strokeWidth="0.5" paintOrder="stroke">{Number(payload.id.split("-")[1])+1}</text>;};
    return <article className={`${styles.panel} ${styles.movementPanel}`}><h3>{title}{money?' (IQD)':''}</h3>
        <div className={styles.movementTotals}>{[['up',up],['down',down]].map(([d,v])=><div key={d} data-direction={d}><span>{directionLabel(d)}</span><strong dir="ltr">{format(v)}</strong><b dir="ltr">{pct(v)}</b></div>)}</div>
        <div ref={plotRef} className={styles.breakdownPlot} dir="ltr">
            {total>0?<ResponsiveContainer width="100%" height="100%"><PieChart>
                <Pie data={inner} dataKey="value" nameKey="name" startAngle={90} endAngle={-270} innerRadius="51%" outerRadius="70%" stroke="none" isAnimationActive={false}>{inner.map(x=><Cell key={x.name} fill={x.color}/>)}</Pie>
                <Pie data={segments} dataKey="value" nameKey="location" startAngle={90} endAngle={-270} innerRadius="71%" outerRadius="93%" label={ringLabel} labelLine={false} isAnimationActive={false} onMouseEnter={x=>setActive(x.id??x.payload?.id)} onMouseLeave={()=>setActive(null)} onClick={x=>setActive(old=>old===(x.id??x.payload?.id)?null:(x.id??x.payload?.id))}>{segments.map(x=><Cell key={x.id} fill={x.color} stroke={x.border} strokeWidth={active===x.id?3:1.4} opacity={active&&active!==x.id?0.55:1}/>)}</Pie>

            </PieChart></ResponsiveContainer>:<div className={styles.emptyRing}/>}
            <div className={styles.donutCenter}><strong dir="ltr">{format(total)}</strong><span>{t.movementTotal}</span>{money&&<span>IQD</span>}</div>
            {highlighted&&<OutsideRingTooltip anchor={plotRef} language={language}><b>{highlighted.location}</b><span>{directionLabel(highlighted.direction)}</span><strong dir="ltr">{format(highlighted.value)} {money?'IQD':''} · {pct(highlighted.value)}</strong>{combined&&<TypeMetricBreakdown row={rows[Number(selected)]} fields={movementFields} labels={[directionLabel('up'),directionLabel('down')]} t={t} money={money}/>}</OutsideRingTooltip>}
        </div>
        <div className={styles.breakdownTable}><table><thead><tr><th>{labels.location}</th><th>{directionLabel('up')}</th><th>{directionLabel('down')}</th></tr></thead><tbody>{locations.map(r=><tr key={r.id} data-active={selected===String(r.id)}><th scope="row"><span className={styles.locationIndex}>{r.id+1}</span>{r.name}</th>{['up','down'].map(d=>{const segment=segments.find(x=>x.id===`${d}-${r.id}`);return <td key={d}><button type="button" disabled={!segment} onMouseEnter={()=>setActive(segment?.id??null)} onMouseLeave={()=>setActive(null)} onFocus={()=>setActive(segment?.id??null)} onBlur={()=>setActive(null)} onClick={()=>setActive(old=>old===segment?.id?null:segment?.id)}><span className={styles.segmentDot} style={{background:segment?.color??'transparent',borderColor:segment?.border??'transparent'}}/><strong dir="ltr">{format(r[d])}</strong><small dir="ltr">{pct(r[d])}</small></button></td>;})}</tr>)}</tbody></table></div>
    </article>;
}
function CategoryCards({result,t,onCardClick,typedResults}){
    const values={total:result.totals,...result.categories};
    const cards=["total",...categories.filter(k=>k!=="offsetting")].filter(k=>values[k]).map(k=>({id:k,key:k==="total"?"totalItems":k,label:t[k],icon:config[k][0],type:config[k][1],value:values[k].count}));
    cards.push({id:"quantity-before",key:"totalQuantityBefore",icon:"inventory",type:"total",value:result.totals.quantityBefore},
        {id:"quantity-after",key:"totalQuantityAfter",icon:"inventory",type:"total",value:result.totals.quantityAfter});
    return <KpiCard cards={cards.map(card=>typedResults?{...card,breakdown:typedResults.map(({type,result})=>({label:type==='2'?t.annual:t.semi,value:cardMetric(result,card)}))}:card)} onCardClick={onCardClick}/>;
}
function ComparisonChart({chart,t,difference=false,combined=false}){
    const {language}=useLanguage();
    const ordered=combined?chart:[...chart].sort((a,b)=>difference?Math.abs(b.difference)-Math.abs(a.difference):b.after-a.after);
    return <article className={styles.panel}><h3>{difference?t.differenceComparison:t.financialComparison}</h3><div className={styles.chartScroll} dir="ltr"><div style={{height:Math.max(220,chart.length*(combined?44:64)+65)}}><ResponsiveContainer width="100%" height="100%"><BarChart data={ordered} layout="vertical" margin={{top:8,right:24,left:8,bottom:8}} barGap={4} barCategoryGap="24%"><CartesianGrid strokeDasharray="3 3" horizontal={false} stroke="var(--color-border-light)"/><XAxis type="number" domain={difference?([min,max])=>{const bound=Math.max(Math.abs(min),Math.abs(max),1);return [-bound,bound];}:[0,"auto"]} tickFormatter={compact} tick={{fontSize:11,fill:"var(--color-text-secondary)"}}/><YAxis type="category" dataKey="name" width={145} tick={{fontSize:11,fill:"var(--color-text-secondary)"}}/><Tooltip formatter={v=>`${fmt(v)} IQD`} {...(combined?{content:({active,payload})=>{const row=payload?.[0]?.payload;return active&&row?<div className={styles.segmentTooltip} dir={language==='ar'?'rtl':'ltr'}><b>{row.name}</b>{difference?<strong dir="ltr">{fmt(row.difference)} IQD</strong>:<><span>{t.vb}: <bdi>{fmt(row.before)} IQD</bdi></span><span>{t.va}: <bdi>{fmt(row.after)} IQD</bdi></span></>}<TypeMetricBreakdown row={row} fields={difference?['valueDifference']:['valueBefore','valueAfter']} labels={difference?[t.vd]:[t.vb,t.va]} t={t} money/></div>:null;}}:{})}/>{difference?<ReferenceLine x={0} stroke="var(--color-text-secondary)" strokeWidth={1.5}/>:<Legend/>}{difference?<Bar dataKey="difference" name={t.vd} maxBarSize={24}>{ordered.map((x,i)=><Cell key={i} fill={x.difference<0?"var(--color-danger)":"var(--color-success)"}/>)}</Bar>:<><Bar dataKey="before" name={t.vb} fill="var(--color-primary-muted)" maxBarSize={20}/><Bar dataKey="after" name={t.va} fill="var(--color-primary)" maxBarSize={20}/></>}</BarChart></ResponsiveContainer></div></div></article>;
}
function ResultSection({result,type,branch,store,year,name,t,language,translations,combined,results}){
 const navigate=useNavigate();const [expanded,setExpanded]=useState([]);const [detailCard,setDetailCard]=useState(null);const dialog=useRef(null);const single=singleBranch(branch);const currentFilters=consolidatedScope(year,type,branch,store);
 const typeLabel=v=>v==='2'?t.annual:t.semi;
 const warehouses=result?.sessions??[];
 const baseRows=(single?warehouses:result?.branches)??[];
 const rows=combined?groupedLocationRows(result,results,!!single):baseRows;
 const chartRows=rows;
 const locationName=x=>name(x,single?"store":"branch");
 const chart=chartRows.map(x=>({name:locationName(x),before:x.totals.valueBefore,after:x.totals.valueAfter,difference:x.totals.valueDifference,byType:x.byType}));
 const totals=result?.totals;const columns=["quantityBefore","quantityAfter","quantityIncrease","quantityDecrease","valueBefore","valueAfter","valueDifference"];
 const canDrill=hasPermission("Report.View")&&hasPermission("Comparison.View");
 useEffect(()=>{if(detailCard&&dialog.current&&!dialog.current.open)dialog.current.showModal();},[detailCard]);
 const closeDetails=()=>{dialog.current?.close();setDetailCard(null);};
 const openReport=(card,selectedType)=>{closeDetails();navigate(reportLink(card,{mode:"combined",...consolidatedScope(year,selectedType,branch,store)}));};
 const typeCell=x=>combined&&<td className={styles.typeCell}><span className={styles.countType} data-type={x.inventoryType??'both'}>{x.inventoryType?typeLabel(x.inventoryType):language==='ar'?'النوعان معاً':'Both types'}</span></td>;
 return <>{!result?.sessionCount?<div className={styles.empty}>{t.empty}</div>:<>
            <InventoryDataNotice sessions={result.sessions ?? []}/>
            <CategoryCards result={result} t={t} typedResults={combined?results:null} onCardClick={canDrill?card=>combined?setDetailCard(card):navigate(reportLink(card,{mode:"combined",...currentFilters})):undefined}/>
            {combined&&detailCard&&<dialog ref={dialog} className={styles.typeDialog} aria-labelledby="count-type-dialog-title" onClose={()=>setDetailCard(null)}><h3 id="count-type-dialog-title">{detailCard.label??translations.dashboard.kpiCards[detailCard.key]??detailCard.key}</h3><p>{language==='ar'?'اختر نوع الجرد لعرض تفاصيل الأصناف':'Choose an inventory type to view item details'}</p><div className={styles.detailChoices}>{results.map(({type,result:r})=><button type="button" key={type} disabled={!r?.sessionCount} onClick={()=>openReport(detailCard,type)}><span>{typeLabel(type)}</span><strong dir="ltr">{fmt(cardMetric(r,detailCard))}</strong><span>{language==='ar'?'عرض التفاصيل':'View details'}</span></button>)}</div><button className={styles.closeDialog} type="button" onClick={closeDetails}>{language==='ar'?'إغلاق':'Close'}</button></dialog>}
            <article className={styles.panel}><h3>{t.additionalIndicators}</h3><div className={styles.scroll}><table><thead><tr>{[t.comparison,...(combined?[t.type]:[]),t.count,t.qb,t.qa,t.qi,t.qd,t.vb,t.va].map((label,i)=><th key={i}>{label}</th>)}</tr></thead><tbody>{["offsetting","doubled"].flatMap(key=>(combined?results:[{type,result}]).map(({type:kind,result:r})=>{const data=r?.categories?.[key];return r?.sessionCount&&data?<tr key={`${key}:${kind}`}><th scope="row">{t[key]}</th>{typeCell({inventoryType:kind})}{["count","quantityBefore","quantityAfter","quantityIncrease","quantityDecrease","valueBefore","valueAfter"].map(field=><td key={field}>{fmt(data[field])}</td>)}</tr>:null;}))}</tbody></table></div></article>
            <InventoryQuantitySummary totalQuantityBefore={totals.quantityBefore} totalQuantityAfter={totals.quantityAfter} quantityDifference={totals.quantityDifference} quantityIncrease={totals.quantityIncrease} quantityDecrease={totals.quantityDecrease}/>
            <FinancialSummary consolidated totalValueBefore={totals.valueBefore} totalValueAfter={totals.valueAfter} totalDifference={totals.valueDifference} differencePercentage={totals.differencePercentage}/>
            <div className={styles.charts}><MovementDonut title={t.quantityMovement} rows={chartRows} name={locationName} t={t} combined={combined}/><MovementDonut title={t.valueMovement} rows={chartRows} name={locationName} t={t} money combined={combined}/></div>
            <div className={styles.charts}><ComparisonChart chart={chart} t={t} combined={combined}/><ComparisonChart chart={chart} t={t} difference combined={combined}/></div>
            <article className={styles.panel}><h3>{t.comparison} — {single?t.store:t.branch}</h3><div className={styles.scroll}><table><thead><tr>{[single?t.store:t.branch,...(combined?[t.type]:[]),t.qb,t.qa,t.qi,t.qd,t.vb,t.va,t.vd].map((x,i)=><th key={i}>{x}</th>)}</tr></thead><tbody>{rows.map(x=>{
                const children=combined?x.byType:single?[]:warehouses.filter(s=>s.branchId===x.branchId);
                const rowKey=x.id??x.branchId,open=expanded.includes(rowKey),label=locationName(x);
                const cells=r=>columns.map(k=><td key={k} className={k==="valueDifference"?tone(r.totals[k]):undefined}><bdi>{fmt(r.totals[k])}</bdi></td>);
                return <Fragment key={rowKey}><tr><th scope="row">{children.length>0?<button type="button" className={styles.expandBranch} aria-expanded={open} aria-label={`${open?translations.inventoryRecommendations.collapse:translations.inventoryRecommendations.expand}: ${label}`} onClick={()=>setExpanded(old=>open?old.filter(id=>id!==rowKey):[...old,rowKey])}><span aria-hidden="true">{open?"▾":language==="ar"?"◂":"▸"}</span>{label}</button>:label}</th>{typeCell(combined&&children.length===1?children[0]:x)}{cells(x)}</tr>
                {open&&children.map(s=>combined?<Fragment key={s.id}><tr className={styles.typeSubtotal}><th scope="row">{single?label:language==='ar'?'إجمالي النوع':'Type subtotal'}</th>{typeCell(s)}{cells(s)}</tr>{s.warehouses.map(w=><tr key={w.id} className={styles.warehouseRow}><th scope="row">↳ {name(w,"store")}</th>{typeCell(s)}{cells(w)}</tr>)}</Fragment>:<tr key={s.id} className={styles.warehouseRow}><th scope="row">↳ {name(s,"store")}</th>{cells(s)}</tr>)}
                </Fragment>;
            })}</tbody><tfoot><tr><th colSpan={combined?2:1}>{t.total}</th>{columns.map(k=><th key={k} className={k==="valueDifference"?tone(totals[k]):undefined}><bdi>{fmt(totals[k])}</bdi></th>)}</tr></tfoot></table></div></article>
            {combined&&<TypeComparison annual={results.find(x=>x.type==='2')?.result} semi={results.find(x=>x.type==='1')?.result} t={t} ar={language==='ar'}/>}
            <InventoryRecommendations result={result}/>
</>}</>;
}
export default function ConsolidatedDashboard(){
 const {translations,language}=useLanguage(),t=translations.consolidatedDashboard;
 const [year,setYear]=useState(String(new Date().getFullYear())),[typeSelection,setTypeSelection]=useState('2'),[branch,setBranch]=useState(''),[store,setStore]=useState('');
 const selectedTypes=inventoryTypes(typeSelection);
 const [locations,setLocations]=useState({branches:[],stores:[]}),[locationError,setLocationError]=useState(false),[results,setResults]=useState([]),[loadedKey,setLoadedKey]=useState(''),[error,setError]=useState(false),[revision,setRevision]=useState(0),[exporting,setExporting]=useState(''),[exportError,setExportError]=useState(false);
 const [combinedAnalysis,setCombinedAnalysis]=useState(null);
 const requestKey=JSON.stringify([year,typeSelection,branch,store,revision]),pending=loadedKey!==requestKey;
 useEffect(()=>{let live=true;setLocationError(false);Promise.all([getBranches(),getStores()]).then(([b,s])=>{if(live)setLocations({branches:Array.isArray(b?.data??b)?(b?.data??b):[],stores:Array.isArray(s?.data??s)?(s?.data??s):[]});}).catch(()=>{if(live)setLocationError(true);});return()=>{live=false;};},[revision]);
 useEffect(()=>{let live=true;setError(false);setExportError(false);Promise.all([Promise.all(inventoryTypes(typeSelection).map(async type=>({type,result:await getConsolidatedDashboard(consolidatedScope(year,type,branch,store)).then(r=>r?.data??r)}))),inventoryTypes(typeSelection).length>1?getConsolidatedDashboard(consolidatedExportScope(year,typeSelection,branch,store)).then(r=>r?.data??r):Promise.resolve(null)]).then(([r,combined])=>{if(live){setResults(r);setCombinedAnalysis(combined);setLoadedKey(requestKey);}}).catch(()=>{if(live){setError(true);setLoadedKey(requestKey);}});return()=>{live=false;};},[year,typeSelection,branch,store,revision,requestKey]);
 const name=(x,p)=>(language==="en"?x[`${p}NameEnglish`]:x[`${p}NameArabic`]??x[`${p}Name`])||x[`${p}NameArabic`]||x[`${p}Name`]||x[`${p}NameEnglish`]||String(x.id??x.branchId);
 const branches=realBranches(locations.branches).sort((a,b)=>String(a.branchCode).localeCompare(String(b.branchCode),"en",{numeric:true}));
 const display=displayedResult(results,combinedAnalysis,selectedTypes);
 const canExport=!pending&&!error&&!!display.result?.sessionCount;
 async function download(format){if(exporting||!canExport)return;setExporting(format);setExportError(false);try{await exportConsolidatedDashboard(consolidatedExportScope(year,typeSelection,branch,store),format,language);}catch{setExportError(true);}finally{setExporting('');}}
 return <main className={styles.root}><section className={styles.panel}><div className={styles.heading}><h2>{t.consolidated}</h2>{hasPermission("Dashboard.Export")&&<div className={styles.actions}><button type="button" disabled={!!exporting||!canExport} onClick={()=>download('excel')}>{t.excel}</button><PdfExportMenu label={t.pdf} disabled={!!exporting||!canExport} onExport={download} recommendations/></div>}</div><div className={styles.filters}>
 <SelectField label={t.year} value={year} onChange={setYear} options={Array.from({length:30},(_,i)=>{const y=String(new Date().getFullYear()-i);return [y,y];})}/>
 <BranchMultiSelect label={t.type} allLabel={language==='ar'?'جميع أنواع الجرد':'All inventory types'} value={typeSelection} onChange={setTypeSelection} options={[["2",t.annual],["1",t.semi]]}/>
 <BranchMultiSelect value={branch} onChange={v=>{setBranch(v);setStore('');}} options={branches.map(x=>[String(x.id),name(x,'branch')])}/>
 <WarehousePicker value={store} onChange={setStore} branch={branch} locations={locations} name={name}/></div>
 {!pending&&!error&&<div className={styles.meta}><span>{t.sessions}: <strong>{fmt(display.result?.sessionCount??0)}</strong></span>{display.combined&&results.map(({type,result})=><span className={styles.countType} data-type={type} key={type}>{type==='2'?t.annual:t.semi}: <strong>{fmt(result?.sessionCount??0)}</strong></span>)}{display.combined&&<span>{language==='ar'?'النتائج المجمعة للجردين، وليست رصيداً بتاريخ واحد.':'Combined count results, not stock at a single date.'}</span>}</div>}
 {locationError&&<p role="alert" className={styles.note}>{t.error} — {t.branch} / {t.store}</p>}{exportError&&<p role="alert" className={styles.note}>{t.exportError}</p>}</section>
 {pending?<div className={styles.empty} role="status">{t.loading}</div>:error?<div className={styles.empty} role="alert">{t.error}<button onClick={()=>setRevision(n=>n+1)}>{t.retry}</button></div>:<>

 <ResultSection key={requestKey} {...{branch,store,year,name,t,language,translations,results}} {...display}/>
 </>}

 </main>;
}
