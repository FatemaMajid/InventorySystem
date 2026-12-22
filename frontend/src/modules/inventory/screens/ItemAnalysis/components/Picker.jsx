import { useState } from "react";
import { useLanguage } from "../../../../../context/useLanguage";
import { normalize } from "../model/matching";
import styles from "../ItemAnalysis.module.css";
export default function Picker({
  items,
  label,
  chosen,
  change,
  all,
  t,
  showCode,
}) {
  const { translations } = useLanguage();
  const labels = translations?.itemAnalysisPicker;
  const [term, setTerm] = useState("");
  const [open, setOpen] = useState(false);
  const caption =
    items
      .filter((o) => chosen.includes(o.id))
      .map((o) => showCode ? o.id + " – " + o.name : o.name)
      .join("، ") || all;
  return (
    <details
      className={styles.picker}
      name="inventory-item-options"
      onToggle={(e) => setOpen(e.currentTarget.open)}
      onKeyDown={(event) => {
        if (event.key === "Escape") event.currentTarget.open = false;
      }}
    >
      <summary aria-label={label + ": " + caption} title={caption}>{caption}</summary>
      {open && <div className={styles.menu}>
        <input
          type="search"
          value={term}
          placeholder={labels?.search ?? t("بحث…", "Search…")}
          aria-label={label}
          onChange={(e) => setTerm(e.target.value)}
        />
        <button
          onClick={() => {
            change([]);
            setTerm("");
          }}
        >
          {all} ({items.length})
        </button>
        <div className={styles.choices}>
          {items
            .filter((o) =>
              normalize([o.name, o.alias, o.id].filter(Boolean).join(" ")).includes(normalize(term)),
            )
            .map((o) => (
              <label key={o.id}>
                <input
                  type="checkbox"
                  checked={chosen.includes(o.id)}
                  onChange={(e) =>
                    change(
                      e.target.checked
                        ? [...chosen, o.id]
                        : chosen.filter((v) => v !== o.id),
                    )
                  }
                />
                {o.name}
                {showCode && <bdi>{o.id}</bdi>}
              </label>
            ))}
        </div>
        <button
          className={styles.active}
          onClick={(e) => {
            e.currentTarget.closest("details").open = false;
            setTerm("");
          }}
        >
          {labels?.done ?? t("تم", "Done")}
        </button>
      </div>}
    </details>
  );
}
