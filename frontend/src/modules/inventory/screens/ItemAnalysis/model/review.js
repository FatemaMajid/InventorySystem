export const reviewKinds = ["valid", "wrong", "missing", "location", "pending", "other"];
export function reviewLabels(t) {
  return {
    valid: t("حالة مبررة", "Justified"),
    wrong: t("تصنيف يتطلب تصحيحاً", "Classification correction required"),
    missing: t("بيانات تتطلب استكمالاً", "Missing data"),
    location: t("موقع يتطلب معالجة", "Location correction required"),
    pending: t("مراجعة إضافية", "Further review"),
    other: t("أخرى – تتطلب متابعة", "Other – follow-up required"),
  };
}
export function parseReview(note) {
  if (!note) return null;
  const match = /^\[V87:(valid|wrong|missing|location|pending|other)\](?: (.*))?$/s.exec(note);
  return match ? { kind: match[1], note: match[2] || "" } : { kind: "valid", note };
}
export function reviewState(decision, fallback, linkIssue) {
  if (linkIssue) return "review";
  if (!decision) return fallback;
  return decision.kind === "valid" ? "accepted" : decision.kind === "pending" ? "pending" : "followup";
}
