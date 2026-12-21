import { useLanguage } from "../../../../../context/useLanguage";
import PdfExportMenu from "../../../../../components/UI/PdfExportMenu/PdfExportMenu";
import Icon from "../../../../../components/UI/Icon/Icon";

import styles from "./ReportActions.module.css";

function ReportActions({ loading = false, onExport, recommendations = false, filteredComparison = false }) {
  const { translations, direction } = useLanguage();
  const t = translations.reports.actions;

  return (
    <div className={styles.wrapper} dir={direction}>
      <button type="button" disabled={loading} onClick={() => onExport?.("excel")}>
        <Icon name="reports" size={17} />
        <span>{t.excel}</span>
      </button>

      <PdfExportMenu
        label={t.pdf}
        disabled={loading}
        onExport={onExport}
        recommendations={recommendations}
        filteredComparison={filteredComparison}
      />

      <button type="button" disabled={loading} onClick={() => window.print()}>
        <Icon name="eye" size={17} />
        <span>{t.print}</span>
      </button>
    </div>
  );
}

export default ReportActions;
