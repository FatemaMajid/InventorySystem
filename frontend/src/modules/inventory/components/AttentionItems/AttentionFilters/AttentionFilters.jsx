import ClassificationReviewToggle from "../../ClassificationReviewToggle/ClassificationReviewToggle";
import MerchandiseTypeSelect from "../../MerchandiseTypeSelect/MerchandiseTypeSelect";
import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import styles from "./AttentionFilters.module.css";

function AttentionFilters({
  filters = {},
  onChange,
  onClear,
}) {
  const { translations, direction } = useLanguage();
  const t = translations.attentionItems;



  return (
    <section className={styles.wrapper} dir={direction}>
      <div className={styles.heading}>
        <Icon name="filter" size={18} />
        <span>{t.filters.title}</span>
      </div>

      <div className={styles.fields}>
        <label className={styles.field}>
          <span>{t.filters.search}</span>
          <div className={styles.inputWrapper}>
            <Icon name="search" size={17} />
            <input
              type="text"
              value={filters.itemCode || ""}
              onChange={(event) => onChange?.("itemCode", event.target.value)}
              placeholder={t.filters.search}
            />
          </div>
        </label>

        <label className={styles.field}>
          <span>{t.filters.attentionType}</span>
          <select
            value={filters.attentionType || "All"}
            onChange={(event) => onChange?.("attentionType", event.target.value)}
          >
            <option value="All">{t.filters.all}</option>
            <option value="NewlyCounted">{t.types.newlyCounted}</option>
            <option value="FullyDepleted">{t.types.fullyDepleted}</option>
            <option value="UnitNotDefined">{t.types.unitNotDefined}</option>
            <option value="PriceChanged">{t.types.priceChanged}</option>
            <option value="Doubled">{translations.consolidatedDashboard.doubled}</option>
            <option value="Offsetting">{translations.consolidatedDashboard.offsetting}</option>
          </select>
        </label>


        <label className={styles.field}>
          <span>{translations.dashboard.comparisonResults.merchandiseType}</span>
          <MerchandiseTypeSelect value={filters.merchandiseType} onChange={value => onChange?.("merchandiseType", value)} />
        </label>

        <div className={styles.actions}>
          <ClassificationReviewToggle
            value={filters.reviewOnly}
            onChange={value => onChange?.("reviewOnly", value)}
          />
          <button type="button" className={styles.clear} onClick={onClear}>
            {t.filters.clear}
          </button>
        </div>
      </div>
    </section>
  );
}

export default AttentionFilters;
