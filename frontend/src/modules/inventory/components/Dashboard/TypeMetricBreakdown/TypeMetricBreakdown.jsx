import { useLanguage } from "../../../../../context/useLanguage";
import styles from "../ConsolidatedDashboard/ConsolidatedDashboard.module.css";
import { locationTypeMetrics } from "../ConsolidatedDashboard/combinedDashboardView.js";
import { fmt } from "../ConsolidatedDashboard/utils/formatters.js";

export default function TypeMetricBreakdown({row,fields,labels,t,money=false}){
    const {language}=useLanguage();
    return <table className={styles.tooltipBreakdown}>
        <thead>
            <tr>
                <th>
                    {t.type}
                </th>
                {labels.map((label,i)=><th key={i}>
                    {label}
                </th>)}
            </tr>
        </thead>
        <tbody>
            {locationTypeMetrics(row,fields).map(({type,values})=><tr key={type}>
                <th>
                    {type==='2'?t.annual:t.semi}
                </th>
                {values.map((v,i)=><td key={i}>
                    <bdi>
                        {v==null?'—':`${fmt(v)}${money?' IQD':''}`}
                    </bdi>
                </td>)}
            </tr>)}
        </tbody>
        {row?.byType?.length<2&&<caption>
            {language==='ar'?'— لا توجد بيانات لهذا النوع':'— No data for this type'}
        </caption>}
    </table>;
}
