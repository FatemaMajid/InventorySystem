import { itemKey } from "./itemKey.js";
import { parseReview, reviewLabels, reviewState } from "./review.js";
import { makeAuditor, normalize } from "./matching.js";

export const emptyFilters = {
  main: [],
  sub: [],
  detail: [],
  branch: [],
  store: [],
  unit: [],
  q: "",
  status: "all",
};
const includes = (list, id) => !list.length || list.includes(id);
const sorted = (a, b) => a.code.localeCompare(b.code, "en", { numeric: true });
const formatter = new Intl.NumberFormat("en-US", { maximumFractionDigits: 3 });
export const number = n => n == null ? "—" : formatter.format(n);

export function prepare(data, t) {
  const audit = makeAuditor(data.guide);
  const byCode = new Map(
    [...data.guide.main, ...data.guide.sub].map((c) => [c.code, c.name]),
  );
  const branches = [...data.branches].sort(sorted);
  const name = (location) =>
    t(location.arabic, location.english || location.arabic);
  const locations = branches.map((b) => ({
    id: b.id,
    name: name(b),
    stores: data.stores
      .filter((w) => w.parent === b.code)
      .sort(sorted)
      .map((w) => ({
        id: w.id,
        name: name(w),
        session: data.sessions.find((s) => s.store === w.id),
      })),
  }));
  const stores = new Map(locations.flatMap(b => b.stores.map(w => [
    w.id, { branch: b.id, branchName: b.name, store: w.id, location: b.name + " / " + w.name },
  ])));
  const map = new Map(data.sessions.map(session => [session.id, {
    ...stores.get(session.store), inventoryType: session.type, date: session.date,
  }]));
  const lines = data.items.map(
    ({ item, main, sub, note, decision, signature, locationStatus, itemLocationId }) => {
      const row = {
        ...item,
        itemKey: itemKey(item),
        main,
        sub,
        signature,
        locationStatus,
        itemLocationId,
        decision,
        ...map.get(item.session),
      };
      const check = audit(row);
      const linkIssue = locationStatus && locationStatus !== "Linked";
      const reviewed = parseReview(decision);
      const state = reviewState(reviewed, check.result, linkIssue);
      const issue = ["review", "unknown", "missing", "pending", "followup"].includes(state);
      const expected =
        byCode.get(sub) || byCode.get(main) || t("خارج الدليل", "Unmapped");
      const notes = [];
      if (linkIssue) {
        const reasons = {
          MissingLocation: t("الصنف غير مربوط بموقع الجرد", "Item location missing"),
          StoreMismatch: t("المستودع لا يتبع فرع الجلسة", "Branch and store conflict"),
          Stale: t("ربط الدليل يحتاج تحديث", "Refresh catalog link"),
          Unlinked: t("تفصيل الجرد غير مربوط", "Missing detail link"),
        };
        notes.push(reasons[locationStatus] || t("راجعي الموقع", "Check location"));
      }
      if (check.state === "mismatch")
        notes.push(
          t(
            "التصنيف لا يطابق رقم الصنف",
            "Category conflicts with item number",
          ) + ": " + t("المتوقع", "Expected") + " «" + expected + "»، " + t("المسجل", "Recorded") + " «" + item.category + "».",
        );
      if (main === "?") {
        notes.push(t("رقم الصنف خارج الدليل", "Item number outside the guide"));
      }
      if (!item.category?.trim()) {
        notes.push(t("لا يوجد تصنيف مسجل للصنف", "No recorded category"));
      } else if (check.state === "unknown" && main !== "?") {
        notes.push(
          t("التصنيف المسجل غير واضح أو غير كافٍ للتحقق", "Recorded category cannot be verified") + ": «" + item.category + "». " + t("لا يمكن تأكيد توافقه مع", "Cannot confirm compatibility with") + " «" + expected + "».",
        );
      }
      if (check.nameConflict)
        notes.push(
          t("موسم الاسم يخالف رقم الصنف", "Name conflicts with season"),
        );
      if (check.guideConflict)
        notes.push(
          t("اسم الصنف لا يطابق الدليل؛ الاسم في الدليل", "Name differs from guide; guide name") + ": " + check.entry.name,
        );
      if (note) notes.push(note);
      if (decision) {
        notes.push(reviewLabels(t)[reviewed.kind] + (reviewed.note ? ": " + reviewed.note : ""));
      }
      if (issue && !notes.length) {
        notes.push(t("يحتاج الصنف إلى التحقق من التصنيف", "Item classification requires verification"));
      }
      const reasons = [...new Set(notes)];
      return {
        ...row,
        expected,
        state,
        issue,
        unit: item.unit || "—",
        notes: reasons,
        reason: reasons.join(" • "),
        term: [item.name, item.alias, item.code].map(normalize),
      };
    },
  );
  const main = data.guide.main.map((c) => ({ id: c.code, name: c.name }));
  if (lines.some((i) => i.main === "?"))
    main.push({ id: "?", name: t("خارج الدليل", "Unmapped") });
  const parentBySub = new Map(data.guide.sub.map((s) => [s.code, s.mainCode]));
  const detail = data.guide.entries.map((entry) => ({
    id: normalize(entry.code),
    name: entry.name,
    alias: entry.alias,
    sub: entry.subCode,
    parent: parentBySub.get(entry.subCode),
    heading: !entry.unit?.trim() && normalize(entry.name).startsWith("اصناف "),
  }));
  // Detailed guide headings are prefixes only within their own resolved section.
  const headingsBySub = new Map();
  for (const entry of detail) {
    if (!entry.heading || !detail.some((child) =>
      child.sub === entry.sub && child.id.length > entry.id.length && child.id.startsWith(entry.id)
    )) continue;
    const headings = headingsBySub.get(entry.sub) || [];
    headings.push(entry);
    headingsBySub.set(entry.sub, headings);
  }
  const byDetail = new Map(detail.map((d) => [d.id, d]));
  for (const line of lines) {
    const code = normalize(line.code);
    const exact = byDetail.get(code);
    line.detail = [
      ...(exact && exact.sub === line.sub ? [exact.id] : []),
      ...(headingsBySub.get(line.sub) || [])
        .filter((d) => d.id !== code && code.startsWith(d.id))
        .map((d) => d.id),
    ];
  }
  return {
    locations,
    lines,
    main,
    detail,
    sub: data.guide.sub.map((s) => ({
      id: s.code,
      parent: s.mainCode,
      name: s.name,
    })),
    units: [...new Set(lines.map((i) => i.unit))].map((id) => ({
      id,
      name: id,
    })),
  };
}

