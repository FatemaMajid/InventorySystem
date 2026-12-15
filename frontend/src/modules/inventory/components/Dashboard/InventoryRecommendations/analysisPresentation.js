// Presentation only. The shared backend report remains the source of every finding and action.
const clean=value=>typeof value==='string'?value.trim():'';
export const uniqueText=values=>[...new Set((Array.isArray(values)?values:[]).map(clean).filter(Boolean))];
function uniqueRows(rows){
 const seen=new Set();
 return (Array.isArray(rows)?rows:[]).filter(row=>{
  if(!Array.isArray(row)||!row.some(clean))return false;
  const key=JSON.stringify(row.map(clean));
  if(seen.has(key))return false;
  seen.add(key);
        return true;
 });
}
export function analysisPresentation(doc,ar){
 const sections=Array.isArray(doc?.sections)?doc.sections:[];
 const get=key=>sections.find(s=>s.key===key);
 const normalize=key=>({rows:uniqueRows(get(key)?.rows),paragraphs:uniqueText(get(key)?.paragraphs)});
 const insights=uniqueText(['status','branches'].flatMap(k=>get(k)?.paragraphs??[]))
  .filter(p=>!p.startsWith(ar?'النسب محسوبة':'Rates use')&&!p.startsWith(ar?'زيادة القيمة:':'Value surplus:'));
 // Avoid showing the dashboard's financial totals and status/branch tables a second time.
 // Keep only the conclusion from the gross/net insight; retain location-specific conclusions.
 const meaning=uniqueText(insights.map(p=>p.startsWith(ar?'الفروقات المالية المطلقة:':'Gross financial variance:')
  ? (ar?'صافي الفرق وحده لا يكفي لتقييم دقة المخزون؛ تدقّق الزيادة والنقص بصورة مستقلة.':'Net variance alone does not establish inventory accuracy; review shortages and surpluses separately.') : p));
 const management={rows:[],paragraphs:meaning,decisions:uniqueText(doc?.decisions)};
 const tabs=[{key:'plan',...normalize('plan')},{key:'warehouses',...normalize('warehouses')},
  {key:'indicators',...normalize('indicators')},{key:'improvements',...normalize('improvements')},
  {key:'targets',...normalize('targets')},{key:'management',...management}]
  .filter(s=>s.rows.length||s.paragraphs.length||s.decisions?.length);
 const warnings=uniqueText(get('summary')?.paragraphs).filter(p=>!(p.startsWith(ar?'عدد سجلات الأصناف':'Quantity-unmatched records:')||p.startsWith(ar?'النتائج مجموع':'Results combine')));
 return {tabs,initial:tabs[0]?.key??null,warnings};
}
