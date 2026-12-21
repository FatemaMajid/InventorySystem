import { useLanguage } from "../../../../context/useLanguage";
import styles from "./MerchandiseReviewNote.module.css";

export default function MerchandiseReviewNote({ reason }) {
  const { translations } = useLanguage();
  const t = translations.dashboard.comparisonResults;
  const message = {
    WinterCodeSummerName: t.merchandiseReviewWinterCode,
    SummerCodeWinterName: t.merchandiseReviewSummerCode,
    WinterCodeSummerCategory: t.merchandiseReviewWinterCodeCategory,
    SummerCodeWinterCategory: t.merchandiseReviewSummerCodeCategory,
    DepartmentCodeCategoryMismatch: t.merchandiseReviewCategory,
    DepartmentCodeNameMismatch: t.merchandiseReviewDepartment,
  }[reason];

  return message ? <span className={styles.note}>{message}</span> : null;
}