export function options(model, f) {
  return {
    main: model.main,
    sub: model.sub.filter((s) => includes(f.main, s.parent)),
    detail: model.detail.filter(
      (d) => includes(f.main, d.parent) && includes(f.sub, d.sub),
    ),
    branch: model.locations,
    store: model.locations
      .filter((b) => includes(f.branch, b.id))
      .flatMap((b) =>
        b.stores.map((s) => ({ id: s.id, name: b.name + " / " + s.name })),
      ),
    unit: model.units,
  };
}
export function change(model, f, key, value) {
  const next = { ...f, [key]: value };
  const child = { main: "sub", branch: "store" }[key];
  if (child) {
    const valid = new Set(options(model, next)[child].map((o) => o.id));
    next[child] = f[child].filter((id) => valid.has(id));
  }
  if (key === "main" || key === "sub") {
    const valid = new Set(options(model, next).detail.map((o) => o.id));
    next.detail = f.detail.filter((id) => valid.has(id));
  }
  return next;
}
export function filterLines(lines, f) {
  const q = normalize(f.q);
  return lines.filter(
    (row) =>
      ["branch", "store", "main", "sub", "unit"].every((k) =>
        includes(f[k], row[k]),
      ) &&
      (!f.detail.length || row.detail.some((id) => f.detail.includes(id))) &&
      (!q || row.term.some((field) => field.includes(q))),
  );
}
export function statusMatches(row, status) {
  if (status === "all") return true;
  if (status === "issues") return row.issue;
  if (status === "matched") return !row.issue;
  return row.state === status;
}

export function totals(rows) {
  const sum = (key, scale, quantity) => {
    if (
      !rows.length ||
      rows.some((r) => quantity && r[key] == null && r[quantity])
    )
      return null;
    return (
      rows.reduce((n, r) => n + Math.round((r[key] ?? 0) * scale), 0) / scale
    );
  };
  const mixed = new Set(rows.map((i) => i.unit)).size > 1;
  const before = mixed ? null : sum("before", 1000),
    remaining = mixed ? null : sum("remaining", 1000);
  const amount = sum("beforeValue", 100, "before"),
    value = sum("remainingValue", 100, "remaining");
  return {
    count: new Set(rows.map(i => i.itemKey ?? itemKey(i))).size,
    records: rows.length,
    issues: rows.filter((r) => r.issue).length,
    before,
    remaining,
    amount,
    value,
    delta: before == null ? null : +(remaining - before).toFixed(3),
    balance:
      amount == null || value == null ? null : +(value - amount).toFixed(2),
    ratio: before > 0 ? +((100 * remaining) / before).toFixed(2) : null,
  };
}

export function groupRows(model, lines, f, mode) {
  const local = mode === "branches";
  const key = local ? "branch" : "main",
    child = local ? "store" : "sub";
  const groups = local ? model.locations : model.main;
  return groups
    .filter((g) => includes(f[key], g.id))
    .map((g) => {
      const rows = lines.filter((row) => row[key] === g.id);
      const items = local
        ? g.stores
        : model.sub.filter((s) => s.parent === g.id);
      const children = items
        .filter((c) => includes(f[child], c.id))
        .map((c) => {
          const matching = rows.filter((r) => r[child] === c.id);
          return {
            id: c.id,
            name: c.name,
            filter: { [key]: [g.id], [child]: [c.id] },
            stats: totals(matching),
            missing: local && !c.session,
          };
        })
        .filter((c) => local || c.stats.count);
      if (!local && rows.some((r) => !r.sub))
        children.push({
          id: "",
          name: "—",
          filter: { main: [g.id], sub: [""] },
          stats: totals(rows.filter((i) => !i.sub)),
        });
      return {
        id: g.id,
        name: g.name,
        stats: totals(rows),
        children,
        filter: { [key]: [g.id] },
        missing: local && children.every((c) => c.missing),
      };
    })
    .filter((g) =>
      local ? !f.store.length || g.children.length : g.stats.count,
    );
}
