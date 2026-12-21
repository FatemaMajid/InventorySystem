import { useState } from "react";
import { normalize } from "../model/matching";
import EmptyState from "../../../../../components/UI/EmptyState/EmptyState";
import Pager from "./Pager";
import GuideEditor from "./GuideEditor";
import s from "../ItemAnalysis.module.css";
import tableStyles from "../../../components/ComparisonResults/ComparisonTable/ComparisonTable.module.css";
import BranchMultiSelect from "../../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
export default function Guide({ data, t, reload, close, apply }) {
  const { guide, canManage } = data;
  const [kind, setKind] = useState("item");
  const [term, setTerm] = useState("");
  const [group, setGroup] = useState("");
  const [page, setPage] = useState(0);
  const [pageSize, setPageSize] = useState(20);
  const [edit, setEdit] = useState(null);
  const types = {
    main: t("الرئيسية", "Main"),
    sub: t("الثانوية", "Subcategories"),
    item: t("أرقام الدليل", "Guide items"),
  };
  const rows = (kind === "item" ? guide.entries : guide[kind]).filter(
    (r) =>
      (!group || r.subCode === group) &&
      normalize([r.code, r.name, r.alias, r.category].join(" ")).includes(
        normalize(term),
      ),
  );
  const names = Object.fromEntries(
    [...guide.main, ...guide.sub].map((r) => [r.code, r.name]),
  );
  return (
    <section className={s.panel}>
      <div className={s.buttons}>
        <strong>{t("دليل الأصناف", "Item guide")}</strong>
        {Object.entries(types).map(([k, v]) => (
          <button
            key={k}
            className={k === kind ? s.active : ""}
            onClick={() => {
              setKind(k);
              setEdit(null);
              setPage(0);
              setTerm("");
              setGroup("");
            }}
          >
            {v}
          </button>
        ))}
        {canManage && !edit && (
          <button onClick={() => setEdit({})}>{t("إضافة", "Add")}</button>
        )}
        <button onClick={close}>
          {t("العودة للتحليل", "Back to analysis")}
        </button>
      </div>
      {edit ? (
        <GuideEditor
          kind={kind}
          item={edit.item}
          guide={guide}
          t={t}
          cancel={() => setEdit(null)}
          reload={reload}
        />
      ) : (
        <>
          <p className={s.guideHint}>
            {t(
              "أرقام الدليل تشمل عناوين فرعية. مكان الرصيد يُحدَّد من جلسة الجرد.",
              "The guide includes subheadings. Stock location comes from the session.",
            )}
          </p>
          <div className={s.buttons}>
            <input
              type="search"
              placeholder={t("بحث بالاسم أو الرقم", "Name or number")}
              value={term}
              onChange={(e) => {
                setTerm(e.target.value);
                setPage(0);
              }}
            />
            {kind === "item" && (
              <div className={s.guideGroupPicker}><BranchMultiSelect
                hideLabel
                label={t("المجموعة", "Group")}
                single
                allowClear
                allLabel={t("جميع المجموعات", "All groups")}
                options={guide.sub.map((r) => [String(r.code), `${r.code} · ${r.name}`])}
                value={group}
                onChange={(value) => { setGroup(value); setPage(0); }}
              /></div>
            )}
          </div>
          {rows.length ? <div className={`${tableStyles.tableWrapper} ${s.scroll}`}>
            <table className={tableStyles.table}>
              <thead>
                <tr>
                  <th>#</th>
                  <th>{t("الرقم", "Number")}</th>
                  <th>{t("الاسم", "Name")}</th>
                  <th>{t("المجموعة", "Group")}</th>
                  {kind === "item" && (
                    <>
                      <th>{t("الاسم الثاني", "Alias")}</th>
                      <th>{t("التصنيف", "Category")}</th>
                      <th>{t("الوحدة", "Unit")}</th>
                    </>
                  )}
                  <th>{t("الإجراءات", "Actions")}</th>
                </tr>
              </thead>
              <tbody>
                {rows.slice(page * pageSize, (page + 1) * pageSize).map((r, index) => (
                  <tr key={r.code}>
                    <td>{page * pageSize + index + 1}</td>
                    <td>{r.code}</td>
                    <td>{r.name}</td>
                    <td>{names[r.subCode || r.mainCode] || "—"}</td>
                    {kind === "item" && (
                      <>
                        <td>{r.alias}</td>
                        <td>{r.category}</td>
                        <td>{r.unit}</td>
                      </>
                    )}
                    <td>
                      <button className={s.link} onClick={() => apply(kind, r)}>
                        {t("عرض بالجرد", "View inventory")}
                      </button>
                      {canManage && (
                        <button className={s.link} onClick={() => setEdit({ item: r })}>
                          {t("تعديل", "Edit")}
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div> : <EmptyState message={t("لا توجد نتائج", "No results")} />}
          <Pager
            page={page}
            total={rows.length}
            pageSize={pageSize}
            onPage={setPage}
            onPageSize={(value) => {
              setPageSize(value);
              setPage(0);
            }}
          />
        </>
      )}
    </section>
  );
}
