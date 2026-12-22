import { number } from "./analysis.js";
export function labels(t, translations) {
  if (translations?.itemAnalysisPresentation) return translations.itemAnalysisPresentation;
  return {
    modes: {
      details: t("تفاصيل الأصناف", "Items"),
      sections: t("ملخص الأقسام", "Categories"),
      branches: t("مقارنة الفروع", "Branches"),
    },
    fields: {
      main: t("الصنف الرئيسي", "Main category"),
      sub: t("الصنف الثانوي", "Subcategory"),
      detail: t("التصنيف التفصيلي", "Detailed category"),
      branch: t("فرع الجرد", "Branch"),
      store: t("المستودع", "Store"),
      unit: t("الوحدة", "Unit"),
    },
    states: {
      all: t("الكل", "All"),
      matched: t("مطابق", "Matched"),
      issues: t("تحتاج مراجعة", "Needs review"),
      match: t("مطابقة تامة", "Matched"),
      parent: t("تطابق الرئيسي فقط", "Main only"),
      review: t("تعارض", "Conflict"),
      unknown: t("غير محسومة", "Uncertain"),
      missing: t("بلا تصنيف", "Missing"),
      exception: t("استثناء معتمد", "Exception"),
      accepted: t("تمت المراجعة – حالة مبررة", "Reviewed – justified"),
      followup: t("تمت المراجعة – يتطلب معالجة", "Reviewed – action required"),
      pending: t("بانتظار مراجعة إضافية", "Further review pending"),
    },
    types: [
      t("كل الأنواع", "All types"),
      t("نصف سنوي", "Semiannual"),
      t("سنوي", "Annual"),
    ],
  };
}
export function detailHeaders(t, translations) {
  const h = translations?.itemAnalysisHeaders?.detailHeaders;
  if (h) return [h.code, h.name, h.alias, h.location, h.treeCategory, h.classificationCategory, h.unit, h.before, h.remaining, h.quantityChange, h.beforeValue, h.remainingValue, h.notes];
  return [
    t("رقم الصنف", "Item no."),
    t("اسم الصنف", "Name"),
    t("اسم الصنف الثاني", "Other name"),
    t("الفرع والمستودع", "Branch / store"),
    t("التصنيف حسب شجرة الأصناف", "Category by item tree"),
    t("التصنيف حسب تصنيف الأصناف", "Category by item classification"),
    t("الوحدة", "Unit"),
    t("قبل الجرد", "Before"),
    t("المتبقي", "Remaining"),
    t("فرق الكمية", "Change"),
    t("القيمة قبل الجرد", "Value before"),
    t("قيمة المتبقي", "Value remaining"),
    t("الملاحظة", "Notes"),
  ];
}
export function detailRow(i) {
  return [
    i.code,
    i.name,
    i.alias,
    i.location,
    i.expected,
    i.category,
    i.unit,
    i.before ?? 0,
    i.remaining ?? 0,
    +((i.remaining ?? 0) - (i.before ?? 0)).toFixed(3),
    i.beforeValue ?? (i.before ? null : 0),
    i.remainingValue ?? (i.remaining ? null : 0),
    i.reason || "—",
  ];
}
export function groupHeaders(t, mode, translations) {
  const h = translations?.itemAnalysisHeaders?.groupHeaders;
  if (h) return [mode === "branches" ? h.branches : h.categories, h.items, h.before, h.remaining, h.quantityChange, h.remainingRatio, h.beforeValue, h.remainingValue, h.valueChange, h.review];
  return [
    mode === "branches"
      ? t("الفرع / المستودع", "Branch / store")
      : t("القسم / الصنف", "Category"),
    t("الأصناف", "Items"),
    t("قبل الجرد", "Before"),
    t("المتبقي", "Remaining"),
    t("فرق الكمية", "Change"),
    t("نسبة المتبقي", "Remaining %"),
    t("القيمة قبل الجرد", "Value before"),
    t("قيمة المتبقي", "Value remaining"),
    t("فرق القيمة", "Value change"),
    t("للمراجعة", "Review"),
  ];
}
export function groupRow(group, t) {
  const s = group.stats;
  if (!s.count)
    return [
      group.name,
      group.missing
        ? t("لا توجد جلسة جرد", "No session")
        : t("لا توجد نتائج", "No records"),
    ];
  return [
    group.name,
    s.count,
    s.before,
    s.remaining,
    s.delta,
    s.ratio == null ? "—" : number(s.ratio) + "%",
    s.amount,
    s.value,
    s.balance,
    s.issues,
  ];
}
export const display = (x) => (typeof x === "number" ? number(x) : x || "—");
