export function typeIds(selection) {
  return String(selection) === "1" ? [1] : String(selection) === "2" ? [2] : [2, 1];
}

export function mergeScopes(snapshots) {
  if (snapshots.length === 1) return snapshots[0];
  const merged = key => Array.from(new Map(snapshots.flatMap(s => s[key]).map(x => [x.id, x])).values());
  return {
    ...snapshots[0],
    canManage: snapshots.every(s => s.canManage),
    branches: merged("branches"),
    stores: merged("stores"),
    sessions: merged("sessions"),
    items: snapshots.flatMap(s => s.items),
  };
}
