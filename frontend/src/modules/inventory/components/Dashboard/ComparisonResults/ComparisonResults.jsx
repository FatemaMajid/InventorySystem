import MerchandiseReviewNote from "../../MerchandiseReviewNote/MerchandiseReviewNote";
import { scheduleRequest } from "../../../../../services/scheduleRequest.js";
import { useEffect, useMemo, useState } from "react";
import { useLanguage } from "../../../../../context/useLanguage";

// import Icon from "../../UI/Icon/Icon";
import Filters from "./Filters";
import Pagination from "./Pagination";

import TotalsCard from "../TotalsCard/TotalsCard.jsx";
import { getInventoryComparison } from "../../../services/dashboardService";

import styles from "./ComparisonResults.module.css";

const PAGE_SIZE = 10;

const EMPTY_FILTERS = {
  status: "All",
  search: "",
  category: "All",
  unit: "All",
  merchandiseType: "All",
  reviewOnly: false,
};

const formatNumber = (value) => {
  if (value === null || value === undefined) {
    return "—";
  }

  return Number(value).toLocaleString("en-US");
};

const getDifferenceClass = (value) => {
  const number = Number(value || 0);

  if (number > 0) {
    return styles.positive;
  }

  if (number < 0) {
    return styles.negative;
  }

  return "";
};

