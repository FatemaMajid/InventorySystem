import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import styles from "./Pagination.module.css";

function Pagination({
    page,
    totalPages,
    totalItems,
    pageSize,
    onPageChange,
    pageSizeOptions,
    pageSizeLabel,
    onPageSizeChange,
}) {
    const { translations, isArabic, direction } = useLanguage();

    const t = translations.dashboard.comparisonResults;

    const start =
        totalItems === 0
            ? 0
            : (page - 1) * pageSize + 1;

    const end = Math.min(
        page * pageSize,
        totalItems
    );

    const getPages = () => {
        if (totalPages <= 5) {
            return Array.from(
                { length: totalPages },
                (_, index) => index + 1
            );
        }

        if (page <= 3) {
            return [1, 2, 3, 4, 5, "...", totalPages];
        }

        if (page >= totalPages - 2) {
            return [
                1,
                "...",
                totalPages - 4,
                totalPages - 3,
                totalPages - 2,
                totalPages - 1,
                totalPages,
            ];
        }

        return [
            1,
            "...",
            page - 1,
            page,
            page + 1,
            "...",
            totalPages,
        ];
    };

    const previousIcon = isArabic
        ? "arrowRight"
        : "arrowLeft";

    const nextIcon = isArabic
        ? "arrowLeft"
        : "arrowRight";

    return (
        <div
            className={styles.pagination}
            style={pageSizeOptions ? {marginTop:6,flexWrap:"wrap"} : undefined}
            dir={direction}
        >
            {/* RANGE */}
            <span className={styles.paginationInfo}>
                {start}-{end} {t.of} {totalItems}
            </span>

            <div className={styles.paginationControls} style={pageSizeOptions ? {display:"flex",alignItems:"center",flexDirection:"row",flexWrap:"wrap",gap:8} : undefined}>

                {pageSizeOptions && <div style={{display:"inline-flex",alignItems:"center",gap:6,marginInlineEnd:8,flexShrink:0,whiteSpace:"nowrap",fontSize:12,color:"var(--color-text-secondary)"}}>
                    <span style={{display:"inline",whiteSpace:"nowrap",margin:0,fontSize:12,lineHeight:"normal"}}>{pageSizeLabel}</span>
                    <select aria-label={pageSizeLabel} value={pageSize} onChange={event => onPageSizeChange(Number(event.target.value))} style={{height:35,width:65,minWidth:65,maxWidth:65,margin:0,boxSizing:"border-box",border:"1px solid var(--color-border)",borderRadius:5,background:"var(--color-surface)",color:"var(--color-text-primary)",fontFamily:"var(--font-family)",fontSize:12,paddingInline:6}}>
                        {pageSizeOptions.map(size => <option key={size} value={size}>{size}</option>)}
                    </select>
                </div>}

                {/* PREVIOUS */}
                <button
                    type="button"
                    className={styles.pageButton}
                    disabled={page === 1}
                    onClick={() =>
                        onPageChange(page - 1)
                    }
                    aria-label={t.previous}
                >
                    <Icon
                        name={previousIcon}
                        size={14}
                    />
                </button>

                {/* PAGES */}
                {getPages().map((pageNumber, index) => {
                    if (pageNumber === "...") {
                        return (
                            <span
                                key={`ellipsis-${index}`}
                                className={styles.ellipsis}
                            >
                                ...
                            </span>
                        );
                    }

                    return (
                        <button
                            key={pageNumber}
                            type="button"
                            className={`${styles.pageButton} ${
                                pageNumber === page
                                    ? styles.activePage
                                    : ""
                            }`}
                            onClick={() =>
                                onPageChange(pageNumber)
                            }
                        >
                            {pageNumber}
                        </button>
                    );
                })}

                {/* NEXT */}
                <button
                    type="button"
                    className={styles.pageButton}
                    disabled={page === totalPages}
                    onClick={() =>
                        onPageChange(page + 1)
                    }
                    aria-label={t.next}
                >
                    <Icon
                        name={nextIcon}
                        size={14}
                    />
                </button>

            </div>
        </div>
    );
}

export default Pagination;
