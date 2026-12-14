export function singleBranch(branch) { return branch && !String(branch).includes(",") ? branch : ""; }
export function consolidatedScope(year,type,branch,store) {
  const single=singleBranch(branch);
  const values=String(store??"").split(",").filter(Boolean);
  const ids=values.length>0 && values.every(x=>/^\d+$/.test(x));
  return {year,inventoryType:type,branchId:single,branchIds:single ? "" : branch,storeId:single&&ids&&values.length===1?values[0]:"",storeIds:ids&&(!single||values.length>1)?values.join(","):"",storeType:ids?"":values.join(",")};
}
export function inventoryTypes(value){const types=[...new Set(String(value??"").split(",").filter(x=>x==="1"||x==="2"))];return types.length?types:["2","1"];}

// Export one selected scope in a single HTTP request, including both types when selected.
export function consolidatedExportScope(year,typeSelection,branch,store){
  const types=inventoryTypes(typeSelection);
  const scope=consolidatedScope(year,types.length===2?"2":types[0],branch,store);
  return types.length===2?{...scope,combineTypes:true}:scope;
}
