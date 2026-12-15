export function reportFileName(disposition, extension = "") {
  const encoded = disposition.match(/(?:^|;)\s*filename\*\s*=\s*UTF-8'[^']*'([^;]+)/i);
  const plain = disposition.match(/(?:^|;)\s*filename\s*=\s*(?:"([^"]*)"|([^;]+))/i);
  let name = plain?.[1] ?? plain?.[2] ?? "";
  if (encoded) {
    try { name = decodeURIComponent(encoded[1].trim().replace(/^"|"$/g, "")); } catch { /* use ordinary filename */ }
  }
  name = Array.from(name, ch => ch.charCodeAt(0) < 32 || ch.charCodeAt(0) === 127 || '<>:"/\\|?*'.includes(ch) ? "-" : ch).join("").trim().replace(/[. ]+$/u, "");
  if (!name) throw new Error("Report filename missing (Content-Disposition).");
  if (extension && !name.toLowerCase().endsWith(`.${extension.toLowerCase()}`)) name += `.${extension}`;
  const chars = Array.from(name);
  // Preserve the report title and trailing export/date information on long selections.
  if (name.length > 220) name = chars.slice(0, 70).join("") + "_..._" + chars.slice(-35).join("");
  return name;
}
