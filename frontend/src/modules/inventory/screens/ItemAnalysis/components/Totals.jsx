import Icon from "../../../../../components/UI/Icon/Icon";
import { number } from "../model/analysis";
import s from "../ItemAnalysis.module.css";

export default function Totals({ stats: x, t, mixed, strings }) {
  const qty = (n) => (mixed ? "—" : number(n));
  const cards = [

    {
      title: (strings?.records ?? t("سجلات الأصناف", "Item records")),
      value: number(x.records),
      foot: (strings?.recordsFoot ?? t("إجمالي سجلات الفروع والمستودعات", "Total branch and store records")),
      secondary: "",
      icon: "totalItems",
    },
    {
      title: (strings?.quantityBefore ?? t("الكمية قبل الجرد", "Quantity before")),
      value: qty(x.before),
      foot: (strings?.remaining ?? t("المتبقي", "Remaining")),
      secondary: qty(x.remaining),
      icon: "inventory",
    },
    {
      title: (strings?.valueBefore ?? t("القيمة قبل الجرد (د.ع)", "Value before (IQD)")),
      value: number(x.amount),
      foot: (strings?.remainingValue ?? t("قيمة المتبقي", "Remaining value")),
      secondary: number(x.value),
      icon: "priceChange",
    },
    {
      title: (strings?.netValueDifference ?? t("صافي فرق القيمة (د.ع)", "Net value difference (IQD)")),
      value: number(x.balance),
      foot: (strings?.quantityDifference ?? t("فرق الكمية", "Quantity difference")),
      secondary: qty(x.delta),
      icon: "comparison",
      color: x.balance > 0 ? s.positive : x.balance < 0 ? s.negative : "",
    },
  ];
  return (
    <div className={s.metrics}>
      <div className={s.cards}>
        {cards.map((card) => (
          <div key={card.title} className={s.card}>
            <div className={s.metricHead}>
              <span>{card.title}</span>
              <span className={s.metricIcon}><Icon name={card.icon} size={19} /></span>
            </div>
            <bdi className={`${s.metricNumber} ${card.color || ""}`}>{card.value}</bdi>
            <div className={s.metricFoot}>
              <span>{card.foot}</span>
              <bdi>{card.secondary}</bdi>
            </div>
          </div>
        ))}
      </div>
      {mixed && (
        <p className={s.subtitle}>
          {(strings?.mixedUnitNotice ?? t("اختاري وحدة واحدة لجمع الكميات المختلفة.", "Select one unit to calculate quantity totals."))}
        </p>
      )}
    </div>
  );
}
