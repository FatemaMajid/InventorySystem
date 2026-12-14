export function nextSelection(ids,selected,value,all,choosing=false){
 const current=choosing||all?[]:selected;
 const next=current.includes(value)?current.filter(x=>x!==value):[...current,value];
 if(!next.length)return {choosing:false,value:''};
 return {choosing:false,value:ids.filter(x=>next.includes(x)).join(',')};
}
