export function normalize(text) {
  return String(text ?? "")
    .replace(/[٠-٩۰-۹]/g, (c) => c.charCodeAt(0) - (c.charCodeAt(0) >= 1776 ? 1776 : 1632))
    .normalize("NFKC")
    .toLowerCase()
    .replace(/[أإآ]/g, "ا")
    .replace(/[ىی]/g, "ي")
    .replace(/ة/g, "ه")
    .replace(/ـ|\p{M}/gu, "")
    .replace(/[^\p{L}\p{N}]+/gu, " ")
    .trim();
}

// Strip supplier/model ranges from guide labels, not from item codes.
const categoryText = (value) => normalize(String(value ?? "").replace(/[A-Za-z]+\s*-?\s*\d+(?:\s*-+\s*\d+)*/g, " ").replace(/[A-Za-z]+\s*-+\s*$/g, ""));
const words = (value) => categoryText(value).split(" ").filter(Boolean).map((w) => w.replace(/^ال(?=.{3,})/, ""));
const key = (value) => [...new Set(words(value))].sort().join(" ");
export function makeAuditor(guide) {
  const mainCodes = guide.main.map((row) => row.code);
  const catalog = Object.fromEntries(
    [...guide.main, ...guide.sub].map((r) => [r.code, r.name]),
  );
  const parentsByCode = new Map(guide.sub.map((r) => [r.code, r.mainCode]));
  const department = (id) => parentsByCode.get(id) ?? id;
  const labels = Object.entries(catalog)
    .filter(([id]) => id !== "?")
    .map(([id, label]) => [id, categoryText(label)]);
  const exactLabels = new Map();
  const labelWords = new Map();
  const categories = new Map();
  for (const [id, label] of labels) {
    const k = key(label);
    if (!exactLabels.has(k)) exactLabels.set(k, []);
    exactLabels.get(k).push(id);
    labelWords.set(id, words(label));
  }
  const seasons = {
    1: /(?:^| )(?:ال)?(?:شتوي|شتويه|winter)(?: |$)/,
    2: /(?:^| )(?:ال)?(?:صيفي|صيفيه|summer)(?: |$)/,
  };
  const groups = [
    ["1", seasons["1"]],
    ["2", seasons["2"]],
    ["3", /(?:^| )(?:ال)?(?:مفروشات|furnishings)(?: |$)/],
    ["4", /(?:^| )(?:ال)?(?:احذيه|footwear)(?: |$)/],
    ["5", /(?:^| )(?:ال)?(?:حقائب|bags)(?: |$)/],
    ["7", /(?:^| )(?:ال)?عروض (?:ال)?خاصه(?: |$)/],
    ["8", /(?:^| )(?:ال)?تحفيات(?: |$)/],
    ["9", /(?:^| )(?:ال)?لوازم والعاب (?:ال)?اطفال(?: |$)/],
    ["999", /(?:^| )اصناف (?:ال)?فروع(?: |$)/],
  ];

  function identify(text, main) {
    const exact = exactLabels.get(key(text));
    if (exact) return exact;
    if (main === "999" && text.startsWith("اصناف ")) {
      const branch = key(text.replace(/^اصناف (?:فرع )?/, ""));
      const branchWords = new Set(branch.split(" "));
      return labels
        .filter(
          ([id, label]) =>
            id.startsWith("999") &&
            id.length === 5 &&
            words(label.replace(/^اصناف (?:فرع )?/, "")).every((word) => branchWords.has(word)),
        )
        .map(([id]) => id);
    }
    // Ignore intervening product and supplier words in compound classifications.
    const tokens = new Set(words(text));
    const season = Object.keys(seasons).filter((id) => seasons[id].test(text));
    const audience = [
      ["بيبي", "11", null],
      ["ولادي", "111", "211"],
      ["شبابي", "1113", "2113"],
      ["بناتي", "112", "212"],
      ["نسائي", "12", "22"],
      ["رجالي", "13", "23"],
    ].filter(([word]) => tokens.has(word));
    if (season.length > 1) return [];
    if (
      season.length === 1 &&
      audience.length === 1 &&
      !groups.slice(2).some(([, pattern]) => pattern.test(text))
    ) {
      return [audience[0][Number(season[0])] || season[0]];
    }
    // Audience-only labels are compatible with the coded season, provided
    // no explicit conflicting season or department is present.
    if (season.length === 0 && audience.length === 1 &&
        (main === "1" || main === "2") &&
        !groups.slice(2).some(([, pattern]) => pattern.test(text))) {
      const expected = audience[0][Number(main)];
      if (expected && catalog[expected]) return [expected];
    }
    const matches = labels.filter(
      ([id]) =>
        !mainCodes.includes(id) &&
        !id.startsWith("999") &&
        labelWords.get(id).length > 0 && labelWords.get(id).every((word) => tokens.has(word)),
    );
    const parents = groups
      .filter(([, pattern]) => pattern.test(text))
      .map(([id]) => id);
    if (!matches.length) return parents;
    if (matches.some(([id]) => id.startsWith("4")) && parents[0] === "4") {
      return matches.map(([id]) => id);
    }
    const ids = matches.map(([id]) => id);
    return [
      ...ids,
      ...parents.filter((p) => !ids.some((id) => department(id) === p)),
    ];
  }

  function compareCategory(item) {
    const { main, sub, category } = item;
    const text = categoryText(category);
    if (main === "?" || !text) return "unknown";
    const cacheKey = JSON.stringify([main, text]);
    if (!categories.has(cacheKey)) categories.set(cacheKey, [...new Set(identify(text, main))]);
    const ids = categories.get(cacheKey);
    // An explicit expected label can coexist with its parent label. Do not
    // accept conflicting departments or sibling categories merely by prefix.
    if (ids.includes(sub) && ids.every((id) => id === sub || id === main)) return "match";
    // Shared guide descriptions include swimwear (24 and 707) and cookware.
    if (
      ids.length > 1 &&
      ids.includes(sub) &&
      ids.every((k) => key(catalog[k]) === key(text))
    )
      return "match";
    if (ids.length !== 1) return "unknown";
    const id = ids[0];
    if (id === sub) return "match";
    if (sub === "706" && ["310", "7", "3"].includes(id)) return "exception";
    if (id === main) return "parent";
    if (!sub && department(id) === main) return "unknown";
    return "mismatch";
  }

  const reference = new Map(guide.entries.map((r) => [normalize(r.code), r]));
  return function audit(item) {
    const state = compareCategory(item);
    const names = normalize([item.name, item.alias].filter(Boolean).join(" "));
    const nameConflict =
      (item.main === "1" || item.main === "2") &&
      !seasons[item.main].test(names) &&
      seasons[item.main === "1" ? "2" : "1"].test(names);
    let result = state;
    if (state === "unknown" && !item.category?.trim()) result = "missing";
    if (state === "mismatch" || nameConflict) result = "review";
    else if (item.sub === "706" && state !== "unknown") result = "exception";
    const entry = reference.get(normalize(item.code));
    const itemNames = [item.name, item.alias].map(normalize).filter(Boolean);
    const guideConflict =
      entry &&
      ![entry.name, entry.alias]
        .map(normalize)
        .filter(Boolean)
        .some((x) => itemNames.includes(x));
    if (guideConflict) result = "review";
    return { result, state, nameConflict, guideConflict, entry };
  };
}
