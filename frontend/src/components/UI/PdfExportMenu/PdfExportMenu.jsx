import { useEffect, useRef, useState } from "react";
import { useLanguage } from "../../../context/useLanguage";
import Icon from "../Icon/Icon";
import styles from "./PdfExportMenu.module.css";

export default function PdfExportMenu({ label, disabled = false, onExport, className = "", recommendations = false, filteredComparison = false }) {
  const { translations, direction } = useLanguage();
  const t = translations.pdfExportMenu;
  const [open, setOpen] = useState(false);
  const root = useRef(null);
  const trigger = useRef(null);
  const visible = open && !disabled;
  useEffect(() => {
    if (!visible) return;
    const close = event => { if (!root.current?.contains(event.target)) setOpen(false); };
    const key = event => { if (event.key === "Escape") { setOpen(false); trigger.current?.focus(); } };
    document.addEventListener("pointerdown", close);
    document.addEventListener("keydown", key);
    return () => { document.removeEventListener("pointerdown", close); document.removeEventListener("keydown", key); };
  }, [visible]);
  const choose = format => { setOpen(false); trigger.current?.focus(); onExport?.(format); };
  return <div className={styles.root} ref={root} dir={direction} onBlur={event => { if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false); }}>
    <button ref={trigger} type="button" className={`${styles.trigger} ${className}`} disabled={disabled} aria-expanded={visible} onClick={() => setOpen(v => !v)}>
      <Icon name="reports" size={17}/><span>{label}</span><Icon name="chevronDown" size={14}/>
    </button>
    {visible && <div className={styles.menu}>
      <button type="button" onClick={() => choose("pdf")}>{t.full}</button>
      <button
        type="button"
        title={filteredComparison ? t.filteredExecutive : t.scope}
        onClick={() => choose(filteredComparison ? "filtered-summary" : "executive")}
      >
        {filteredComparison ? t.filteredExecutive : t.executive}
      </button>
      {recommendations && <button type="button" title={t.scope} onClick={() => choose("recommendations")}>{t.recommendations}</button>}
    </div>}
  </div>;
}
