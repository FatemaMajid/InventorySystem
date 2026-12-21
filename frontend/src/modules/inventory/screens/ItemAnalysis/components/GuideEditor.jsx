import { useState } from "react";
import { saveGuide } from "../services/analysisService";
import s from "../ItemAnalysis.module.css";

export default function GuideEditor({ kind, item, guide, t, cancel, reload }) {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const [paste, setPaste] = useState("");
  async function submit(event) {
    event.preventDefault();
    const form = Object.fromEntries(new FormData(event.currentTarget));
    const rows = paste.trim()
      ? paste
          .trim()
          .split(/\r?\n/)
          .map((line) => {
            const [code, name, alias, category, unit, ...extra] =
              line.split("\t");
            return {
              code: extra.length ? "" : code.trim(),
              name,
              alias,
              category,
              unit,
            };
          })
      : [{ ...form, previousName: item?.name }];
    if (
      !window.confirm(
        t(
          "حفظ التغييرات في الدليل؟ عدد السجلات ",
          "Save guide changes? Records ",
        ) + rows.length,
      )
    )
      return;
    setPending(true);
    try {
      await saveGuide(kind, rows);
      reload();
    } catch {
      setError(
        t(
          "لم يُحفظ التعديل. تحققي من الرقم والتكرار والتصنيف ثم حدّثي الصفحة.",
          "Save failed. Check the prefix, duplicates and current record.",
        ),
      );
    } finally {
      setPending(false);
    }
  }
  const fields = {
    code: t("الرقم", "Number"),
    name: t("الاسم", "Name"),
    alias: t("الاسم الثاني", "Alias"),
    category: t("التصنيف", "Category"),
    unit: t("الوحدة", "Unit"),
  };
  return (
    <form onSubmit={submit}>
      <div className={s.guideForm}>
        {Object.keys(fields)
          .filter((k) => kind === "item" || ["code", "name"].includes(k))
          .map((k) => (
            <label key={k}>
              {fields[k]}
              <input
                name={k}
                readOnly={!!item && k === "code"}
                required={["code", "name"].includes(k)}
                defaultValue={item?.[k] || ""}
                disabled={!!paste.trim()}
              />
            </label>
          ))}
        {kind === "sub" && (
          <label>
            {t("الرئيسي", "Main category")}
            <select name="parent" defaultValue={item?.mainCode}>
              {guide.main
                .filter((c) => !item || item.mainCode === c.code)
                .map((c) => (
                  <option key={c.code} value={c.code}>
                    {c.name}
                  </option>
                ))}
            </select>
          </label>
        )}
      </div>
      {!item && kind === "item" && (
        <label>
          {t(
            "أو الصقي من Excel بدون عناوين بالترتيب أعلاه. للإضافة فقط.",
            "Or paste Excel rows in the order above without headers. New numbers only.",
          )}
          <textarea
            rows={5}
            value={paste}
            onChange={(e) => setPaste(e.target.value)}
          />
        </label>
      )}
      <div className={s.buttons}>
        <button className={s.active} disabled={pending}>
          {t("حفظ", "Save")}
        </button>
        <button type="button" onClick={cancel} disabled={pending}>
          {t("إلغاء", "Cancel")}
        </button>
        {error}
      </div>
    </form>
  );
}
