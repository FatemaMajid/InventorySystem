import MerchandiseReviewNote from "../../MerchandiseReviewNote/MerchandiseReviewNote";
import { useLanguage } from "../../../../../context/useLanguage";

import LoadingState from "../../../../../components/UI/Loading/LoadingState/LoadingState";
import EmptyState from "../../../../../components/UI/EmptyState/EmptyState";
import ErrorState from "../../../../../components/UI/ErrorState/ErrorState";

import styles from "./ComparisonTable.module.css";

const formatNumber = (value) => {
    if (
        value === null ||
        value === undefined
    ) {
        return "—";
    }

    return Number(
        value
    ).toLocaleString("en-US");
};

const getDifferenceClass = (
    value
) => {
    const number =
        Number(value || 0);

    if (number > 0) {
        return styles.positive;
    }

    if (number < 0) {
        return styles.negative;
    }

    return "";
};

const statusTranslationKey = {
    Increase: "increase",
    Decrease: "decrease",
    NoDifference: "noDifference",
    AfterOnly: "afterOnly",
    BeforeOnly: "beforeOnly",
    FullyDepleted: "beforeOnly",
};

function ComparisonTable({
    items = [],
    loading = false,
    error = "",
    onRetry,
    page = 1,
    pageSize = 20,
    showLocation = false,
}) {
    const {
        translations,
        direction,
    } = useLanguage();

    const t =
        translations.dashboard.comparisonResults;

    if (loading) {
        return (
            <section
                className={
                    styles.wrapper
                }
                dir={direction}
            >
                <div
                    className={
                        styles.state
                    }
                >
                    <LoadingState
                        message={
                            t.loading
                        }
                    />
                </div>
            </section>
        );
    }

    if (error) {
        return (
            <section
                className={
                    styles.wrapper
                }
                dir={direction}
            >
                <div
                    className={
                        styles.state
                    }
                >
                    <ErrorState
                        message={error}
                        onRetry={onRetry}
                    />
                </div>
            </section>
        );
    }

    if (items.length === 0) {
        return (
            <section
                className={
                    styles.wrapper
                }
                dir={direction}
            >
                <div
                    className={
                        styles.state
                    }
                >
                    <EmptyState
                        message={
                            t.noResults
                        }
                    />
                </div>
            </section>
        );
    }

    return (
        <section
            className={styles.wrapper}
            dir={direction}
        >
            <div
                className={
                    styles.tableWrapper
                }
            >
                <table
                    className={
                        styles.table
                    }
                >
                    <thead>
                        <tr>
                            <th>#</th>
                            {showLocation && <><th>{translations.consolidatedDashboard.branch}</th><th>{translations.consolidatedDashboard.store}</th></>}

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
                                {
                                    t.quantityBefore
                                }
                            </th>

                            <th>
                                {
                                    t.quantityAfter
                                }
                            </th>

                            <th>
                                {
                                    t.quantityDifference
                                }
                            </th>

                            <th>
                                {
                                    t.differencePercentage
                                }
                            </th>

                            <th>
                                {
                                    t.priceBefore
                                }
                            </th>

                            <th>
                                {
                                    t.priceAfter
                                }
                            </th>

                            <th>
                                {
                                    t.beforeValue
                                }
                            </th>

                            <th>
                                {
                                    t.afterValue
                                }
                            </th>

                            <th>
                                {
                                    t.valueDifference
                                }
                            </th>

                            <th>
                                {t.status}
                            </th>
                        </tr>
                    </thead>

                    <tbody>
                        {items.map(
                            (
                                item,
                                index
                            ) => {
                                const rowNumber =
                                    (page -
                                        1) *
                                        pageSize +
                                    index +
                                    1;

                                const statusKey =
                                    statusTranslationKey[
                                        item.status
                                    ];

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
                                            {
                                                rowNumber
                                            }
                                        </td>
                                        {showLocation && <><td>{direction === "ltr" ? item.branchNameEnglish || item.branchName : item.branchName}</td><td>{direction === "ltr" ? item.storeNameEnglish || item.storeName : item.storeName}</td></>}

                                        <td>
                                            {
                                                item.itemCode ||
                                                "—"
                                            }
                                        </td>

                                        <td>
                                            {
                                                item.itemName1 ||
                                                "—"
                                            }
                                            <MerchandiseReviewNote reason={item.merchandiseReviewReason} />
                                        </td>
                          <td>{item.itemName2 ?? ""}</td>

                                        <td>
                                            {
                                                item.categoryName ||
                                                "—"
                                            }
                                        </td>

                                        <td>
                                            {
                                                item.unitName ||
                                                "—"
                                            }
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
                                                  ).toFixed(
                                                      2
                                                  )}%`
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
                                                className={`${styles.status} ${
                                                    styles[
                                                        statusKey ||
                                                            ""
                                                    ] ||
                                                    ""
                                                }`}
                                            >
                                                {t.statuses?.[
                                                    statusKey
                                                ] ||
                                                    item.status ||
                                                    "—"}
                                            </span>
                                        </td>
                                    </tr>
                                );
                            }
                        )}
                    </tbody>
                </table>
            </div>
        </section>
    );
}

export default ComparisonTable;
