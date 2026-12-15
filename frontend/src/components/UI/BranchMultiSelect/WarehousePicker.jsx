import BranchMultiSelect from "./BranchMultiSelect";
import { useLanguage } from "../../../context/useLanguage";
import { singleBranch } from "../../../modules/inventory/services/consolidatedScope";
import { storesForBranches } from "../../../services/locationOptions";

export default function WarehousePicker({ value, onChange, branch, locations, name }) {
    const { translations } = useLanguage();
    const t = translations.consolidatedDashboard;
    const single = singleBranch(branch);
    const stores = storesForBranches(locations.stores, locations.branches, branch);
    const options = stores.map(store => {
        const owner = locations.branches.find(row =>
            (store.branchId != null && String(row.id) === String(store.branchId)) ||
            (store.branchCode != null && String(row.branchCode) === String(store.branchCode))
        );
        const label = name(store, "store");
        return [String(store.id), !single && owner ? `${name(owner, "branch")} / ${label}` : label];
    });

    return (
        <BranchMultiSelect
            label={t.store}
            allLabel={t.allStores}
            value={value}
            onChange={onChange}
            options={options}
        />
    );
}
