import styles from "../ConsolidatedDashboard.module.css";

export const fmt = n => n == null ? "—" : Number(n).toLocaleString("en-US", {maximumFractionDigits:3});

export const compact = n => Number(n ?? 0).toLocaleString("en-US",{notation:"compact",maximumFractionDigits:1});

export const tone = n => n < 0 ? styles.negative : n > 0 ? styles.positive : "";
