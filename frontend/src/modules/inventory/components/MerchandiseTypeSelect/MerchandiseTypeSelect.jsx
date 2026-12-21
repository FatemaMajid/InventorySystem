import { useLanguage } from "../../../../context/useLanguage";

const groupOptions = [
  {
    label: "merchandiseWinterGroup",
    options: [
      ["Winter", "merchandiseAllWinter"],
      ["11", "merchandiseBabyWinter"],
      ["12", "merchandiseWomenWinter"],
      ["13", "merchandiseMenWinter"],
    ],
  },
  {
    label: "merchandiseSummerGroup",
    options: [
      ["Summer", "merchandiseAllSummer"],
      ["21", "merchandiseKidsSummer"],
      ["22", "merchandiseWomenSummer"],
      ["23", "merchandiseMenSummer"],
    ],
  },
  {
    label: "merchandiseOtherGroups",
    options: [
      ["Other", "merchandiseAllOther"],
      ["24", "merchandiseSwimwear"],
      ["3", "merchandiseFurnishings"],
      ["4", "merchandiseShoes"],
      ["5", "merchandiseBags"],
      ["6", "merchandiseSupplies"],
      ["62", "merchandiseCards"],
      ["63", "merchandiseDisplays"],
      ["64", "merchandiseBarcodeReaders"],
      ["65", "merchandiseMeals"],
      ["66", "merchandiseShelves"],
      ["7", "merchandiseSpecialOffers"],
      ["8", "merchandiseDecorations"],
      ["9", "merchandiseKidsSupplies"],
    ],
  },
];

export default function MerchandiseTypeSelect({ value, onChange }) {
  const { translations } = useLanguage();
  const t = translations.dashboard.comparisonResults;

  return (
    <select
      aria-label={t.merchandiseType}
      value={value || "All"}
      onChange={(event) => onChange(event.target.value)}
    >
      <option value="All">{t.all}</option>
      {groupOptions.map(group => (
        <optgroup key={group.label} label={t[group.label]}>
          {group.options.map(([code, label]) => (
            <option key={code} value={code}>{t[label]}</option>
          ))}
        </optgroup>
      ))}
    </select>
  );
}
