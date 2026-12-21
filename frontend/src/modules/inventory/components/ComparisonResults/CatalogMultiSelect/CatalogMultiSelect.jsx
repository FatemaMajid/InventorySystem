import { useEffect, useMemo, useState } from "react";
import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import api from "../../../../../services/api/apiClient";
import { useLanguage } from "../../../../../context/useLanguage";
import styles from "./CatalogMultiSelect.module.css";

const read = (obj, lower, upper) => obj?.[lower] ?? obj?.[upper];
const getCode = item => String(read(item, "code", "Code") ?? "");
const getName = item => String(read(item, "name", "Name") ?? getCode(item));
const split = value => String(value ?? "").split(",").filter(Boolean);

export default function CatalogMultiSelect({ value = "", onChange }) {
  const { language } = useLanguage();
  const ar = language !== "en";
  const [guide, setGuide] = useState(null);
  const [error, setError] = useState(false);
  useEffect(() => {
    let active = true;
    api.get("/api/ItemAnalysis/catalog/options")
      .then(response => { if (active) setGuide(response?.data ?? response); })
      .catch(() => { if (active) setError(true); });
    return () => { active = false; };
  }, []);

  const selected = useMemo(() => split(value), [value]);
  const main = useMemo(() => read(guide, "main", "Main") ?? [], [guide]);
  const sub = useMemo(() => read(guide, "sub", "Sub") ?? [], [guide]);
  const entries = useMemo(() => read(guide, "entries", "Entries") ?? [], [guide]);
  const mainCodes = useMemo(() => new Set(selected.filter(x => x.startsWith("M:")).map(x => x.slice(2))), [selected]);
  const subCodes = useMemo(() => new Set(selected.filter(x => x.startsWith("S:")).map(x => x.slice(2))), [selected]);
  const filteredSub = useMemo(() => mainCodes.size ? sub.filter(x => mainCodes.has(String(read(x, "mainCode", "MainCode") ?? ""))) : sub, [sub, mainCodes]);
  const visibleSubCodes = useMemo(() => new Set(filteredSub.map(getCode)), [filteredSub]);
  const filteredEntries = useMemo(() => {
    const allowedSub = subCodes.size ? subCodes : (mainCodes.size ? visibleSubCodes : null);
    return allowedSub ? entries.filter(x => allowedSub.has(String(read(x, "subCode", "SubCode") ?? ""))) : entries;
  }, [entries, mainCodes, subCodes, visibleSubCodes]);

  const update = (prefix, nextValue) => {
    const other = selected.filter(x => !x.startsWith(prefix));
    const next = split(nextValue);
    if (prefix === "M:") {
      const chosen = new Set(next.map(x => x.slice(2)));
      const validSub = new Set(sub.filter(x => !chosen.size || chosen.has(String(read(x, "mainCode", "MainCode") ?? ""))).map(getCode));
      const validEntries = new Set(entries.filter(x => validSub.has(String(read(x, "subCode", "SubCode") ?? ""))).map(getCode));
      onChange?.([...other.filter(x => !x.startsWith("S:") && !x.startsWith("E:")),
        ...other.filter(x => x.startsWith("S:") && validSub.has(x.slice(2))),
        ...other.filter(x => x.startsWith("E:") && validEntries.has(x.slice(2))), ...next].join(","));
    } else if (prefix === "S:") {
      const chosen = new Set(next.map(x => x.slice(2)));
      const validEntries = new Set(entries.filter(x => !chosen.size || chosen.has(String(read(x, "subCode", "SubCode") ?? ""))).map(getCode));
      onChange?.([...other.filter(x => !x.startsWith("E:")),
        ...other.filter(x => x.startsWith("E:") && validEntries.has(x.slice(2))), ...next].join(","));
    } else onChange?.([...other, ...next].join(","));
  };

  const fields = [
    { key: "M:", label: ar ? "التصنيف الرئيسي" : "Main category", items: main },
    { key: "S:", label: ar ? "التصنيف الثانوي" : "Subcategory", items: filteredSub },
    { key: "E:", label: ar ? "التصنيف التفصيلي" : "Detailed category", items: filteredEntries },
  ];
  return <div className={styles.levels}>
    {fields.map(field => <div key={field.key} className={styles.level}>
      <BranchMultiSelect
        label={field.label}
        allLabel={error ? (ar ? "تعذر تحميل التصنيفات" : "Categories unavailable") : (ar ? "الكل" : "All")}
        selectedLabel={ar ? "محدد" : "Selected"}
        value={selected.filter(x => x.startsWith(field.key)).join(",")}
        onChange={next => update(field.key, next)}
        options={field.items.map(x => [field.key + getCode(x), getName(x)])}
        searchable searchPlaceholder={ar ? "ابحث داخل التصنيف" : "Search categories"}
        wideMenu maxVisible={400}
      />
    </div>)}
  </div>;
}
