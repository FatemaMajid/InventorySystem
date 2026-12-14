import BranchMultiSelect from './BranchMultiSelect';
import { useLanguage } from '../../../context/LanguageContext';
import { singleBranch } from '../../../services/consolidatedScope';
import { storesForBranches,storeCategory } from '../../../services/locationOptions';
const types=['showroom','main','winter','summer','school','furniture','other'];
export default function WarehousePicker({value,onChange,branch,locations,name}){
 const {translations}=useLanguage(),t=translations.consolidatedDashboard;
 const single=singleBranch(branch), exact=!!single||/^\d+(,\d+)*$/.test(value);
 const rows=storesForBranches(locations.stores,locations.branches,branch);
 const options=exact?rows.map(s=>{const b=locations.branches.find(x=>String(x.id)===String(s.branchId)||String(x.branchCode)===String(s.branchCode));return [String(s.id),!single&&b?`${name(b,'branch')} / ${name(s,'store')}`:name(s,'store')];}):types.filter(k=>!locations.branches.length||rows.some(s=>storeCategory(s)===k)).map(k=>[k,t[k]]);
 return <BranchMultiSelect label={t.store} allLabel={t.allStores} value={value} onChange={onChange} options={options}/>;
}
