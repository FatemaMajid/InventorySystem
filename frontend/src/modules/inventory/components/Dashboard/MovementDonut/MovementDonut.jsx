import { useLanguage } from "../../../../../context/useLanguage";
import { movementBreakdown } from "./movementBreakdown";
import { useState, useRef } from "react";
import { fmt } from "../ConsolidatedDashboard/utils/formatters.js";
import sharedStyles from "../ConsolidatedDashboard/ConsolidatedDashboard.module.css";
import localStyles from "./MovementDonut.module.css";

import { ResponsiveContainer, PieChart, Pie, Cell } from "recharts";
import OutsideRingTooltip from "../OutsideRingTooltip/OutsideRingTooltip.jsx";
import TypeMetricBreakdown from "../TypeMetricBreakdown/TypeMetricBreakdown.jsx";

const styles = { ...sharedStyles, ...localStyles };

export default function MovementDonut({title,rows,name,t,money=false,combined=false}){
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
