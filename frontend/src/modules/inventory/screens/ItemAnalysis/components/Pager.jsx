import Pagination from "../../../components/Dashboard/ComparisonResults/Pagination";
import { useLanguage } from "../../../../../context/useLanguage";

// Exactly the same numbered pagination component used by the inventory dashboard.
export default function Pager({ page, total, pageSize, onPage, onPageSize }) {
  const { translations } = useLanguage();
  return (
    <Pagination
      page={page + 1}
      totalPages={Math.max(1, Math.ceil(total / pageSize))}
      totalItems={total}
      pageSize={pageSize}
      pageSizeOptions={[10, 20, 50, 100]}
      pageSizeLabel={translations.pagination.rowsPerPage}
      onPageChange={(value) => onPage(value - 1)}
      onPageSizeChange={onPageSize}
    />
  );
}
