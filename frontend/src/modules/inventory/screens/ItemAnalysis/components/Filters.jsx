import { memo, useMemo, useState } from "react";
import Icon from "../../../../../components/UI/Icon/Icon";
import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import s from "../ItemAnalysis.module.css";
import ui from "../AnalysisLayout.module.css";

const Selector = memo(function Selector({ name, label, rows, selection, change, strings }) {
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
        allLabel={strings.all}
        selectedLabel={strings.selected}
        options={options}
        value={selection.join(",")}
        wideMenu
        searchable={rows.length > 12 || name === "detail" || name === "sub"}
        searchPlaceholder={strings.findByNumberOrName}
        maxVisible={large ? limit : 100}
        onChange={csv => change(name, csv ? csv.split(",").map(id => ids.get(id)).filter(id => id !== undefined) : [])}
      />
    </div>
  );
});

export default function Filters({ text, filters, lists, change, reset, period, strings }) {
  const picker = (key, label = text.fields[key]) => (
    <Selector name={key} label={label} rows={lists[key]} selection={filters[key]} change={change} strings={strings}/>
  );
  return (
    <section className={s.panel}>
      <div className={ui.filterHeader}>
        <h3><Icon name="filter" size={17}/>{strings.title}</h3>
        <button type="button" className={ui.action} onClick={reset}>
          <Icon name="refresh" size={16}/>{strings.reset}
        </button>
      </div>
      <div className={ui.controls}>
        <label className={ui.searchField}>
          <span>{strings.itemSearchLabel}</span>
          <div className={ui.search}>
            <Icon name="search" size={17}/>
            <input type="search" value={filters.q} placeholder={strings.search}
              onChange={event => change("q", event.target.value)}/>
          </div>
        </label>
        {period}
        {picker("unit")}
        {picker("main", strings.mainCategory)}
        {picker("sub", strings.subcategory)}
        {picker("detail", strings.detailedCategory)}
        {picker("branch", strings.branches)}
        {picker("store", strings.warehouses)}
      </div>
    </section>
  );
}
