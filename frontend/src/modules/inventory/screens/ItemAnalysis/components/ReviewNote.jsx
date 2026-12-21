import s from "../ItemAnalysis.module.css";

export default function ReviewNote({ row, text }) {
  if (!row.issue && !row.notes?.length) return null;
  const notes = row.notes?.length ? row.notes : [text.states.issues];

  return (
    <div className={s.reviewNote}>
      {notes.map((note) => (
        <span key={note}>{note}</span>
      ))}
    </div>
  );
}
