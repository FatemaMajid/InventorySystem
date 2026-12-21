// Codes are identifiers. Keep leading zeros and punctuation intact.
export function itemKey(row) {
  const code = String(row.code ?? "").trim().replace(/[٠-٩۰-۹]/g, digit =>
    String(digit.charCodeAt(0) - (digit.charCodeAt(0) >= 1776 ? 1776 : 1632)));
  return code ? "code:" + code : "record:" + row.detailId;
}
