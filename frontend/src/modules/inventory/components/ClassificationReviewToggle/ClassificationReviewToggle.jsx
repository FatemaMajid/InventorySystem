import { useLanguage } from "../../../../context/useLanguage";
import Icon from "../../../../components/UI/Icon/Icon";
import styles from "./ClassificationReviewToggle.module.css";

export default function ClassificationReviewToggle({ value = false, onChange }) {
  const { translations } = useLanguage();
  const t = translations.dashboard.comparisonResults;

  return (
    <button
      type="button"
      className={styles.toggle}
      aria-pressed={value}
      title={t.classificationReviewRequired}
      onClick={() => onChange?.(!value)}
    >
      <Icon name={value ? "tick" : "attention"} size={15} />
      <span>{t.classificationReviewShort}</span>
    </button>
  );
}
