import { useState } from "react";
import { itemSummary, itemInfo } from "../model/itemGroups";
import { display } from "../model/presentation";
import s from "../ItemAnalysis.module.css";
import ui from "../AnalysisLayout.module.css";

function difference(n) {
  return n > 0 ? s.positive : n < 0 ? s.negative : "";
}

export default function ItemGroup({ group, index, t, renderNote, columns, strings }) {
  const [open, setOpen] = useState(false);
  const { records } = group;
  const first = records[0];
  const stats = itemSummary(records);
  const info = itemInfo(records);
  const summary = [stats.unit ?? (strings?.mixedUnits ?? t("وحدات مختلفة", "Mixed units")), stats.before,
    stats.remaining, stats.delta, stats.amount, stats.value, stats.balance];
  return (
    <>
      <tr className={open ? ui.open : ""}>
        <td>{index}</td>
        <td>
          <button type="button" className={ui.expand} aria-expanded={open}
            aria-label={(strings?.branchesFor ?? t("فروع الصنف ", "Branches for ")) + first.code}
            onClick={() => setOpen(!open)}>
            <span aria-hidden="true">{open ? "−" : "+"}</span><bdi>{display(first.code)}</bdi>
          </button>
        </td>
        <td className={ui.name}>
          <bdi>{display(first.name)}</bdi>
          {first.alias && <small><bdi>{first.alias}</bdi></small>}
        </td>
        <td className={ui.category}>{info.expected}</td>
        <td className={ui.category}>{info.category}</td>
        <td className={ui.notes} data-item-review-notes="">
          {info.notes.length || stats.issues
            ? renderNote({ notes: info.notes, issue: stats.issues > 0 })
            : "—"}
        </td>
        {summary.map((value, i) => (
          <td key={i} className={i === 3 || i === 6 ? difference(value) : ""}>
            <bdi>{display(value)}</bdi>
          </td>
        ))}
      </tr>
      {open && (
        <tr className={ui.branchRow} data-item-branches="">
          <td colSpan={columns}>
            <div className={ui.branchNames} aria-label={strings?.branches ?? t("الفروع", "Branches")}>
              {info.branches.map(branch => <bdi key={branch}>{branch}</bdi>)}
            </div>
          </td>
        </tr>
      )}
    </>
  );
}
