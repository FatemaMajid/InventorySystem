import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import s from "../ItemAnalysis.module.css";

export default function PeriodFields({ t, current, year, type, types, setYear, setType, strings }) {
  return (
    <>
      <label className={s.field}>
        <span>{strings?.year ?? t("السنة", "Year")}</span>
        <select value={year} onChange={event => setYear(Number(event.target.value))}>
          {Array.from({ length: 20 }, (_, i) => (
            <option key={current - i}>{current - i}</option>
          ))}
        </select>
      </label>
      <div className={s.field}>
        <BranchMultiSelect
          label={strings?.inventoryType ?? t("نوع الجرد", "Inventory type")}
          allLabel={types[0]}
          selectedLabel={strings?.selectedTypes ?? t("الأنواع المحددة", "Types selected")}
          options={[["2", types[2]], ["1", types[1]]]}
          value={type}
          onChange={setType}
          wideMenu
        />
      </div>
    </>
  );
}
