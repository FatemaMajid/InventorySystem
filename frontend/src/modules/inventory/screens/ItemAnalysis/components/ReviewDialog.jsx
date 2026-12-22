import { useEffect, useRef, useState } from "react";
import { reviewKinds, reviewLabels } from "../model/review.js";
import s from "../ItemAnalysis.module.css";

export default function ReviewDialog({ t, records, text, strings, busy, error, save, close }) {
  const dialog = useRef(null);
  const [location, setLocation] = useState(records.length === 1 ? "0" : "");
  const row = records[location];
  const item = records[0];
  const label = line => [line.location, text.types[line.inventoryType], line.date?.slice(0, 10)].filter(Boolean).join(" · ");
  const [kind, setKind] = useState("");
  const [note, setNote] = useState("");
  const labels = reviewLabels(t);
  useEffect(() => { const element = dialog.current; element.showModal(); return () => element.close(); }, []);
  const required = kind === "other" || kind === "valid";
  return (
    <dialog ref={dialog} className={s.reviewDialog} onCancel={(event) => { event.preventDefault(); if (!busy) close(); }}>
      <form onSubmit={(event) => { event.preventDefault(); if (row && kind && (!required || note.trim()) && !busy) save(row, kind, note.trim()); }}>
        <h3>{(strings?.title ?? t("مراجعة الصنف", "Review item"))}</h3>
        <p><bdi>{item.code} – {item.name}</bdi></p>
        {records.length === 1 ? <p>{label(item)}</p> : (
          <label>{(strings?.record ?? t("سجل الجرد", "Inventory record"))}
            <select required value={location} disabled={busy} onChange={event => {
              setLocation(event.target.value);
              setKind("");
              setNote("");
            }}>
              <option value="">{(strings?.chooseLocation ?? t("اختاري الفرع والمستودع", "Choose branch and warehouse"))}</option>
              {records.map((line, i) => (
                <option key={line.detailId} value={i}>{label(line)} · #{line.detailId}</option>
              ))}
            </select>
          </label>
        )}
        {row?.reason && <p>{row.reason}</p>}
        <fieldset disabled={busy || !row}>
          <legend>{(strings?.outcome ?? t("نتيجة المراجعة", "Review outcome"))}</legend>
          {reviewKinds.map((value) => <label key={value}><input type="radio" name="outcome" value={value} checked={kind === value} onChange={() => setKind(value)} required />{labels[value]}</label>)}
        </fieldset>
        <label>{(strings?.notes ?? t("ملاحظات المراجعة", "Review notes"))}
          <textarea value={note} onChange={(event) => setNote(event.target.value)} maxLength={380} required={required} disabled={busy || !row} rows={3} />
        </label>
        {error && <p role="alert">{error}</p>}
        <div className={s.buttons}>
          <button type="submit" className={s.active} disabled={busy || !row || !kind || (required && !note.trim())}>{(strings?.save ?? t("حفظ المراجعة", "Save review"))}</button>
          <button type="button" disabled={busy} onClick={close}>{(strings?.cancel ?? t("إلغاء", "Cancel"))}</button>
        </div>
      </form>
    </dialog>
  );
}
