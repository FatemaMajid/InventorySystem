import { memo, useMemo, useState } from "react";
import Icon from "../../../../../components/UI/Icon/Icon";
import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import s from "../ItemAnalysis.module.css";
import ui from "../AnalysisLayout.module.css";

const Selector = memo(function Selector({ name, label, rows, selection, change, t }) {
  const [limit, setLimit] = useState(0);
  const large = rows.length > 100;
  const { choices, ids } = useMemo(() => {
    const showCode = ["main", "sub", "detail"].includes(name);
    return {
      choices: rows.map(row => [String(row.id), showCode ? row.id + " · " + row.name : row.name]),
      ids: new Map(rows.map(row => [String(row.id), row.id])),
    };
  }, [rows, name]);
  // Closed large menus keep only the selected labels. Search covers the entire list.
  const options = large && !limit
    ? (selection.length ? choices.filter(([id]) => selection.includes(ids.get(id))) : [])
    : choices;
  return (
    <div className={s.field}
      onToggleCapture={event => {
        if (large) setLimit(event.target.open ? 100 : 0);
      }}
      onScrollCapture={event => {
        const el = event.target;
        if (large && limit && el.scrollTop + el.clientHeight >= el.scrollHeight - 70)
          setLimit(old => Math.min(rows.length, old + 100));
      }}>
      <BranchMultiSelect
        label={label}
        allLabel={t("الكل", "All")}
        selectedLabel={t("المحدد", "Selected")}
        options={options}
        value={selection.join(",")}
        wideMenu
        searchable={rows.length > 12 || name === "detail" || name === "sub"}
        searchPlaceholder={t("بحث بالرقم أو الاسم…", "Find by number or name…")}
        maxVisible={large ? limit : 100}
        onChange={csv => change(name, csv ? csv.split(",").map(id => ids.get(id)).filter(id => id !== undefined) : [])}
      />
    </div>
  );
});

export default function Filters({ t, text, filters, lists, change, reset, period }) {
  const picker = (key, label = text.fields[key]) => (
    <Selector name={key} label={label} rows={lists[key]} selection={filters[key]} change={change} t={t}/>
  );
  return (
    <section className={s.panel}>
      <div className={ui.filterHeader}>
        <h3><Icon name="filter" size={17}/>{t("فلاتر التحليل", "Analysis filters")}</h3>
        <button type="button" className={ui.action} onClick={reset}>
          <Icon name="refresh" size={16}/>{t("مسح", "Reset")}
        </button>
      </div>
      <div className={ui.controls}>
        <label className={ui.searchField}>
          <span>{t("رقم الصنف أو أحد الاسمين", "Item number or either name")}</span>
          <div className={ui.search}>
            <Icon name="search" size={17}/>
            <input type="search" value={filters.q} placeholder={t("بحث…", "Search…")}
              onChange={event => change("q", event.target.value)}/>
          </div>
        </label>
        {period}
        {picker("unit")}
        {picker("main", t("التصنيف الرئيسي", "Main category"))}
        {picker("sub", t("التصنيف الثانوي", "Subcategory"))}
        {picker("detail", t("التصنيف التفصيلي", "Detailed category"))}
        {picker("branch", t("الفروع", "Branches"))}
        {picker("store", t("المستودعات", "Warehouses"))}
      </div>
    </section>
  );
}
