import styles from "./RecommendationTargets.module.css";

export default function RecommendationTargets({rows,t}){
 return <div className={styles.targets}>{rows.map(([metric,current,initial,later],i)=><article className={styles.target} key={i}><h4>{metric}</h4><dl><div><dt>{t.current}</dt><dd><bdi>{current}</bdi></dd></div><div><dt>{t.initial}</dt><dd><bdi>{initial}</bdi></dd></div>{later!==initial&&<div><dt>{t.later}</dt><dd><bdi>{later}</bdi></dd></div>}</dl></article>)}</div>;
}
