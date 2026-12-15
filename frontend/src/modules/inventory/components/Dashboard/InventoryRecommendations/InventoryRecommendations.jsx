import RecommendationPlan from "../RecommendationPlan/RecommendationPlan.jsx";
import RecommendationFindings from "../RecommendationFindings/RecommendationFindings.jsx";
import RecommendationTargets from "../RecommendationTargets/RecommendationTargets.jsx";
import {useId,useState} from 'react';
import {useLanguage} from '../../../../../context/useLanguage';
import {analysisPresentation} from './analysisPresentation';
import styles from './InventoryRecommendations.module.css';

const labels={
 ar:{title:'تحليل نتائج الجرد والتوصيات',intro:'خطة مختصرة لمعالجة الفروقات وتحسين إجراءات المستودعات.',show:'عرض التحليل والتوصيات',hide:'إخفاء التفاصيل',plan:'خطة المعالجة',warehouses:'مشاكل المستودعات',indicators:'حلول مؤشرات التدقيق',improvements:'الوقاية وتحسين العمل',targets:'أهداف التحسن',management:'المطلوب من الإدارة',owner:'الجهة المقترحة',completion:'دليل الإنجاز',finding:'الملاحظة',action:'الإجراء المطلوب',current:'الحالي',initial:'الهدف الأولي',later:'الهدف اللاحق',meaning:'دلالة النتائج',empty:'لا توجد توصيات إضافية ضمن الاختيار الحالي.',unavailable:'التحليل غير متاح لهذا النطاق.',steps:'إجراءات مقترحة',cases:'ملاحظات مستودعات'},
 en:{title:'Inventory analysis and recommendations',intro:'A focused plan to resolve discrepancies and improve warehouse operations.',show:'View analysis and recommendations',hide:'Hide details',plan:'Action plan',warehouses:'Warehouse findings',indicators:'Audit indicator solutions',improvements:'Prevention and improvement',targets:'Improvement targets',management:'Management decisions',owner:'Proposed owner',completion:'Completion evidence',finding:'Finding',action:'Required action',current:'Current',initial:'Initial target',later:'Later target',meaning:'What the results mean',empty:'No additional recommendations for this selection.',unavailable:'Analysis is unavailable for this scope.',steps:'Proposed actions',cases:'Warehouse findings'}
};
// Both dashboards consume the same report; only one selected section is rendered at a time.
export default function InventoryRecommendations({result}){
 const {language}=useLanguage(),ar=language!=='en',t=labels[ar?'ar':'en'],id=useId();
 const [expanded,setExpanded]=useState(false),[selected,setSelected]=useState('plan');
 const doc=result?.analysis?.[ar?'ar':'en'];
 if(!doc)return <section className={styles.panel} role="status">{t.unavailable}</section>;
 const {tabs,initial,warnings}=analysisPresentation(doc,ar);
 const active=tabs.find(s=>s.key===selected)??tabs.find(s=>s.key===initial);
 const planCount=tabs.find(s=>s.key==='plan')?.rows.length??0;
 const findingCount=tabs.find(s=>s.key==='warehouses')?.rows.length??0;
 return <section className={styles.panel} aria-label={t.title} dir={ar?'rtl':'ltr'}>
  <header className={styles.headerRow}><div className={styles.heading}><h3>{t.title}</h3><p>{t.intro}</p></div>
   <button type="button" className={styles.toggle} aria-expanded={expanded} aria-controls={`${id}-analysis`} onClick={()=>setExpanded(v=>!v)}>{expanded?t.hide:t.show}<span className={styles.chevron} aria-hidden="true"/></button></header>
  {!expanded&&<div className={styles.preview}>{planCount>0&&<span><bdi>{planCount}</bdi> {t.steps}</span>}{findingCount>0&&<span><bdi>{findingCount}</bdi> {t.cases}</span>}{!tabs.length&&<p>{t.empty}</p>}</div>}
  {warnings.length>0&&<div className={styles.warnings} role="status">{warnings.map((p,i)=><p key={i}>{p}</p>)}</div>}
  <div id={`${id}-analysis`} className={styles.body} hidden={!expanded}>
  {expanded&&<>{active?<>
   <nav className={styles.sectionList} aria-label={t.title}>{tabs.map(s=><button key={s.key} type="button" aria-pressed={active.key===s.key} aria-controls={`${id}-section`} onClick={()=>setSelected(s.key)}>{t[s.key]}</button>)}</nav>
   <section className={styles.section} id={`${id}-section`} aria-label={t[active.key]}><h4 className={styles.sectionTitle}>{t[active.key]}</h4>
    {active.key==='plan'&&<RecommendationPlan rows={active.rows} t={t}/>}
    {active.key==='warehouses'&&<RecommendationFindings rows={active.rows} t={t}/>}
    {active.key==='indicators'&&<RecommendationFindings rows={active.rows} t={t} indicators/>}
    {active.key==='targets'&&<RecommendationTargets rows={active.rows} t={t}/>}
    {active.key==='improvements'&&<ul className={styles.preventive}>{active.paragraphs.map((p,i)=>{const at=p.indexOf(':');return <li key={i}>{at>0?<><strong>{p.slice(0,at)}</strong><span>{p.slice(at+1).trim()}</span></>:p}</li>})}</ul>}
    {active.key==='management'&&<><ol className={styles.decisions}>{active.decisions.map((p,i)=><li key={i}>{p}</li>)}</ol>{active.paragraphs.length>0&&<div className={styles.insights}><h4>{t.meaning}</h4>{active.paragraphs.map((p,i)=><p key={i}>{p}</p>)}</div>}</>}
    {['warehouses','indicators','plan','targets'].includes(active.key)&&!active.rows.length&&active.paragraphs.map((p,i)=><p key={i}>{p}</p>)}
   </section>
  </>:<p>{t.empty}</p>}{doc.note&&<p className={styles.note}>{doc.note}</p>}</>}
  </div>
 </section>;
}
