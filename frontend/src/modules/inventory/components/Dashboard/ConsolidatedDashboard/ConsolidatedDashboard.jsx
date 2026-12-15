import { useLanguage } from "../../../../../context/useLanguage";
import { useState, useEffect } from "react";
import { inventoryTypes, consolidatedScope, consolidatedExportScope } from "../../../services/consolidatedScope";
import { getBranches } from "../../../../../services/branchService";
import { getStores } from "../../../../../services/storeService";
import { getConsolidatedDashboard, exportConsolidatedDashboard } from "../../../services/dashboardService";
import { realBranches } from "../../../../../services/locationOptions";
import { displayedResult } from "./combinedDashboardView.js";
import styles from "./ConsolidatedDashboard.module.css";
import { hasPermission } from "../../../../../services/permissionService";
import PdfExportMenu from "../../../../../components/UI/PdfExportMenu/PdfExportMenu";
import SelectField from "../SelectField/SelectField.jsx";
import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import WarehousePicker from "../../../../../components/UI/BranchMultiSelect/WarehousePicker";
import { fmt } from "./utils/formatters.js";
import ResultSection from "../ResultSection/ResultSection.jsx";

export default function ConsolidatedDashboard(){
 const {translations,language}=useLanguage(),t=translations.consolidatedDashboard;
 const [year,setYear]=useState(String(new Date().getFullYear())),[typeSelection,setTypeSelection]=useState('2'),[branch,setBranch]=useState(''),[store,setStore]=useState('');
 const selectedTypes=inventoryTypes(typeSelection);
 const [locationState, setLocationState] = useState({ locations: { branches: [], stores: [] } });
 const [loaded, setLoaded] = useState(null);
 const [revision, setRevision] = useState(0);
 const [exporting, setExporting] = useState('');
 const [exportFailure, setExportFailure] = useState(null);
 const requestKey = JSON.stringify([year, typeSelection, branch, store, revision]);
 const pending = loaded?.key !== requestKey;
 const error = !pending && Boolean(loaded?.error);
 const results = !pending ? loaded?.results ?? [] : [];
 const combinedAnalysis = !pending ? loaded?.combinedAnalysis ?? null : null;
 const locations = locationState.locations;
 const locationError = locationState.revision === revision && Boolean(locationState.error);
 const exportError = exportFailure === requestKey;

 useEffect(() => {
   let live = true;
   Promise.all([getBranches(), getStores()])
     .then(([b, s]) => {
       if (!live) return;
       setLocationState({
         revision,
         locations: {
           branches: Array.isArray(b?.data ?? b) ? (b?.data ?? b) : [],
           stores: Array.isArray(s?.data ?? s) ? (s?.data ?? s) : [],
         },
       });
     })
     .catch(() => {
       if (live) setLocationState(previous => ({ ...previous, revision, error: true }));
     });
   return () => { live = false; };
 }, [revision]);

 useEffect(() => {
   let live = true;
   const types = inventoryTypes(typeSelection);
   Promise.all([
     Promise.all(types.map(async type => ({
       type,
       result: await getConsolidatedDashboard(consolidatedScope(year,type,branch,store)).then(r => r?.data ?? r),
     }))),
     types.length > 1
       ? getConsolidatedDashboard(consolidatedExportScope(year,typeSelection,branch,store)).then(r => r?.data ?? r)
       : Promise.resolve(null),
   ]).then(([results, combinedAnalysis]) => {
     if (live) setLoaded({ key: requestKey, results, combinedAnalysis });
   }).catch(() => {
     if (live) setLoaded({ key: requestKey, error: true });
   });
   return () => { live = false; };
 }, [year, typeSelection, branch, store, revision, requestKey]);

 const name=(x,p)=>(language==="en"?x[`${p}NameEnglish`]:x[`${p}NameArabic`]??x[`${p}Name`])||x[`${p}NameArabic`]||x[`${p}Name`]||x[`${p}NameEnglish`]||String(x.id??x.branchId);
 const branches=realBranches(locations.branches).sort((a,b)=>String(a.branchCode).localeCompare(String(b.branchCode),"en",{numeric:true}));
 const display=displayedResult(results,combinedAnalysis,selectedTypes);
 const canExport=!pending&&!error&&!!display.result?.sessionCount;
 async function download(format){if(exporting||!canExport)return;setExporting(format);setExportFailure(null);try{await exportConsolidatedDashboard(consolidatedExportScope(year,typeSelection,branch,store),format,language);}catch{setExportFailure(requestKey);}finally{setExporting('');}}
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
