import { useEffect, useId, useRef, useState } from "react";
import { useLanguage } from "../../../context/useLanguage";
import Icon from "../Icon/Icon";
import { nextSelection } from "./selection.js";
import styles from "./BranchMultiSelect.module.css";
export default function BranchMultiSelect({value,onChange,options,label,allLabel,selectedLabel,single=false,disabled=false,allowClear=false,hideLabel=false,searchable=false,searchPlaceholder="Search...",maxVisible=200,wideMenu=false}) {
 const {translations,language}=useLanguage(),t=translations.consolidatedDashboard;
 const ref=useRef(null), id=useId(); const [choosing,setChoosing]=useState(false); const [search,setSearch]=useState("");
 const ids=options.map(([v])=>String(v));
 const selected=String(value??"").split(",").filter(v=>ids.includes(v));
 const all=allLabel??t.allBranches, isAll=!single&&!choosing&&!selected.length;
 const names=selected.map(v=>options.find(([k])=>String(k)===v)?.[1]??v);
 const matching=searchable?options.filter(([v,n])=>(String(v)+" "+String(n)).toLocaleLowerCase().includes(search.trim().toLocaleLowerCase())):options;
 const visible=searchable?matching.slice(0,maxVisible):matching;
 const title=choosing?(language==='ar'?'اختر من القائمة':'Select options'):isAll||!names.length?all:names.length===1?names[0]:`${selectedLabel??(language==='ar'?'المحدد':'Selected')}: ${names.length}`;
 useEffect(()=>{const close=e=>{if(ref.current&&!ref.current.contains(e.target)){ref.current.open=false;setSearch("");}};document.addEventListener('pointerdown',close);return()=>document.removeEventListener('pointerdown',close);},[]);
 function toggle(v){if(single){onChange(v);ref.current.open=false;return;}const next=nextSelection(ids,selected,v,isAll,choosing);setChoosing(next.choosing);if(next.value!==undefined)onChange(next.value);}

 return <div className={`${styles.field} ${hideLabel?styles.inline:''}`}>{!hideLabel&&<span id={id}>{label??t.branch}</span>}<details ref={ref} className={`${styles.menu} ${wideMenu?styles.wideMenu:""}`} onToggle={e=>{if(!e.currentTarget.open){setChoosing(false);setSearch("");}}} onKeyDown={e=>{if(e.key==='Escape')ref.current.open=false;}}><summary aria-label={hideLabel?(label??t.branch):undefined} aria-labelledby={hideLabel?undefined:id} aria-disabled={disabled} onClick={e=>{if(disabled)e.preventDefault();}} title={names.join(' / ')}><span>{title}</span><Icon name="chevronDown" size={16}/></summary><div className={styles.options}>{searchable&&<div className={styles.optionSearch}><input type="search" value={search} placeholder={searchPlaceholder} aria-label={searchPlaceholder} onChange={e=>setSearch(e.target.value)}/></div>}{(!single||allowClear)&&<label><input type={single?'radio':'checkbox'} checked={single?!selected.length:isAll} onChange={()=>{if(!single&&isAll){setChoosing(true);return;}setChoosing(false);onChange('');if(single)ref.current.open=false;}}/>{all}</label>}{visible.map(([raw,name])=>{const v=String(raw);return <label key={v}><input type={single?'radio':'checkbox'} checked={!choosing&&!isAll&&selected.includes(v)} onChange={()=>toggle(v)}/><span>{name}</span></label>;})}</div></details></div>;
}
