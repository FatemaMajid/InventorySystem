import styles from "./RecommendationPlan.module.css";

export default function RecommendationPlan({rows,t}){
 return <ol className={styles.plan}>{rows.map(([duration,action,owner,evidence],i)=><li className={styles.planRow} key={i}>
  <div className={styles.when}><span className={styles.step}>{i+1}</span><strong>{duration}</strong></div>
  <div className={styles.task}><p>{action}</p><dl className={styles.meta}><div><dt>{t.owner}</dt><dd>{owner}</dd></div><div><dt>{t.completion}</dt><dd>{evidence}</dd></div></dl></div>
 </li>)}</ol>;
}