function ComparisonResults({ sessionId, fixedStatus }) {
  const { translations, language } = useLanguage();

  const t = translations.dashboard.comparisonResults;

  const [data, setData] = useState([]);
  const [filteredTotals,setFilteredTotals]=useState(null);

  const [filters, setFilters] = useState(() => ({...EMPTY_FILTERS, status: fixedStatus || "All"}));

  const [currentPage, setCurrentPage] = useState(1);

  const [totalItems, setTotalItems] = useState(0);

  const [loading, setLoading] = useState(false);

  const [error, setError] = useState("");

  /*
   * FILTER OPTIONS
   *
   * Category / Unit IDs come directly from
   * the comparison API response.
   */
  const categories = useMemo(() => {
    const map = new Map();

    data.forEach((item) => {
      if (
        item.categoryId !== null &&
        item.categoryId !== undefined &&
        item.categoryName
      ) {
        map.set(
          String(item.categoryId),
          item.categoryName
        );
      }
    });

    return Array.from(map.entries()).map(
      ([id, name]) => ({
        id,
        name,
      })
    );
  }, [data]);

  const [availableUnits, setAvailableUnits] = useState([]);
  const [hasItemsWithoutUnit, setHasItemsWithoutUnit] = useState(false);
  const units = useMemo(() => availableUnits.map((unit) => ({
    id: String(unit.unitId),
    name: language === "en"
      ? (unit.unitNameEnglish || unit.unitNameArabic)
      : unit.unitNameArabic,
  })), [availableUnits, language]);

  /*
   * LOAD DATA
   */
  useEffect(() => {
    let cancelled = false;

    const loadComparison = async () => {
      if (!sessionId) {
        setData([]);
        setTotalItems(0);
        setAvailableUnits([]);
        setHasItemsWithoutUnit(false);
        return;
      }
      try {
        setLoading(true);
        setError("");

        const response =
          await getInventoryComparison({
            sessionId,
            pageNumber: currentPage,
            pageSize: PAGE_SIZE,

            itemCode: filters.search,
            itemName: filters.search,

            categoryId:
              filters.category === "All"
                ? null
                : filters.category,

            unitId:
              filters.unit === "All" || filters.unit === "WithoutUnit"
                ? null
                : filters.unit,
            withoutUnit: filters.unit === "WithoutUnit",
            merchandiseType: filters.merchandiseType,
            reviewOnly: filters.reviewOnly,

            status:
              filters.status === "All"
                ? ""
                : filters.status,

            sortBy: filters.status === "Increase" || filters.status === "Decrease" ? "DifferenceMagnitude" : "ItemCode",
            descending: false,
          });

        if (cancelled) {
          return;
        }

        const result = response?.data ?? response;
        setData(result?.items || []);
        setFilteredTotals(result?.filteredTotals??null);
        setAvailableUnits(result?.availableUnits || []);
        setHasItemsWithoutUnit(Boolean(result?.hasItemsWithoutUnit));

        setTotalItems(
          Number(result?.totalCount || 0)
        );
      } catch (err) {
        if (cancelled) {
          return;
        }

        setData([]);
        setTotalItems(0);

        setError(
          err?.message ||
          t.error ||
          "Failed to load comparison results."
        );
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    };

    const cancel = scheduleRequest(loadComparison);

    return () => {
      cancel();
      cancelled = true;
    };
  }, [
    sessionId,
    currentPage,
    filters.status,
    filters.search,
    filters.category,
    filters.unit,
    filters.merchandiseType,
    filters.reviewOnly,
    t.error,
  ]);

  /*
   * PAGINATION
   */
  const totalPages = Math.max(
    1,
    Math.ceil(totalItems / PAGE_SIZE)
  );

  const safePage = Math.min(
    currentPage,
    totalPages
  );

  /*
   * HANDLERS
   */
  const handleFilterChange = (
    field,
    value
  ) => {
    setFilters((prev) => ({
      ...prev,
      [field]: value,
    }));

    setCurrentPage(1);
  };

  const handleApplyFilters = () => {
    setCurrentPage(1);
  };

  const handleClearFilters = () => {
    setFilters({...EMPTY_FILTERS, status: fixedStatus || "All"});
    setCurrentPage(1);
  };

  const handlePageChange = (page) => {
    if (
      page < 1 ||
      page > totalPages ||
      page === currentPage
    ) {
      return;
    }

    setCurrentPage(page);
  };

  /*
   * RENDER
   */
  return (
    <section
      className={styles.wrapper}
      dir="inherit"
    >
      {/* HEADER */}
      <div className={styles.header}>
        <div className={styles.headerInfo}>
          <div className={styles.titleRow}>
            <h2 className={styles.title}>
              {t.title}
            </h2>

            <span className={styles.count}>
              {totalItems.toLocaleString("en-US")}{" "}
              {t.items}
            </span>
          </div>
        </div>
      </div>

      {/* CONTENT */}
      <div className={styles.contentLayout}>

        {/* FILTERS */}
        <div className={styles.filtersPanel}>
          <Filters
            filters={filters}
            fixedStatus={fixedStatus}
            categories={categories}
            units={units}
            hasItemsWithoutUnit={hasItemsWithoutUnit}
            onChange={handleFilterChange}
            onApply={handleApplyFilters}
            onClear={handleClearFilters}
          />
        </div>

        {/* RESULTS */}
        <div className={styles.resultsPanel}>

          {!loading && !error && filteredTotals && <TotalsCard title={translations.consolidatedDashboard.total} data={filteredTotals} t={translations.consolidatedDashboard} status={filters.status}/>}
          {/* TABLE */}
          <div className={styles.tableWrapper}>
            <table className={styles.table}>

              <thead>
                <tr>
                  <th>#</th>

                  <th>
                    {t.itemCode}
                  </th>

                  <th>
                    {t.itemName}
                  </th>
                  <th>{translations.common.itemName2}</th>

                  <th>
                    {t.category}
                  </th>

                  <th>
                    {t.unit}
                  </th>

                  <th>
                    {t.quantityBefore}
                  </th>

                  <th>
                    {t.quantityAfter}
                  </th>

                  <th>
                    {t.quantityDifference}
                  </th>

                  <th>
                    {t.differencePercentage}
                  </th>

                  <th>
                    {t.priceBefore}
                  </th>

                  <th>
                    {t.priceAfter}
                  </th>

                  <th>
                    {t.beforeValue}
                  </th>

                  <th>
                    {t.afterValue}
                  </th>

                  <th>
                    {t.valueDifference}
                  </th>

                  <th>
                    {t.status}
                  </th>
                </tr>
              </thead>

              <tbody>

                {/* ERROR */}
                {!loading && error && (
                  <tr>
                    <td
                      colSpan="16"
                      className={styles.empty}
                    >
                      {error}
                    </td>
                  </tr>
                )}

                {/* LOADING */}
                {loading && (
                  <tr>
                    <td
                      colSpan="16"
                      className={styles.empty}
                    >
                      {t.loading}
                    </td>
                  </tr>
                )}

                {/* EMPTY */}
                {!loading &&
                  !error &&
                  data.length === 0 && (
                    <tr>
                      <td
                        colSpan="16"
                        className={styles.empty}
                      >
                        {t.noResults}
                      </td>
                    </tr>
                  )}

                {/* DATA */}
                {!loading &&
                  !error &&
                  data.map(
                    (item, index) => {
                      const rowNumber =
                        (safePage - 1) *
                        PAGE_SIZE +
                        index +
                        1;

                      const statusTranslationKey = {
                        Increase: "increase",
                        Decrease: "decrease",
                        NoDifference: "noDifference",
                        AfterOnly: "afterOnly",
                        BeforeOnly: "beforeOnly",
                        FullyDepleted: "beforeOnly",
                      };

                      return (
                        <tr
                          key={
                            item.inventoryDetailId ??
                            item.itemId ??
                            item.itemCode ??
                            rowNumber
                          }
                        >
                          <td>
                            {rowNumber}
                          </td>

                          <td>
                            {item.itemCode}
                          </td>

                          <td>
                            {item.itemName1 || "—"}<MerchandiseReviewNote reason={item.merchandiseReviewReason} />
                          </td>
                          <td>{item.itemName2 ?? ""}</td>

                          <td>
                            {item.categoryName || "—"}
                          </td>

                          <td>
                            {item.unitName || "—"}
                          </td>

                          <td>
                            {formatNumber(
                              item.quantityBefore
                            )}
                          </td>

                          <td>
                            {formatNumber(
                              item.quantityAfter
                            )}
                          </td>

                          <td
                            className={getDifferenceClass(
                              item.quantityDifference
                            )}
                          >
                            {formatNumber(
                              item.quantityDifference
                            )}
                          </td>

                          <td
                            className={getDifferenceClass(
                              item.differencePercentage
                            )}
                          >
                            {item.differencePercentage !==
                              null &&
                              item.differencePercentage !==
                              undefined
                              ? `${Number(
                                item.differencePercentage
                              ).toFixed(2)}%`
                              : "—"}
                          </td>

                          <td>
                            {formatNumber(
                              item.consumerPriceBefore
                            )}
                          </td>

                          <td>
                            {formatNumber(
                              item.consumerPriceAfter
                            )}
                          </td>

                          <td>
                            {formatNumber(
                              item.beforeValue
                            )}
                          </td>

                          <td>
                            {formatNumber(
                              item.afterValue
                            )}
                          </td>

                          <td
                            className={getDifferenceClass(
                              item.valueDifference
                            )}
                          >
                            {formatNumber(
                              item.valueDifference
                            )}
                          </td>

                          <td>
                            <span
                              className={`${styles.status} ${styles[
                                item.status
                              ] || ""
                                }`}
                            >
                              {t.statuses?.[
                                statusTranslationKey[item.status]
                              ] || item.status}
                            </span>
                          </td>
                        </tr>
                      );
                    }
                  )}
              </tbody>
            </table>
          </div>

          {/* PAGINATION */}
          {!loading &&
            !error &&
            totalItems > 0 && (
              <Pagination
                page={safePage}
                totalPages={totalPages}
                totalItems={totalItems}
                pageSize={PAGE_SIZE}
                onPageChange={
                  handlePageChange
                }
              />
            )}

        </div>
      </div>
    </section>
  );
}

export default ComparisonResults;
