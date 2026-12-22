import { groupedExcelRows } from "./groupedExcelRows.js";
import { workbook, archive } from "./workbook.js";
import {
  detailHeaders,
  detailRow,
  groupHeaders,
  groupRow,
} from "../model/presentation.js";

const notesBesideClassification = values => {
  const cells = [...values];
  if (cells.length !== 13) throw new Error("Unexpected item-analysis detail column count");
  cells.splice(6, 0, cells.pop());
  return cells;
};

export function createReport({
  mode,
  t,
  text,
  translations,
  title,
  subtitle,
  rows,
  groups,
  stats,
  expanded,
}) {
  const withPeriod = (values, type, date) => [...values.slice(0,-1), type, date, values.at(-1)];
  if (mode === "details" && Array.isArray(rows) && groupedExcelRows) {
    return [[title], [subtitle], notesBesideClassification(detailHeaders(t, translations)), ...groupedExcelRows(rows, text).map(notesBesideClassification)];
  }
  const table =
    mode === "details"
      ? [withPeriod(notesBesideClassification(detailHeaders(t, translations)), t("نوع الجرد", "Count type"), t("تاريخ الجرد", "Count date")),
        ...rows.map(i => withPeriod(notesBesideClassification(detailRow(i, text)), text.types?.[i.inventoryType] ?? "", i.date?.slice(0, 10) ?? ""))]
      : [
          groupHeaders(t, mode, translations),
          ...groups.flatMap((g) => [
            groupRow(g, t),
            ...(!expanded.includes(g.id)
              ? []
              : g.children.map((child) =>
                  groupRow({ ...child, name: g.name + " / " + child.name }, t),
                )),
          ]),
          groupRow({ name: t("الإجمالي", "Total"), stats }, t),
        ];
  return [[title], [subtitle], ...table];
}
export function download(matrix, rtl) {
  const link = document.createElement("a");
  link.href = URL.createObjectURL(workbook(matrix, rtl));
  link.download =
    matrix[0][0].replace(/[\\/:*?"<>|]/g, "-").slice(0, 135) + ".xlsx";
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1500);
}

// Existing API client supplies authentication and download errors, while the
// server renders the official QuestPDF template from inventory data.
export async function exportPdf(requests, fileName) {
  const { default: apiClient } = await import("../../../../../services/api/apiClient.js");
  if (!requests.length) throw new Error("No matching count sessions");
  const files = {};
  let blob;
  for (const selection of requests) {
    blob = await apiClient.post("/api/ItemAnalysis/export/pdf", selection, { responseType: "blob" });
    if (requests.length > 1) {
      const name = selection.type === 2 ? "Annual.pdf" : "Semiannual.pdf";
      files[name] = new Uint8Array(await blob.arrayBuffer());
    }
  }
  const combined = requests.length > 1;
  if (combined) blob = await archive(files);
  const url = URL.createObjectURL(blob);
  try {
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName.replace(/[\\/:*?"<>|]/g, "-").slice(0, 170) + (combined ? ".zip" : ".pdf");
    document.body.append(link);
    link.click();
    link.remove();
  } finally {
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
}
