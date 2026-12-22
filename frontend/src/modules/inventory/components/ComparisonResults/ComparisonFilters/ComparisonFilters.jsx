import CatalogMultiSelect from "../CatalogMultiSelect/CatalogMultiSelect";
import ClassificationReviewToggle from "../../ClassificationReviewToggle/ClassificationReviewToggle";
import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";

import comparisonStyles from "./ComparisonFilters.module.css";
import reportStyles from "./ReportsToolbar.module.css";

function ComparisonFilters({
  filters = {},
  showQuantitySort = false,
  units = [],
  hasItemsWithoutUnit = false,
  onChange,
  onClear,
}) {
  const { translations, direction } = useLanguage();
  const styles = showQuantitySort ? reportStyles : comparisonStyles;
  const t = translations.dashboard.comparisonResults;
  const sorting = t.sorting;
  const sortOptions = [
    ["default", sorting.default],
    ["QuantityBefore", sorting.QuantityBefore],
    ["QuantityAfter", sorting.QuantityAfter],
    ["Difference", sorting.Difference],
    ["ConsumerPriceBefore", sorting.ConsumerPriceBefore],
    ["ConsumerPriceAfter", sorting.ConsumerPriceAfter],
    ["ConsumerPriceDifference", sorting.ConsumerPriceDifference],
    ["DifferencePercentage", sorting.DifferencePercentage],
    ["BeforeValue", sorting.BeforeValue],
    ["AfterValue", sorting.AfterValue],
    ["ValueDifference", sorting.ValueDifference],
  ];

  return (
    <section className={styles.wrapper} dir={direction}>
      <div className={styles.fields}>
        <label className={styles.field}>
          <span className={styles.fieldLabel}>{t.search}</span>
          <div className={styles.search}>
            <Icon name="search" size={18} />
            <input
              type="search"
              value={filters.search || ""}
              onChange={event => onChange?.("search", event.target.value)}
              placeholder={t.holder || t.searchPlaceholder}
            />
          </div>
        </label>

        <label className={styles.field}>
          <span className={styles.fieldLabel}>{t.status}</span>
          <select
            value={filters.status || "All"}
            onChange={event => onChange?.("status", event.target.value)}
            aria-label={t.status}
          >
            <option value="All">{t.all}</option>
            <option value="Increase">{t.statuses?.increase}</option>
            <option value="Decrease">{t.statuses?.decrease}</option>
            <option value="NoDifference">{t.statuses?.noDifference}</option>
            <option value="PriceChanged">{t.statuses?.priceChanged}</option>
            <option value="Offsetting">{translations.consolidatedDashboard.offsetting}</option>
            <option value="Doubled">{translations.consolidatedDashboard.doubled}</option>
            <option value="AfterOnly">{t.statuses?.afterOnly}</option>
            <option value="FullyDepleted">{translations.consolidatedDashboard.fullyDepleted}</option>
          </select>
        </label>

        <label className={styles.field}>
          <span className={styles.fieldLabel}>{t.unit}</span>
          <select
            value={filters.unit || "All"}
            onChange={event => onChange?.("unit", event.target.value)}
            aria-label={t.unit}
          >
            <option value="All">{t.all}</option>
            {hasItemsWithoutUnit && <option value="WithoutUnit">{t.withoutUnit}</option>}
            {units.map(unit => (
              <option key={unit.unitId} value={String(unit.unitId)}>
                {direction === "ltr"
                  ? (unit.unitNameEnglish || unit.unitNameArabic)
                  : unit.unitNameArabic}
              </option>
            ))}
          </select>
        </label>

        {showQuantitySort && (
          <CatalogMultiSelect
            value={filters.catalogSelection || ""}
            onChange={value => onChange?.("catalogSelection", value)}
          />
        )}

        {showQuantitySort && (
          <div className={styles.field}>
            <span className={styles.fieldLabel}>{sorting.sortBy}</span>
            <div className={styles.sortControls}>
              <select
                aria-label={sorting.sortBy}
                value={filters.sortField || "default"}
                onChange={event => onChange?.("sortField", event.target.value)}
              >
                {sortOptions.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>
              <button
                type="button"
                className={styles.sortDirection}
                aria-label={sorting.toggleSortDirection}
                title={(filters.sortDirection || "desc") === "desc" ? sorting.descending : sorting.ascending}
                onClick={() => onChange?.("sortDirection", (filters.sortDirection || "desc") === "desc" ? "asc" : "desc")}
              >
                {(filters.sortDirection || "desc") === "desc" ? "↓" : "↑"}
              </button>
            </div>
          </div>
        )}
      </div>

      <div className={styles.actions}>
        <ClassificationReviewToggle
          value={filters.reviewOnly}
          onChange={value => onChange?.("reviewOnly", value)}
        />
        <button type="button" className={styles.clear} onClick={onClear}>
          <Icon name="refresh" size={16} />
          <span>{t.clear}</span>
        </button>
      </div>
    </section>
  );
}

export default ComparisonFilters;
