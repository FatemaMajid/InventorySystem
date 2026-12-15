import styles from "./RecommendationFindings.module.css";

export default function RecommendationFindings({rows,t,indicators=false}){
 return <div className={styles.findings}>{rows.map((row,i)=>{
  const [title,countOrFinding,evidenceOrAction,action]=row;
  return <article className={styles.finding} key={i}><header><h4>{title}</h4>{indicators&&<bdi className={styles.count}>{countOrFinding}</bdi>}</header>
   <div className={styles.findingBody}><div><span className={styles.label}>{t.finding}</span><p>{indicators?evidenceOrAction:countOrFinding}</p></div><div className={styles.solution}><span className={styles.label}>{t.action}</span><p>{indicators?action:evidenceOrAction}</p></div></div>
  </article>;
 })}</div>;
}
