import { useEffect, useRef, useState } from "react";
import { readScope } from "../services/analysisService";
import { mergeScopes, typeIds } from "../model/periods.js";

export default function useSnapshot(year, type) {
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState(null);
  const requests = useRef(new Map());
  const key = year + "/" + typeIds(type).join(",") + "/" + revision;
  useEffect(() => {
    let alive = true;
    const cache = requests.current;
    const prefix = year + "/" + revision + "/";
    for (const id of cache.keys()) if (!id.startsWith(prefix)) cache.delete(id);
    const timer = setTimeout(() => {
      const tasks = typeIds(type).map(id => {
        const k = prefix + id;
        if (!cache.has(k)) {
          const task = readScope(year, id).catch(error => {
            if (cache.get(k) === task) cache.delete(k);
            throw error;
          });
          cache.set(k, task);
        }
        return cache.get(k);
      });
      Promise.all(tasks).then(data => {
        if (alive) setResult({ key, data: mergeScopes(data) });
      }).catch(() => {
        if (alive) setResult({ key, error: true });
      });
    }, 120);
    return () => {
      clearTimeout(timer);
      alive = false;
    };
  }, [key, year, type, revision]);
  return {
    snapshot: result?.key === key ? result : null,
    reload: () => setRevision(v => v + 1),
  };
}
