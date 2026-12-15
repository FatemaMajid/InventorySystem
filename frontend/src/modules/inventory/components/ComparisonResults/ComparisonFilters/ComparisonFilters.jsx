import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";

import styles from "./ComparisonFilters.module.css";

function ComparisonFilters({
  filters = {},
  showQuantitySort = false,
  units = [],
  hasItemsWithoutUnit = false,
  onChange,
  onClear,
}) {
  const { translations, direction } =
    useLanguage();

  const t =
    translations.dashboard.comparisonResults;

  return (
    <section
      className={styles.wrapper}
      dir={direction}
    >
      <label className={styles.field}>
        <span className={styles.fieldLabel}>{t.search}</span>
        <div className={styles.search}>
        <Icon
          name="search"
          size={18}
        />

        <input
          type="search"
          value={filters.search || ""}
          onChange={(event) =>
            onChange?.(
              "search",
              event.target.value
            )
          }
          placeholder={t.holder || t.searchPlaceholder}
        />
        </div>
      </label>

      <label className={styles.field}>
        <span className={styles.fieldLabel}>{t.status}</span>
      <select
        value={filters.status || "All"}
        onChange={(event) =>
          onChange?.(
            "status",
            event.target.value
          )
        }
        aria-label={t.status}
      >
        <option value="All">
          {t.all}
        </option>

        <option value="Increase">
          {t.statuses?.increase}
        </option>

        <option value="Decrease">
          {t.statuses?.decrease}
        </option>

        <option value="NoDifference">
          {t.statuses?.noDifference}
        </option>

        <option value="PriceChanged">
          {t.statuses?.priceChanged}
        </option>

        <option value="Offsetting">{translations.consolidatedDashboard.offsetting}</option>
        <option value="Doubled">{translations.consolidatedDashboard.doubled}</option>
        <option value="AfterOnly">
          {t.statuses?.afterOnly}
        </option>

        <option value="FullyDepleted">{translations.consolidatedDashboard.fullyDepleted}</option>

      </select>
      </label>

      <label className={styles.field}>
        <span className={styles.fieldLabel}>{t.unit}</span>
      <select
        value={filters.unit || "All"}
        onChange={(event) => onChange?.("unit", event.target.value)}
        aria-label={t.unit}
      >
        <option value="All">{t.all}</option>
        {hasItemsWithoutUnit && <option value="WithoutUnit">{t.withoutUnit}</option>}
        {units.map((unit) => (
          <option key={unit.unitId} value={String(unit.unitId)}>
            {direction === "ltr" ? (unit.unitNameEnglish || unit.unitNameArabic) : unit.unitNameArabic}
          </option>
        ))}
      </select>
      </label>

      {showQuantitySort && <label className={styles.field}>
        <span className={styles.fieldLabel}>{({ Decrease: t.sortDecrease, PriceChanged: t.sortPriceChange, AfterOnly: t.quantityAfter, BeforeOnly: t.quantityBefore, FullyDepleted: t.quantityBefore })[filters.status] || t.quantitySort}</span>
        <select value={filters.quantitySort || "default"} onChange={(event) => onChange?.("quantitySort", event.target.value)}>
          <option value="default">{t.sortDefault}</option>
          <option value="asc">{t.sortAscending}</option>
          <option value="desc">{t.sortDescending}</option>
        </select>
      </label>}
      <button
        type="button"
        className={styles.clear}
        onClick={onClear}
      >
        <Icon
          name="refresh"
          size={16}
        />

        <span>{t.clear}</span>
      </button>
    </section>
  );
}

export default ComparisonFilters;