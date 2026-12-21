import Icon from "../../../../../components/UI/Icon/Icon";
import { number } from "../model/analysis";
import s from "../ItemAnalysis.module.css";

export default function Totals({ stats: x, t, mixed }) {
  const qty = (n) => (mixed ? "—" : number(n));
  const cards = [

    {
      title: t("سجلات الأصناف", "Item records"),
      value: number(x.records),
      foot: t("إجمالي سجلات الفروع والمستودعات", "Total branch and store records"),
      secondary: "",
      icon: "totalItems",
    },
    {
      title: t("الكمية قبل الجرد", "Quantity before"),
      value: qty(x.before),
      foot: t("المتبقي", "Remaining"),
      secondary: qty(x.remaining),
      icon: "inventory",
    },
    {
      title: t("القيمة قبل الجرد (د.ع)", "Value before (IQD)"),
      value: number(x.amount),
      foot: t("قيمة المتبقي", "Remaining value"),
      secondary: number(x.value),
      icon: "priceChange",
    },
    {
      title: t("صافي فرق القيمة (د.ع)", "Net value difference (IQD)"),
      value: number(x.balance),
      foot: t("فرق الكمية", "Quantity difference"),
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
          {t("اختاري وحدة واحدة لجمع الكميات المختلفة.", "Select one unit to calculate quantity totals.")}
        </p>
      )}
    </div>
  );
}
