const text = value => String(value ?? "").trim();
const field = (row, name) => row?.[name] ?? row?.[name[0].toUpperCase() + name.slice(1)];
const normalized = value => text(value).replace(/\s+/g, " ").toLowerCase();
function isAllLocation(row, kind) {
    const names = [`${kind}NameArabic`, `${kind}NameEnglish`, `${kind}Name`, "nameArabic", "nameEnglish", "name"];
    const aliases = kind === "branch" ? ["جميع الفروع", "كل الفروع", "all branches"] : ["جميع المستودعات", "كل المستودعات", "جميع المخازن", "كل المخازن", "all stores", "all warehouses"];
    return /^0+$/.test(text(field(row, `${kind}Code`))) || names.some(name => aliases.includes(normalized(field(row, name))));
}
export const isAllBranch = row => isAllLocation(row, "branch");
export const isAllStore = row => isAllLocation(row, "store");
export function realBranches(rows = []) {
    return rows.filter(row => !isAllBranch(row) && field(row, "isActive") === true);
}
export function realStores(rows = []) {
    return rows.filter(row => !isAllStore(row));
}
export function storesForBranch(stores, branches, branchId) {
    const selected = realBranches(branches).find(row => text(field(row, "id")) === text(branchId));
    if (!selected) return [];
    const id = text(field(selected, "id")), code = text(field(selected, "branchCode"));
    return realStores(stores).filter(row => {
        const storeCode = text(field(row, "branchCode")), storeId = text(field(row, "branchId"));
        return (code && storeCode === code) || (id && storeId === id);
    }).sort((a,b) => text(field(a,"storeCode")).localeCompare(text(field(b,"storeCode")), "en", {numeric:true}));
}

export function storesForBranches(stores,branches,selection){
    const ids=String(selection??"").split(",").filter(Boolean);
    const visible=realBranches(branches).filter(b=>!ids.length||ids.includes(String(field(b,"id"))));
    const seen=new Set();return visible.flatMap(b=>storesForBranch(stores,branches,field(b,"id"))).filter(s=>{const k=String(field(s,"id"));if(seen.has(k))return false;seen.add(k);return true;});
}

export function storeCategory(row){
 const ar=String(field(row,'storeNameArabic')??''),en=String(field(row,'storeNameEnglish')??'').toLowerCase();
 if(isAllStore(row))return 'all';
 for(const [key,a,e] of [['showroom','المعرض','exhibition'],['winter','الشتوي','winter'],['summer','الصيفي','summer'],['school','المدرسي','school'],['furniture','المفروشات','furniture'],['main','المخزن','main store']])if(ar.includes(a)||en.includes(e))return key;
 return 'other';
}
