import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import { realBranches, realStores } from "../../../../../services/locationOptions";
import { useState } from "react";
import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import styles from "./SessionFilters.module.css";

function SessionFilters({
    filters = {},
    onFiltersChange,
    branches = [],
    stores = [],
}) {
    const { translations, direction } = useLanguage();
    const t = translations.inventorySessions;
    const [open, setOpen] = useState(null);

    const isActive = (item) =>
        item?.isActive === true || item?.IsActive === true;

    const getId = (item) =>
        item?.id ??
        item?.Id ??
        item?.branchId ??
        item?.BranchId;

    const getBranchCode = (item) =>
        item?.branchCode ??
        item?.BranchCode;

    const getStoreBranchId = (store) =>
        store?.branchId ??
        store?.BranchId ??
        store?.branch?.id ??
        store?.Branch?.id;

    const getStoreBranchCode = (store) =>
        store?.branchCode ??
        store?.BranchCode ??
        store?.branch?.code ??
        store?.Branch?.code;

    const getBranchName = (item) =>
        direction === "rtl"
            ? item?.branchNameArabic ??
              item?.BranchNameArabic ??
              item?.nameArabic ??
              item?.NameArabic ??
              item?.branchName ??
              item?.BranchName ??
              item?.name ??
              item?.Name ??
              getBranchCode(item)
            : item?.branchNameEnglish ??
              item?.BranchNameEnglish ??
              item?.nameEnglish ??
              item?.NameEnglish ??
              item?.branchName ??
              item?.BranchName ??
              item?.name ??
              item?.Name ??
              getBranchCode(item);

    const getStoreName = (store) =>
        direction === "rtl"
            ? store?.storeNameArabic ??
              store?.StoreNameArabic ??
              store?.nameArabic ??
              store?.NameArabic ??
              store?.storeName ??
              store?.StoreName ??
              store?.name ??
              store?.Name ??
              store?.storeCode ??
              store?.StoreCode
            : store?.storeNameEnglish ??
              store?.StoreNameEnglish ??
              store?.nameEnglish ??
              store?.NameEnglish ??
              store?.storeName ??
              store?.StoreName ??
              store?.name ??
              store?.Name ??
              store?.storeCode ??
              store?.StoreCode;

    const activeBranches = realBranches(branches)
        .filter(isActive)
        .sort((a, b) =>
            String(getBranchCode(a) ?? "").localeCompare(
                String(getBranchCode(b) ?? ""),
                undefined,
                {
                    numeric: true,
                    sensitivity: "base",
                }
            )
        );

    const activeStores = realStores(stores).filter(isActive);

    const selectedBranches = activeBranches.filter(b=>String(filters.branchId??"").split(",").includes(String(getId(b))));
    const visibleStores = filters.branchId ? activeStores.filter(store=>selectedBranches.some(branch=>String(getStoreBranchId(store)??"!")===String(getId(branch)) || (getStoreBranchCode(store)!=null && String(getStoreBranchCode(store))===String(getBranchCode(branch))))) : activeStores;

    const change = (field, value) => {
        if (field === "branchId") {
            onFiltersChange?.({
                branchId: value,
                storeId: "",
            });
        } else {
            onFiltersChange?.({
                [field]: value,
            });
        }

        setOpen(null);
    };

    const clear = () => {
        onFiltersChange?.({
            branchId: "",
            storeId: "",
            status: "",
            sessionNumber: "",
            inventoryType: "",
        });

        setOpen(null);
    };

    const selectedStatus =
        {
            active: t.active,
            completed: t.completed,
        }[filters.status] || t.allStatuses;

    const dropdown = (
        key,
        label,
        options,
        onSelect
    ) => (
        <div className={styles.dropdown}>
            <button
                type="button"
                className={styles.select}
                onClick={() =>
                    setOpen(
                        open === key ? null : key
                    )
                }
            >
                <span>{label}</span>
                <Icon
                    name="chevronDown"
                    size={16}
                />
            </button>

            {open === key && (
                <div className={styles.menu}>
                    {options.length ? (
                        options.map((option) => (
                            <button
                                type="button"
                                key={String(option.value)}
                                className={styles.option}
                                onClick={() =>
                                    onSelect(option.value)
                                }
                            >
                                {option.label}
                            </button>
                        ))
                    ) : (
                        <div className={styles.emptyOption}>
                            {t.noOptions}
                        </div>
                    )}
                </div>
            )}
        </div>
    );

    return (
        <section
            className={styles.filtersCard}
            dir={direction}
        >
            <div className={styles.searchWrapper}>
                <Icon
                    name="search"
                    size={18}
                />

                <input
                    type="search"
                    className={styles.searchInput}
                    value={filters.sessionNumber || ""}
                    onChange={(e) =>
                        change(
                            "sessionNumber",
                            e.target.value
                        )
                    }
                    placeholder={t.searchPlaceholder}
                />
            </div>

            <div className={styles.filters}>
                {dropdown(
                    "status",
                    selectedStatus,
                    [
                        {
                            value: "",
                            label: t.allStatuses,
                        },
                        {
                            value: "active",
                            label: t.active,
                        },
                        {
                            value: "completed",
                            label: t.completed,
                        },
                    ],
                    (value) =>
                        change("status", value)
                )}

                <BranchMultiSelect hideLabel value={filters.branchId} onChange={v=>change("branchId",v)} options={activeBranches.map(b=>[String(getId(b)),getBranchName(b)])}/>
                <BranchMultiSelect hideLabel label={translations.consolidatedDashboard.store} allLabel={t.allStores} value={filters.storeId} onChange={v=>change("storeId",v)} options={visibleStores.map(s=>[String(getId(s)),getStoreName(s)])}/>

                {dropdown(
                    "inventoryType",
                    ({ "1": t.semiAnnual, "2": t.annual })[filters.inventoryType] || t.allInventoryTypes,
                    [
                        { value: "", label: t.allInventoryTypes },
                        { value: "1", label: t.semiAnnual },
                        { value: "2", label: t.annual },
                    ],
                    (value) => change("inventoryType", value)
                )}

                <button
                    type="button"
                    className={styles.clearButton}
                    onClick={clear}
                >
                    <Icon
                        name="refresh"
                        size={17}
                    />

                    <span>{t.clearFilters}</span>
                </button>
            </div>
        </section>
    );
}

export default SessionFilters;
